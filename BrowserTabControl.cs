using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace OnepisuDesktop;

public class BrowserTabControl : UserControl
{
    public string SlotId { get; }
    public string TabTitle { get; private set; }
    private readonly string _baseUrl;
    private readonly string _customProxy;
    private readonly List<CookieEntry> _pendingCookies;
    private readonly bool _isMuseTarget;
    private readonly Action<string> _onTitleChanged;
    private readonly Action _onToggleFullscreen;

    private readonly TextBox _addressBar;
    private readonly SplitContainer _splitContainer;
    private readonly WebView2 _mainWv;
    private WebView2? _splitWv;
    private CoreWebView2Environment? _env;
    private Panel? _blockOverlay;
    private Label? _blockLabel;
    private System.Windows.Forms.Timer? _watchdogTimer;
    private bool _isBlocked;
    private bool _isSplit;
    private bool _isDesktop = true;

    public BrowserTabControl(
        string slotId,
        string title,
        string baseUrl,
        string customProxy,
        List<CookieEntry> pendingCookies,
        Action<string> onTitleChanged,
        Action onToggleFullscreen)
    {
        SlotId = slotId;
        TabTitle = title;
        _baseUrl = baseUrl;
        _customProxy = customProxy;
        _pendingCookies = pendingCookies;
        _onTitleChanged = onTitleChanged;
        _onToggleFullscreen = onToggleFullscreen;
        _isMuseTarget = baseUrl.Contains("muse.ai", StringComparison.OrdinalIgnoreCase) ||
                        baseUrl.Contains("meta.ai", StringComparison.OrdinalIgnoreCase);

        Dock = DockStyle.Fill;
        BackColor = UiColors.NavyBg;

        var topBar = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = UiColors.NavyCard, Padding = new Padding(6, 5, 6, 5) };
        var btnBack = MakeToolBtn("◀", (_, _) => { if (_mainWv.CoreWebView2?.CanGoBack == true) _mainWv.CoreWebView2.GoBack(); });
        var btnFwd = MakeToolBtn("▶", (_, _) => { if (_mainWv.CoreWebView2?.CanGoForward == true) _mainWv.CoreWebView2.GoForward(); });
        var btnReload = MakeToolBtn("↻", async (_, _) => await ReloadOrVerifyAsync());
        var btnHome = MakeToolBtn("🏠", (_, _) => Navigate(_baseUrl));

