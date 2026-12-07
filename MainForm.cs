namespace OnepisuDesktop;

public class MainForm : Form
{
    private AppState _state;
    private ServiceCategory? _activeCat = ServiceCategory.AI; // null = Semua Akun
    private string _search = "";
    private readonly HashSet<string> _expanded = new();
    private readonly Dictionary<string, BrowserTabControl> _openTabs = new();

    private readonly FlowLayoutPanel _tabStrip;
    private readonly Panel _contentHost;
    private readonly Panel _dashboardPanel;
    private readonly FlowLayoutPanel _cardsFlow;
    private readonly Label _ipBarLabel;
    private readonly TextBox _searchBox;
    private readonly Button _btnTabAi, _btnTabSoc, _btnTabAll;
    private bool _isFullscreen;

    public MainForm()
    {
        Text = "Onepisu Desktop v1.0.0";
        Width = 1120;
        Height = 740;
        MinimumSize = new Size(780, 520);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = UiColors.NavyBg;
        ForeColor = UiColors.TextPrimary;
        KeyPreview = true;

        _state = DataVault.LoadState();

        // Top Multi-Tab Strip
        _tabStrip = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            BackColor = Color.FromArgb(8, 13, 25),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(6, 4, 6, 0)
        };

        _contentHost = new Panel { Dock = DockStyle.Fill, BackColor = UiColors.NavyBg };
        _dashboardPanel = new Panel { Dock = DockStyle.Fill, BackColor = UiColors.NavyBg, Padding = new Padding(20, 14, 20, 14) };

        // Header Dashboard
        var header = new Panel { Dock = DockStyle.Top, Height = 128 };
        var lblTitle = new Label { Text = "👒 Onepisu Desktop", Left = 0, Top = 0, Width = 360, Height = 36, Font = new Font("Segoe UI", 20f, FontStyle.Bold), ForeColor = UiColors.TextPrimary };
        var lblSub = new Label { Text = "Semua AI, Sosmed, WA Web & Mail • Ringan & Multi-Profil", Left = 4, Top = 38, Width = 460, Height = 20, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = UiColors.GoldAccent };

