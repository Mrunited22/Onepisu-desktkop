namespace OnepisuDesktop;

public static class UiColors
{
    public static readonly Color NavyBg = Color.FromArgb(11, 17, 32);
    public static readonly Color NavyCard = Color.FromArgb(19, 28, 49);
    public static readonly Color NavyCardInner = Color.FromArgb(15, 23, 42);
    public static readonly Color NavyBorder = Color.FromArgb(35, 50, 82);
    public static readonly Color GoldAccent = Color.FromArgb(250, 204, 21);
    public static readonly Color CoralOrange = Color.FromArgb(234, 88, 12);
    public static readonly Color TextPrimary = Color.FromArgb(248, 250, 252);
    public static readonly Color TextSecondary = Color.FromArgb(148, 163, 184);
}

public static class SimpleDialogs
{
    public static string? PromptText(string title, string label, string initial = "")
    {
        using var f = new Form { Text = title, Width = 420, Height = 190, StartPosition = FormStartPosition.CenterParent, BackColor = UiColors.NavyCard, ForeColor = UiColors.TextPrimary, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        var lbl = new Label { Text = label, Left = 16, Top = 14, Width = 370, ForeColor = UiColors.TextSecondary };
        var tb = new TextBox { Text = initial, Left = 16, Top = 42, Width = 370, BackColor = UiColors.NavyCardInner, ForeColor = UiColors.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
        var ok = new Button { Text = "SIMPAN", Left = 290, Top = 92, Width = 96, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = UiColors.GoldAccent, ForeColor = UiColors.NavyCardInner, Font = new Font("Segoe UI", 9f, FontStyle.Bold), DialogResult = DialogResult.OK };
        f.Controls.AddRange(new Control[] { lbl, tb, ok });
        f.AcceptButton = ok;
        return f.ShowDialog() == DialogResult.OK ? tb.Text : null;
    }

    public static string? PromptMultiline(string title, string hint, string initial = "")
    {
        using var f = new Form { Text = title, Width = 520, Height = 360, StartPosition = FormStartPosition.CenterParent, BackColor = UiColors.NavyCard, ForeColor = UiColors.TextPrimary, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false };
        var lbl = new Label { Text = hint, Left = 16, Top = 12, Width = 470, ForeColor = UiColors.TextSecondary };
        var tb = new TextBox { Text = initial, Left = 16, Top = 38, Width = 470, Height = 215, Multiline = true, ScrollBars = ScrollBars.Vertical, BackColor = UiColors.NavyCardInner, ForeColor = UiColors.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
        var ok = new Button { Text = "OK / IMPORT", Left = 366, Top = 268, Width = 120, Height = 36, FlatStyle = FlatStyle.Flat, BackColor = UiColors.GoldAccent, ForeColor = UiColors.NavyCardInner, Font = new Font("Segoe UI", 9f, FontStyle.Bold), DialogResult = DialogResult.OK };
        f.Controls.AddRange(new Control[] { lbl, tb, ok });
        return f.ShowDialog() == DialogResult.OK ? tb.Text : null;
    }

    public static (string Name, string Url, ServiceCategory Cat)? PromptAddService()
    {
        using var f = new Form { Text = "Tambah Layanan Custom", Width = 420, Height = 260, StartPosition = FormStartPosition.CenterParent, BackColor = UiColors.NavyCard, ForeColor = UiColors.TextPrimary, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false };
        var l1 = new Label { Text = "Nama Layanan:", Left = 16, Top = 14, Width = 370, ForeColor = UiColors.TextSecondary };
        var tbName = new TextBox { Left = 16, Top = 36, Width = 370, BackColor = UiColors.NavyCardInner, ForeColor = UiColors.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
        var l2 = new Label { Text = "URL Website:", Left = 16, Top = 72, Width = 370, ForeColor = UiColors.TextSecondary };
        var tbUrl = new TextBox { Text = "https://", Left = 16, Top = 94, Width = 370, BackColor = UiColors.NavyCardInner, ForeColor = UiColors.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
        var cbAi = new RadioButton { Text = "AI", Checked = true, Left = 16, Top = 132, Width = 80, ForeColor = UiColors.TextPrimary };
        var cbSoc = new RadioButton { Text = "Sosial & Mail", Left = 110, Top = 132, Width = 140, ForeColor = UiColors.TextPrimary };
        var ok = new Button { Text = "TAMBAH", Left = 290, Top = 168, Width = 96, Height = 36, FlatStyle = FlatStyle.Flat, BackColor = UiColors.GoldAccent, ForeColor = UiColors.NavyCardInner, Font = new Font("Segoe UI", 9f, FontStyle.Bold), DialogResult = DialogResult.OK };
        f.Controls.AddRange(new Control[] { l1, tbName, l2, tbUrl, cbAi, cbSoc, ok });
        f.AcceptButton = ok;
        if (f.ShowDialog() != DialogResult.OK) return null;
        var n = tbName.Text.Trim();
        var u = tbUrl.Text.Trim();
        if (!u.StartsWith("http://") && !u.StartsWith("https://")) u = "https://" + u;
        return string.IsNullOrEmpty(n) ? null : (n, u, cbAi.Checked ? ServiceCategory.AI : ServiceCategory.SOCIAL);
    }
}

public class NetworkDialog : Form
{
    public NetworkDialog(NetSettings initial, Action<NetSettings> onSaved, Action onIpChanged)
    {
        Text = "Jaringan: SSH, Proxy & Anti-Indonesia";
        Width = 460;
        Height = 470;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = UiColors.NavyCard;
        ForeColor = UiColors.TextPrimary;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var rbDirect = new RadioButton { Text = "Direct / VPN Luar", Left = 16, Top = 16, Width = 140, Checked = initial.Mode == TunnelMode.DIRECT, ForeColor = UiColors.TextPrimary };
        var rbSsh = new RadioButton { Text = "SSH Gratis", Left = 165, Top = 16, Width = 110, Checked = initial.Mode == TunnelMode.SSH, ForeColor = UiColors.TextPrimary };
        var rbProxy = new RadioButton { Text = "Proxy Manual", Left = 285, Top = 16, Width = 140, Checked = initial.Mode == TunnelMode.PROXY, ForeColor = UiColors.TextPrimary };

        var lblSsh = new Label { Text = "--- Pengaturan SSH (Port 22 / 143) ---", Left = 16, Top = 52, Width = 410, ForeColor = UiColors.GoldAccent };
        var tbSshHost = new TextBox { PlaceholderText = "Host / IP SSH", Text = initial.SshHost, Left = 16, Top = 78, Width = 290, BackColor = UiColors.NavyCardInner, ForeColor = UiColors.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
        var tbSshPort = new TextBox { PlaceholderText = "Port", Text = initial.SshPort.ToString(), Left = 316, Top = 78, Width = 110, BackColor = UiColors.NavyCardInner, ForeColor = UiColors.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
        var tbSshUser = new TextBox { PlaceholderText = "Username", Text = initial.SshUser, Left = 16, Top = 110, Width = 200, BackColor = UiColors.NavyCardInner, ForeColor = UiColors.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
        var tbSshPass = new TextBox { PlaceholderText = "Password", Text = initial.SshPass, Left = 226, Top = 110, Width = 200, BackColor = UiColors.NavyCardInner, ForeColor = UiColors.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
        var lblStatus = new Label { Text = $"Status SSH: {SshEngine.StatusText}", Left = 16, Top = 142, Width = 410, ForeColor = SshEngine.IsRunning ? Color.LightGreen : UiColors.TextSecondary };
        var btnSsh = new Button { Text = SshEngine.IsRunning ? "PUTUSKAN SSH" : "CONNECT SSH", Left = 16, Top = 168, Width = 410, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = SshEngine.IsRunning ? Color.Crimson : UiColors.GoldAccent, ForeColor = SshEngine.IsRunning ? Color.White : UiColors.NavyCardInner, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };

        var lblProxy = new Label { Text = "--- Pengaturan Proxy Manual ---", Left = 16, Top = 216, Width = 410, ForeColor = UiColors.GoldAccent };
        var cbProxyType = new ComboBox { Left = 16, Top = 240, Width = 100, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = UiColors.NavyCardInner, ForeColor = UiColors.TextPrimary };
        cbProxyType.Items.AddRange(new object[] { "SOCKS5", "HTTP" });
        cbProxyType.SelectedItem = initial.ProxyType == "HTTP" ? "HTTP" : "SOCKS5";
        var tbProxyHost = new TextBox { PlaceholderText = "Host / IP", Text = initial.ProxyHost, Left = 126, Top = 240, Width = 200, BackColor = UiColors.NavyCardInner, ForeColor = UiColors.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
        var tbProxyPort = new TextBox { PlaceholderText = "Port", Text = initial.ProxyPort.ToString(), Left = 336, Top = 240, Width = 90, BackColor = UiColors.NavyCardInner, ForeColor = UiColors.TextPrimary, BorderStyle = BorderStyle.FixedSingle };

        var chkStrict = new CheckBox { Text = "Kunci Ketat (Blokir jika SSH/Proxy putus)", Checked = initial.StrictLock, Left = 16, Top = 286, Width = 410, ForeColor = UiColors.TextPrimary };
        var chkMuse = new CheckBox { Text = "Anti-Indonesia Khusus Muse AI (Blokir IP ID + Anti-Makassar)", Checked = initial.BlockIdForMuse, Left = 16, Top = 316, Width = 410, ForeColor = UiColors.GoldAccent };

        NetSettings Current() => new()
        {
            Mode = rbSsh.Checked ? TunnelMode.SSH : (rbProxy.Checked ? TunnelMode.PROXY : TunnelMode.DIRECT),
            SshHost = tbSshHost.Text.Trim(),
            SshPort = int.TryParse(tbSshPort.Text, out var sp) ? sp : 22,
            SshUser = tbSshUser.Text.Trim(),
            SshPass = tbSshPass.Text,
            ProxyType = cbProxyType.SelectedItem?.ToString() ?? "SOCKS5",
            ProxyHost = tbProxyHost.Text.Trim(),
            ProxyPort = int.TryParse(tbProxyPort.Text, out var pp) ? pp : 1080,
            StrictLock = chkStrict.Checked,
            BlockIdForMuse = chkMuse.Checked
        };

        btnSsh.Click += async (_, _) =>
        {
            if (SshEngine.IsRunning)
            {
                SshEngine.Disconnect();
                lblStatus.Text = $"Status SSH: {SshEngine.StatusText}";
                lblStatus.ForeColor = UiColors.TextSecondary;
                btnSsh.Text = "CONNECT SSH";
                btnSsh.BackColor = UiColors.GoldAccent;
                btnSsh.ForeColor = UiColors.NavyCardInner;
                onIpChanged();
            }
            else
            {
                rbSsh.Checked = true;
                btnSsh.Enabled = false;
                btnSsh.Text = "MENGHUBUNGKAN...";
                var cfg = Current();
                NetVault.Save(cfg);
                var (ok, msg) = await SshEngine.ConnectAsync(cfg);
                btnSsh.Enabled = true;
                lblStatus.Text = $"Status SSH: {SshEngine.StatusText}";
                lblStatus.ForeColor = ok ? Color.LightGreen : Color.IndianRed;
                btnSsh.Text = ok ? "PUTUSKAN SSH" : "CONNECT SSH";
                btnSsh.BackColor = ok ? Color.Crimson : UiColors.GoldAccent;
                btnSsh.ForeColor = ok ? Color.White : UiColors.NavyCardInner;
                MessageBox.Show(msg, "Onepisu SSH");
                onIpChanged();
            }
        };

        var btnSave = new Button { Text = "SIMPAN", Left = 316, Top = 370, Width = 110, Height = 38, FlatStyle = FlatStyle.Flat, BackColor = UiColors.GoldAccent, ForeColor = UiColors.NavyCardInner, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        btnSave.Click += (_, _) =>
        {
            var cfg = Current();
            if (cfg.Mode != TunnelMode.SSH && SshEngine.IsRunning) SshEngine.Disconnect();
            NetVault.Save(cfg);
            onSaved(cfg);
            Close();
        };

        Controls.AddRange(new Control[] { rbDirect, rbSsh, rbProxy, lblSsh, tbSshHost, tbSshPort, tbSshUser, tbSshPass, lblStatus, btnSsh, lblProxy, cbProxyType, tbProxyHost, tbProxyPort, chkStrict, chkMuse, btnSave });
    }
}