        _addressBar = new TextBox
        {
            BackColor = UiColors.NavyCardInner,
            ForeColor = UiColors.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10f),
            Text = baseUrl
        };
        _addressBar.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Navigate(_addressBar.Text);
            }
        };

        var btnSplit = MakeToolBtn("Split", async (_, _) => await ToggleSplitAsync());
        var btnFull = MakeToolBtn("Full", (_, _) => _onToggleFullscreen());

        var leftFlow = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 148, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.Transparent };
        leftFlow.Controls.AddRange(new Control[] { btnBack, btnFwd, btnReload, btnHome });

        var rightFlow = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 118, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.Transparent };
        rightFlow.Controls.AddRange(new Control[] { btnFull, btnSplit });

        var addrWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4, 3, 4, 0) };
        _addressBar.Dock = DockStyle.Fill;
        addrWrap.Controls.Add(_addressBar);

        topBar.Controls.Add(addrWrap);
        topBar.Controls.Add(leftFlow);
        topBar.Controls.Add(rightFlow);

        _splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            Panel2Collapsed = true,
            BackColor = UiColors.NavyBorder,
            SplitterWidth = 4
        };
        _mainWv = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = UiColors.NavyBg };
        _splitContainer.Panel1.Controls.Add(_mainWv);

        Controls.Add(_splitContainer);
        Controls.Add(topBar);

        BuildBlockOverlay();
        _ = InitAsync();
    }

    private Button MakeToolBtn(string text, EventHandler onClick)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = false,
            Width = text.Length > 2 ? 52 : 34,
            Height = 30,
            FlatStyle = FlatStyle.Flat,
            BackColor = UiColors.NavyCardInner,
            ForeColor = UiColors.GoldAccent,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Margin = new Padding(2, 1, 2, 0),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = UiColors.NavyBorder;
        b.Click += onClick;
        return b;
    }

    private void BuildBlockOverlay()
    {
        _blockOverlay = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(240, 11, 17, 32), Visible = false };
        var box = new Panel { Size = new Size(460, 210), BackColor = UiColors.NavyCard, Padding = new Padding(20) };
        _blockLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 120,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter
        };
        var retryBtn = new Button
        {
            Text = "Cek Ulang IP",
            Dock = DockStyle.Bottom,
            Height = 38,
            FlatStyle = FlatStyle.Flat,
            BackColor = UiColors.GoldAccent,
            ForeColor = UiColors.NavyCardInner,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        retryBtn.Click += async (_, _) => await ReloadOrVerifyAsync();
        box.Controls.Add(_blockLabel);
        box.Controls.Add(retryBtn);
        _blockOverlay.Controls.Add(box);
        _blockOverlay.Resize += (_, _) =>
        {
            box.Left = (_blockOverlay.Width - box.Width) / 2;
            box.Top = (_blockOverlay.Height - box.Height) / 2;
        };
        Controls.Add(_blockOverlay);
        _blockOverlay.BringToFront();
    }

    private async Task InitAsync()
    {
        try
        {
            var net = NetVault.Load();
            var proxyArg = NetVault.ResolveProxyServerArg(net, _customProxy);
            var argsList = new List<string> { "--disable-features=msWebOOUI,msPdfOOUI" };
            if (!string.IsNullOrWhiteSpace(proxyArg))
                argsList.Add($"--proxy-server={proxyArg}");
            if (_isMuseTarget && net.BlockIdForMuse)
                argsList.Add("--webrtc-ip-handling-policy=disable_non_proxied_udp");

            var opts = new CoreWebView2EnvironmentOptions
            {
                AdditionalBrowserArguments = string.Join(" ", argsList),
                Language = (_isMuseTarget && net.BlockIdForMuse) ? "en-US" : ""
            };

            var profileDir = AppPaths.GetSlotProfileDir(SlotId);
            _env = await CoreWebView2Environment.CreateAsync(null, profileDir, opts);
            await _mainWv.EnsureCoreWebView2Async(_env);

            ConfigureCore(_mainWv.CoreWebView2, isMain: true);
            await InjectPendingCookiesAsync(_mainWv.CoreWebView2);

            await ReloadOrVerifyAsync(firstLoad: true);

            if (_isMuseTarget && net.BlockIdForMuse)
            {
                _watchdogTimer = new System.Windows.Forms.Timer { Interval = 20000 };
                _watchdogTimer.Tick += async (_, _) => await WatchdogCheckAsync();
                _watchdogTimer.Start();
            }
        }
        catch (Exception ex)
        {
            ShowBlock($"Gagal memuat WebView2:\n{ex.Message}\n\nPastikan Edge WebView2 Runtime terpasang di Windows 10.");
        }
    }

    private void ConfigureCore(CoreWebView2 core, bool isMain)
    {
        core.Settings.AreDefaultContextMenusEnabled = true;
        core.Settings.IsStatusBarEnabled = true;
        core.Settings.AreDevToolsEnabled = true;

        core.NavigationStarting += (_, e) =>
        {
            if (_isBlocked && !e.Uri.StartsWith("about:blank"))
                e.Cancel = true;
        };

        if (isMain)
        {
            core.SourceChanged += (_, _) => _addressBar.Text = core.Source;
            core.DocumentTitleChanged += (_, _) =>
            {
                if (!string.IsNullOrWhiteSpace(core.DocumentTitle))
                    _onTitleChanged(core.DocumentTitle);
            };
        }

        core.NewWindowRequested += async (_, e) =>
        {
            var deferral = e.GetDeferral();
            try
            {
                var popupForm = new Form
                {
                    Text = "Onepisu Popup",
                    Width = 540,
                    Height = 680,
                    StartPosition = FormStartPosition.CenterParent,
                    BackColor = UiColors.NavyBg
                };
                var popWv = new WebView2 { Dock = DockStyle.Fill };
                popupForm.Controls.Add(popWv);
                popupForm.Show();
                await popWv.EnsureCoreWebView2Async(_env);
                ConfigureCore(popWv.CoreWebView2, isMain: false);
                popWv.CoreWebView2.WindowCloseRequested += (_, _) => popupForm.Close();
                popupForm.FormClosed += (_, _) => popWv.Dispose();
                e.NewWindow = popWv.CoreWebView2;
                e.Handled = true;
            }
            catch { }
            finally { deferral.Complete(); }
        };
    }

    private async Task InjectPendingCookiesAsync(CoreWebView2 core)
    {
        if (_pendingCookies.Count == 0) return;
        var cm = core.CookieManager;
        foreach (var c in _pendingCookies)
        {
            try
            {
                var dom = string.IsNullOrWhiteSpace(c.Domain) ? DataVault.ExtractHost(c.Url) : c.Domain;
                if (c.Name.StartsWith("__Host-")) dom = dom.TrimStart('.');
                var ck = cm.CreateCookie(c.Name, c.Value, dom, string.IsNullOrWhiteSpace(c.Path) ? "/" : c.Path);
                if (c.Name.StartsWith("__Host-") || c.Name.StartsWith("__Secure-"))
                    ck.IsSecure = true;
                cm.AddOrUpdateCookie(ck);
            }
            catch { }
        }
        await Task.CompletedTask;
    }

    public async Task<List<CookieEntry>> SnapshotCookiesAsync()
    {
        var outList = new List<CookieEntry>();
        try
        {
            if (_mainWv.CoreWebView2 == null) return outList;
            var all = await _mainWv.CoreWebView2.CookieManager.GetCookiesAsync("");
            foreach (var c in all)
            {
                outList.Add(new CookieEntry
                {
                    Url = $"https://{c.Domain.TrimStart('.')}",
                    Domain = c.Domain,
                    Name = c.Name,
                    Value = c.Value,
                    Path = c.Path
                });
            }
        }
        catch { }
        return outList;
    }

    private async Task ReloadOrVerifyAsync(bool firstLoad = false)
    {
        if (_mainWv.CoreWebView2 == null) return;
        var net = NetVault.Load();
        if (_isMuseTarget && net.BlockIdForMuse)
        {
            ShowBlock("Memeriksa IP & Negara untuk Muse AI...");
            var st = await NetVault.FetchIpAsync(net, _customProxy);
            if (!string.IsNullOrEmpty(st.Error) || string.IsNullOrWhiteSpace(st.Ip))
            {
                _isBlocked = true;
                _mainWv.CoreWebView2.Navigate("about:blank");
                ShowBlock($"⛔ Akses Muse AI Diblokir\n\nGagal verifikasi IP ({st.Error ?? "offline"}).\nNyalakan VPN/SSH dulu agar IP Indonesia tidak bocor.");
                return;
            }
            if (st.CountryCode.Equals("ID", StringComparison.OrdinalIgnoreCase))
            {
                _isBlocked = true;
                _mainWv.CoreWebView2.Navigate("about:blank");
                ShowBlock($"⛔ Akses Muse AI Diblokir\n\nTerdeteksi IP Indonesia ({st.Ip})!\nNyalakan VPN atau SSH luar negeri dulu.");
                return;
            }
            _isBlocked = false;
            if (_blockOverlay != null) _blockOverlay.Visible = false;

            var (tz, off, lang) = NetVault.TimezoneForCountry(st.CountryCode);
            var js = $@"
                (function(){{
                  try{{
                    var tz='{tz}', off={off}, lang='{lang}';
                    Object.defineProperty(navigator,'language',{{get:function(){{return lang;}}}});
                    Object.defineProperty(navigator,'languages',{{get:function(){{return [lang,'en'];}}}});
                    Date.prototype.getTimezoneOffset=function(){{return off;}};
                    var Orig=Intl.DateTimeFormat;
                    var Patched=function(loc,opts){{var o=Object.assign({{}},opts||{{}});if(!o.timeZone)o.timeZone=tz;return new Orig(loc||lang,o);}};
                    Patched.prototype=Orig.prototype;Patched.supportedLocalesOf=Orig.supportedLocalesOf;
                    Intl.DateTimeFormat=Patched;
                    var origRes=Orig.prototype.resolvedOptions;
                    Orig.prototype.resolvedOptions=function(){{var r=origRes.call(this);if(r.timeZone&&(r.timeZone.indexOf('Makassar')>=0||r.timeZone.indexOf('Jakarta')>=0||r.timeZone.indexOf('Jayapura')>=0))r.timeZone=tz;return r;}};
                    window.RTCPeerConnection=undefined;window.webkitRTCPeerConnection=undefined;
                  }}catch(e){{}}
                }})();";
            await _mainWv.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(js);
        }
        else
        {
            _isBlocked = false;
            if (_blockOverlay != null) _blockOverlay.Visible = false;
        }

        if (firstLoad || _mainWv.CoreWebView2.Source == "about:blank")
            _mainWv.CoreWebView2.Navigate(_baseUrl);
        else
            _mainWv.CoreWebView2.Reload();
    }

    private async Task WatchdogCheckAsync()
    {
        if (_isBlocked) return;
        var net = NetVault.Load();
        if (!net.BlockIdForMuse) return;
        var st = await NetVault.FetchIpAsync(net, _customProxy);
        if (!string.IsNullOrEmpty(st.Error) || st.CountryCode.Equals("ID", StringComparison.OrdinalIgnoreCase))
        {
            _isBlocked = true;
            _mainWv.CoreWebView2?.Stop();
            _mainWv.CoreWebView2?.Navigate("about:blank");
            ShowBlock($"⛔ VPN/SSH Terputus!\n\nTerdeteksi kembali ke IP Indonesia ({st.Ip}).\nKoneksi Muse AI diputus otomatis.");
        }
    }

    private void ShowBlock(string msg)
    {
        if (_blockLabel != null) _blockLabel.Text = msg;
        if (_blockOverlay != null)
        {
            _blockOverlay.Visible = true;
            _blockOverlay.BringToFront();
        }
    }

    public void Navigate(string input)
    {
        if (_mainWv.CoreWebView2 == null) return;
        var t = input.Trim();
        if (string.IsNullOrEmpty(t)) return;
        string target;
        if (t.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || t.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            target = t;
        else if (t.Contains('.') && !t.Contains(' '))
            target = "https://" + t;
        else
            target = "https://www.google.com/search?q=" + Uri.EscapeDataString(t);
        _mainWv.CoreWebView2.Navigate(target);
    }

    private async Task ToggleSplitAsync()
    {
        _isSplit = !_isSplit;
        _splitContainer.Panel2Collapsed = !_isSplit;
        if (_isSplit && _splitWv == null && _env != null)
        {
            _splitWv = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = UiColors.NavyBg };
            _splitContainer.Panel2.Controls.Add(_splitWv);
            await _splitWv.EnsureCoreWebView2Async(_env);
            ConfigureCore(_splitWv.CoreWebView2, isMain: false);
            _splitWv.CoreWebView2.Navigate("https://www.google.com");
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _watchdogTimer?.Stop();
            _watchdogTimer?.Dispose();
            _mainWv.Dispose();
            _splitWv?.Dispose();
        }
        base.Dispose(disposing);
    }
}