        _ipBarLabel = new Label
        {
            Text = "🌐 Mengecek IP & negara...",
            Left = 4,
            Top = 64,
            Width = 420,
            Height = 26,
            BackColor = UiColors.NavyCard,
            ForeColor = UiColors.TextPrimary,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 8, 0),
            Cursor = Cursors.Hand
        };
        _ipBarLabel.Click += (_, _) => OpenNetworkDialog();

        // Top Action Buttons (Right)
        var topBtns = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 540, FlowDirection = FlowDirection.RightToLeft, BackColor = Color.Transparent, Padding = new Padding(0, 6, 0, 0) };
        topBtns.Controls.AddRange(new Control[]
        {
            MakeHeaderBtn("🌐 Jaringan / SSH", (_, _) => OpenNetworkDialog()),
            MakeHeaderBtn("+ Tab Browsing", (_, _) => OpenFreeBrowseTab()),
            MakeHeaderBtn("Import Sync", (_, _) => ImportSync()),
            MakeHeaderBtn("Export Sync", async (_, _) => await ExportSyncAsync()),
            MakeHeaderBtn("+ Layanan", (_, _) => AddCustomService())
        });

        // Search & Tabs Row
        _searchBox = new TextBox
        {
            PlaceholderText = "Cari akun atau layanan...",
            Left = 4,
            Top = 96,
            Width = 320,
            BackColor = UiColors.NavyCard,
            ForeColor = UiColors.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10.5f)
        };
        _searchBox.TextChanged += (_, _) => { _search = _searchBox.Text.Trim().ToLowerInvariant(); RenderDashboard(); };

        _btnTabAi = MakeCatBtn("AI", 340, (_, _) => SwitchCategory(ServiceCategory.AI));
        _btnTabSoc = MakeCatBtn("Sosial & Mail", 456, (_, _) => SwitchCategory(ServiceCategory.SOCIAL));
        _btnTabAll = MakeCatBtn("Semua Akun", 588, (_, _) => SwitchCategory(null));

        header.Controls.AddRange(new Control[] { topBtns, lblTitle, lblSub, _ipBarLabel, _searchBox, _btnTabAi, _btnTabSoc, _btnTabAll });

        _cardsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = UiColors.NavyBg,
            Padding = new Padding(0, 10, 0, 20)
        };
        _cardsFlow.Resize += (_, _) => ResizeFlowCards();

        _dashboardPanel.Controls.Add(_cardsFlow);
        _dashboardPanel.Controls.Add(header);
        _contentHost.Controls.Add(_dashboardPanel);

        Controls.Add(_contentHost);
        Controls.Add(_tabStrip);

        KeyDown += (_, e) => { if (e.KeyCode == Keys.F11) ToggleFullscreen(); };
        FormClosing += async (_, _) => await SnapshotAllOpenTabsAsync();

        UpdateCategoryStyles();
        RenderTabStrip("DASHBOARD");
        RenderDashboard();
        _ = RefreshIpAsync();
    }

    private Button MakeHeaderBtn(string text, EventHandler onClick)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 32,
            FlatStyle = FlatStyle.Flat,
            BackColor = UiColors.NavyCard,
            ForeColor = UiColors.GoldAccent,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Margin = new Padding(4),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = UiColors.NavyBorder;
        b.Click += onClick;
        return b;
    }

    private Button MakeCatBtn(string text, int left, EventHandler onClick)
    {
        var b = new Button
        {
            Text = text,
            Left = left,
            Top = 94,
            Width = text.Length > 4 ? 124 : 108,
            Height = 30,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = UiColors.NavyBorder;
        b.Click += onClick;
        return b;
    }

    private void SwitchCategory(ServiceCategory? cat)
    {
        _activeCat = cat;
        UpdateCategoryStyles();
        RenderDashboard();
    }

    private void UpdateCategoryStyles()
    {
        void Style(Button b, bool active)
        {
            b.BackColor = active ? UiColors.GoldAccent : UiColors.NavyCard;
            b.ForeColor = active ? UiColors.NavyCardInner : UiColors.TextSecondary;
        }
        Style(_btnTabAi, _activeCat == ServiceCategory.AI);
        Style(_btnTabSoc, _activeCat == ServiceCategory.SOCIAL);
        Style(_btnTabAll, _activeCat == null);
    }

    private void RenderTabStrip(string activeKey)
    {
        _tabStrip.Controls.Clear();
        var homeBtn = new Button
        {
            Text = "🏠 Dashboard",
            AutoSize = true,
            Height = 32,
            FlatStyle = FlatStyle.Flat,
            BackColor = activeKey == "DASHBOARD" ? UiColors.GoldAccent : UiColors.NavyCard,
            ForeColor = activeKey == "DASHBOARD" ? UiColors.NavyCardInner : UiColors.TextPrimary,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Margin = new Padding(2, 2, 6, 0),
            Cursor = Cursors.Hand
        };
        homeBtn.FlatAppearance.BorderColor = UiColors.NavyBorder;
        homeBtn.Click += (_, _) => ShowTab("DASHBOARD");
        _tabStrip.Controls.Add(homeBtn);

        foreach (var kv in _openTabs.ToList())
        {
            var key = kv.Key;
            var tab = kv.Value;
            var isAct = activeKey == key;

            var pill = new Panel
            {
                AutoSize = true,
                Height = 32,
                BackColor = isAct ? UiColors.NavyCard : UiColors.NavyCardInner,
                Margin = new Padding(2, 2, 4, 0),
                Padding = new Padding(4, 2, 4, 2)
            };
            var lbl = new Label
            {
                Text = tab.TabTitle.Length > 20 ? tab.TabTitle[..20] + "…" : tab.TabTitle,
                AutoSize = true,
                ForeColor = isAct ? UiColors.GoldAccent : UiColors.TextSecondary,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(4, 7),
                Cursor = Cursors.Hand
            };
            lbl.Click += (_, _) => ShowTab(key);
            var close = new Label
            {
                Text = " ✕",
                AutoSize = true,
                ForeColor = Color.IndianRed,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(lbl.PreferredWidth + 8, 7),
                Cursor = Cursors.Hand
            };
            close.Click += async (_, _) => await CloseTabAsync(key);
            pill.Controls.Add(lbl);
            pill.Controls.Add(close);
            pill.Width = lbl.PreferredWidth + close.PreferredWidth + 16;
            _tabStrip.Controls.Add(pill);
        }
    }

    private void ShowTab(string key)
    {
        if (key == "DASHBOARD")
        {
            _dashboardPanel.Visible = true;
            _dashboardPanel.BringToFront();
        }
        else if (_openTabs.TryGetValue(key, out var tab))
        {
            tab.Visible = true;
            tab.BringToFront();
        }
        RenderTabStrip(key);
    }

    private async Task CloseTabAsync(string key)
    {
        if (_openTabs.TryGetValue(key, out var tab))
        {
            var cookies = await tab.SnapshotCookiesAsync();
            var acc = _state.Accounts.FirstOrDefault(a => a.Id == tab.SlotId);
            if (acc != null && cookies.Count > 0)
            {
                acc.Cookies = DataVault.MergeCookies(acc.Cookies, cookies);
                DataVault.SaveState(_state);
            }
            _openTabs.Remove(key);
            _contentHost.Controls.Remove(tab);
            tab.Dispose();
        }
        ShowTab("DASHBOARD");
    }

    private void OpenAccountTab(AccountSlot acc)
    {
        if (_openTabs.ContainsKey(acc.Id))
        {
            ShowTab(acc.Id);
            return;
        }
        var svc = _state.Services.FirstOrDefault(s => s.Id == acc.ServiceId);
        if (svc == null) return;

        var tab = new BrowserTabControl(
            slotId: acc.Id,
            title: acc.Label,
            baseUrl: svc.Url,
            customProxy: acc.CustomProxy,
            pendingCookies: acc.Cookies,
            onTitleChanged: _ => { },
            onToggleFullscreen: ToggleFullscreen
        );
        _openTabs[acc.Id] = tab;
        _contentHost.Controls.Add(tab);
        ShowTab(acc.Id);
    }

    private void OpenFreeBrowseTab()
    {
        var id = "browse_" + Guid.NewGuid().ToString("N")[..6];
        var tab = new BrowserTabControl(
            slotId: id,
            title: "Browsing",
            baseUrl: "https://www.google.com",
            customProxy: "",
            pendingCookies: new List<CookieEntry>(),
            onTitleChanged: _ => { },
            onToggleFullscreen: ToggleFullscreen
        );
        _openTabs[id] = tab;
        _contentHost.Controls.Add(tab);
        ShowTab(id);
    }

    private void RenderDashboard()
    {
        _cardsFlow.SuspendLayout();
        _cardsFlow.Controls.Clear();
        int cardWidth = Math.Max(400, _cardsFlow.ClientSize.Width - 28);

        if (_activeCat != null)
        {
            var list = _state.Services.Where(s => s.Category == _activeCat &&
                (string.IsNullOrEmpty(_search) || s.Name.ToLowerInvariant().Contains(_search) ||
                 _state.Accounts.Any(a => a.ServiceId == s.Id && a.Label.ToLowerInvariant().Contains(_search)))).ToList();

            foreach (var svc in list)
            {
                var accs = _state.Accounts.Where(a => a.ServiceId == svc.Id).ToList();
                var isExp = _expanded.Contains(svc.Id);
                var group = new Panel { Width = cardWidth, AutoSize = true, BackColor = UiColors.NavyCard, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };

                var top = new Panel { Dock = DockStyle.Top, Height = 44, Cursor = Cursors.Hand };
                var badge = new Label { Text = svc.Name[..1].ToUpper(), Left = 0, Top = 4, Width = 36, Height = 36, BackColor = Color.FromArgb((int)svc.BadgeColorHex), ForeColor = Color.White, Font = new Font("Segoe UI", 14f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };
                var nameLbl = new Label { Text = $"{svc.Name}  ({accs.Count}/100 slot)", Left = 48, Top = 10, Width = 300, Height = 24, ForeColor = UiColors.TextPrimary, Font = new Font("Segoe UI", 11.5f, FontStyle.Bold) };
                var btnAdd = new Button { Text = "+ Slot", Width = 72, Height = 30, Left = cardWidth - 110, Top = 7, FlatStyle = FlatStyle.Flat, BackColor = UiColors.NavyCardInner, ForeColor = UiColors.GoldAccent, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Cursor = Cursors.Hand };
                btnAdd.FlatAppearance.BorderColor = UiColors.GoldAccent;
                btnAdd.Click += (_, _) => AddSlot(svc);

                top.Controls.AddRange(new Control[] { badge, nameLbl, btnAdd });
                top.Click += (_, _) => { if (_expanded.Contains(svc.Id)) _expanded.Remove(svc.Id); else _expanded.Add(svc.Id); RenderDashboard(); };
                nameLbl.Click += (_, _) => { if (_expanded.Contains(svc.Id)) _expanded.Remove(svc.Id); else _expanded.Add(svc.Id); RenderDashboard(); };

                group.Controls.Add(top);

                if (isExp && accs.Count > 0)
                {
                    var grid = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = true, Padding = new Padding(0, 10, 0, 0) };
                    foreach (var acc in accs) grid.Controls.Add(BuildAccountCard(acc, svc));
                    group.Controls.Add(grid);
                    grid.BringToFront();
                }
                _cardsFlow.Controls.Add(group);
            }
        }
        else
        {
            var all = _state.Accounts
                .Where(a => string.IsNullOrEmpty(_search) || a.Label.ToLowerInvariant().Contains(_search))
                .OrderByDescending(a => a.IsFavorite)
                .ToList();
            var grid = new FlowLayoutPanel { Width = cardWidth, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = true };
            foreach (var acc in all)
            {
                var svc = _state.Services.FirstOrDefault(s => s.Id == acc.ServiceId) ?? new ServiceDef { Name = "?", BadgeColorHex = 0xFF3B82F6 };
                grid.Controls.Add(BuildAccountCard(acc, svc));
            }
            _cardsFlow.Controls.Add(grid);
        }
        _cardsFlow.ResumeLayout();
    }

    private Panel BuildAccountCard(AccountSlot acc, ServiceDef svc)
    {
        var card = new Panel { Width = 230, Height = 92, BackColor = UiColors.NavyCardInner, Margin = new Padding(0, 0, 10, 10), Padding = new Padding(10) };
        var lbl = new Label { Text = acc.Label, Left = 8, Top = 8, Width = 175, Height = 22, ForeColor = UiColors.TextPrimary, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        var star = new Label { Text = acc.IsFavorite ? "★" : "☆", Left = 192, Top = 6, Width = 28, Height = 24, ForeColor = acc.IsFavorite ? UiColors.GoldAccent : UiColors.TextSecondary, Font = new Font("Segoe UI", 13f), Cursor = Cursors.Hand };
        star.Click += (_, _) => { acc.IsFavorite = !acc.IsFavorite; DataVault.SaveState(_state); RenderDashboard(); };

        var btnOpen = new Button { Text = "BUKA", Left = 8, Top = 44, Width = 152, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = UiColors.CoralOrange, ForeColor = Color.White, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand };
        btnOpen.FlatAppearance.BorderSize = 0;
        btnOpen.Click += (_, _) => OpenAccountTab(acc);

        var btnMenu = new Button { Text = "•••", Left = 168, Top = 44, Width = 48, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = UiColors.NavyCard, ForeColor = UiColors.GoldAccent, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Cursor = Cursors.Hand };
        btnMenu.FlatAppearance.BorderColor = UiColors.NavyBorder;
        btnMenu.Click += (_, _) => ShowAccountContextMenu(acc, svc, btnMenu);

        card.Controls.AddRange(new Control[] { lbl, star, btnOpen, btnMenu });
        return card;
    }

    private void ShowAccountContextMenu(AccountSlot acc, ServiceDef svc, Control anchor)
    {
        var cms = new ContextMenuStrip { BackColor = UiColors.NavyCard, ForeColor = UiColors.TextPrimary };
        cms.Items.Add("Ubah Nama Slot", null, (_, _) =>
        {
            var res = SimpleDialogs.PromptText("Ubah Nama Slot", "Nama baru:", acc.Label);
            if (!string.IsNullOrWhiteSpace(res)) { acc.Label = res.Trim(); DataVault.SaveState(_state); RenderDashboard(); }
        });
        cms.Items.Add("Atur Proxy Khusus Slot Ini", null, (_, _) =>
        {
            var res = SimpleDialogs.PromptText("Proxy Khusus Slot", "Format: socks5://IP:PORT atau http://IP:PORT (kosongkan = ikut global):", acc.CustomProxy);
            if (res != null) { acc.CustomProxy = res.Trim(); DataVault.SaveState(_state); }
        });
        cms.Items.Add("Import Cookie (JSON / cookies.txt)", null, (_, _) =>
        {
            var raw = SimpleDialogs.PromptMultiline($"Import Cookie: {acc.Label}", "Tempel JSON atau Netscape cookies.txt:");
            if (!string.IsNullOrWhiteSpace(raw))
            {
                var parsed = DataVault.ParseImportedCookies(raw, svc.Url);
                acc.Cookies = DataVault.MergeCookies(acc.Cookies, parsed);
                DataVault.SaveState(_state);
                MessageBox.Show($"{parsed.Count} cookie berhasil diimpor!", "Onepisu");
            }
        });
        cms.Items.Add("Export Cookie ke Clipboard", null, async (_, _) =>
        {
            if (_openTabs.TryGetValue(acc.Id, out var tab))
                acc.Cookies = DataVault.MergeCookies(acc.Cookies, await tab.SnapshotCookiesAsync());
            DataVault.SaveState(_state);
            Clipboard.SetText(DataVault.ExportAccountCookiesJson(acc));
            MessageBox.Show($"Cookie disalin ({acc.Cookies.Count} item)!", "Onepisu");
        });
        cms.Items.Add("Reset Profil & Hapus Sesi Slot", null, async (_, _) =>
        {
            if (_openTabs.ContainsKey(acc.Id)) await CloseTabAsync(acc.Id);
            acc.Cookies.Clear();
            DataVault.SaveState(_state);
            try { Directory.Delete(AppPaths.GetSlotProfileDir(acc.Id), true); } catch { }
            MessageBox.Show($"Profil {acc.Label} sudah dibersihkan!", "Onepisu");
        });
        cms.Items.Add("Hapus Slot", null, async (_, _) =>
        {
            if (_openTabs.ContainsKey(acc.Id)) await CloseTabAsync(acc.Id);
            _state.Accounts.Remove(acc);
            DataVault.SaveState(_state);
            RenderDashboard();
        });
        cms.Show(anchor, new Point(0, anchor.Height));
    }

    private void AddSlot(ServiceDef svc)
    {
        var count = _state.Accounts.Count(a => a.ServiceId == svc.Id);
        if (count >= 100) return;
        _state.Accounts.Add(new AccountSlot
        {
            ServiceId = svc.Id,
            Label = $"{count + 1} {svc.Name}",
            VisitedOrigins = new List<string> { svc.Url }
        });
        _expanded.Add(svc.Id);
        DataVault.SaveState(_state);
        RenderDashboard();
    }

    private void AddCustomService()
    {
        var res = SimpleDialogs.PromptAddService();
        if (res == null) return;
        var (name, url, cat) = res.Value;
        var svc = new ServiceDef { Id = "custom_" + Guid.NewGuid().ToString("N")[..8], Name = name, Url = url, Category = cat, BadgeColorHex = 0xFFF59E0B, IsCustom = true };
        _state.Services.Add(svc);
        _state.Accounts.Add(new AccountSlot { ServiceId = svc.Id, Label = $"1 {name}", VisitedOrigins = new List<string> { url } });
        DataVault.SaveState(_state);
        SwitchCategory(cat);
    }

    private async Task SnapshotAllOpenTabsAsync()
    {
        foreach (var kv in _openTabs)
        {
            var acc = _state.Accounts.FirstOrDefault(a => a.Id == kv.Value.SlotId);
            if (acc != null)
            {
                var c = await kv.Value.SnapshotCookiesAsync();
                if (c.Count > 0) acc.Cookies = DataVault.MergeCookies(acc.Cookies, c);
            }
        }
        DataVault.SaveState(_state);
    }

    private async Task ExportSyncAsync()
    {
        await SnapshotAllOpenTabsAsync();
        using var sfd = new SaveFileDialog { Filter = "JSON Files|*.json", FileName = "onepisu_sync.json" };
        if (sfd.ShowDialog() == DialogResult.OK)
        {
            File.WriteAllText(sfd.FileName, DataVault.SerializeStateJson(_state, indented: true));
            MessageBox.Show("Export Sync berhasil! File ini bisa di-import langsung di Onepisu HP maupun Laptop.", "Onepisu");
        }
    }

    private void ImportSync()
    {
        using var ofd = new OpenFileDialog { Filter = "JSON Files|*.json|All Files|*.*" };
        if (ofd.ShowDialog() == DialogResult.OK)
        {
            try
            {
                _state = DataVault.ImportSyncJson(File.ReadAllText(ofd.FileName), _state);
                RenderDashboard();
                MessageBox.Show("Import Sync berhasil! Semua akun & cookie sudah masuk.", "Onepisu");
            }
            catch (Exception ex) { MessageBox.Show($"File tidak valid: {ex.Message}"); }
        }
    }

    private void OpenNetworkDialog()
    {
        using var dlg = new NetworkDialog(NetVault.Load(), cfg => { _ = RefreshIpAsync(); }, () => { _ = RefreshIpAsync(); });
        dlg.ShowDialog(this);
    }

    private async Task RefreshIpAsync()
    {
        _ipBarLabel.Text = "🌐 Mengecek IP & negara...";
        var net = NetVault.Load();
        var st = await NetVault.FetchIpAsync(net);
        var tag = net.Mode == TunnelMode.SSH ? (SshEngine.IsRunning ? "SSH ON" : "SSH OFF") : (net.Mode == TunnelMode.PROXY ? "Proxy" : "Direct");
        _ipBarLabel.Text = !string.IsNullOrEmpty(st.Error)
            ? $"⚠ {st.Error} ({tag}) — Klik untuk atur"
            : $"🌐 {st.Country} • {st.Ip} ({tag})";
    }

    private void ResizeFlowCards()
    {
        int w = Math.Max(400, _cardsFlow.ClientSize.Width - 28);
        foreach (Control c in _cardsFlow.Controls) c.Width = w;
    }

    private void ToggleFullscreen()
    {
        _isFullscreen = !_isFullscreen;
        _tabStrip.Visible = !_isFullscreen;
        if (_isFullscreen)
        {
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            WindowState = FormWindowState.Normal;
        }
    }
}
