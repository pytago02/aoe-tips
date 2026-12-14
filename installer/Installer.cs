// Bộ cài AoE Tips Mod (WinForms, C# 5 — biên dịch bằng csc.exe có sẵn trong Windows).
// Các file của mod được nhúng làm resource: aoetips_mod.dll, aoe_tips*.txt (VN + EN). Tab TÙY CHỈNH/TÍNH NĂNG ở Settings.cs.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static class Program
{
    public static bool Restart;   // đổi ngôn ngữ giao diện: dựng lại cửa sổ

    [STAThread]
    static void Main(string[] args)
    {
        Prefs.Load();
        // chế độ dòng lệnh (không giao diện): --install <thư mục game> | --uninstall <thư mục game>
        // kết quả ghi vào %TEMP%\aoe_tips_setup.txt
        if (args.Length >= 2 && (args[0] == "--install" || args[0] == "--uninstall")) {
            string msg;
            try {
                if (!Mod.IsGameDir(args[1])) throw new Exception(UI.S("Không phải thư mục game: ", "Not a game folder: ") + args[1]);
                msg = args[0] == "--install" ? Mod.Install(args[1]) : Mod.Uninstall(args[1]);
            } catch (Exception ex) { msg = UI.S("Lỗi: ", "Error: ") + ex.Message; Environment.ExitCode = 1; }
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "aoe_tips_setup.txt"), msg); } catch { }
            return;
        }
        if (args.Length >= 1 && args[0] == "--check-update") {   // kiểm tra bản mới, kết quả vào %TEMP%\aoe_tips_setup.txt
            string msg;
            try { var r = Mod.CheckUpdate(); msg = r == null ? "latest " + Mod.Version : "new " + r[0] + " " + r[1]; }
            catch (Exception ex) { msg = "error " + ex.Message; }
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "aoe_tips_setup.txt"), msg); } catch { }
            return;
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // --shot <file.png> [install|settings|features|guide|end] [vi|en]: chụp giao diện ra ảnh để kiểm tra (không cài gì)
        if (args.Length >= 2 && args[0] == "--shot") {
            if (args.Length >= 4) UI.En = args[3] == "en";
            var f = new MainForm(null, false);
            string pg = args.Length >= 3 ? args[2] : "install";
            if (pg == "settings") f.ShowPageNo(1); else if (pg == "features") f.ShowPageNo(2);
            else if (pg == "guide" || pg == "end") f.ShowGuide(pg == "end");
            f.Shown += delegate {
                Application.DoEvents();
                var bmp = new Bitmap(f.Width, f.Height);
                f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                bmp.Save(args[1]);
                f.Close();
            };
            Application.Run(f);
            return;
        }
        string dir = null; int page = 0;
        do {
            Restart = false;
            var f = new MainForm(dir, true);
            if (page > 0) f.ShowPageNo(page);
            Application.Run(f);
            dir = f.GameDir; page = f.Page;
        } while (Restart);
    }
}

static class Mod
{
    public const string Version = "1.2";
    public const string Repo = "pytago02/aoe-tips";

    public static bool IsGameDir(string d)
    {
        try {
            return !string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, "EMPIRESX.EXE"))
                && Directory.Exists(Path.Combine(d, "data"));
        } catch { return false; }
    }

    public static bool IsInstalled(string d)
    {
        return IsGameDir(d) && File.Exists(Path.Combine(d, "data", "dsound_o.dll"));
    }

    public static bool GameRunning()
    {
        foreach (var p in Process.GetProcesses()) {
            string n = p.ProcessName.ToUpperInvariant();
            if (n.StartsWith("EMPIRESX") || n == "EMPIRES") return true;
        }
        return false;
    }

    public static string FindGameDir()
    {
        // 1. file cài nằm trong thư mục game (hoặc thư mục con của nó)
        string p = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        for (int i = 0; i < 3 && !string.IsNullOrEmpty(p); i++) {
            if (IsGameDir(p)) return p;
            p = Path.GetDirectoryName(p);
        }
        // 2. game đang chạy
        foreach (var pr in Process.GetProcesses()) {
            try {
                if (pr.ProcessName.ToUpperInvariant().StartsWith("EMPIRESX")) {
                    string d = Path.GetDirectoryName(pr.MainModule.FileName);
                    if (IsGameDir(d)) return d;
                }
            } catch { }
        }
        // 3. đường dẫn XArena thường gặp
        string[] subs = { @"Program Files\XArena\Game\AoE-HD", @"Program Files (x86)\XArena\Game\AoE-HD", @"XArena\Game\AoE-HD" };
        foreach (var drv in DriveInfo.GetDrives()) {
            try {
                if (drv.DriveType != DriveType.Fixed) continue;
                foreach (var s in subs) {
                    string d = Path.Combine(drv.RootDirectory.FullName, s);
                    if (IsGameDir(d)) return d;
                }
            } catch { }
        }
        return null;
    }

    public static byte[] Res(string name)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
    }

    public static string Install(string game)
    {
        string data = Path.Combine(game, "data");
        string orig = Path.Combine(data, "dsound_o.dll");
        string target = Path.Combine(data, "dsound.dll");
        string cu = Path.Combine(data, "dsound_mod_cu.dll");
        if (!File.Exists(target) && !File.Exists(orig))
            throw new Exception(UI.S("Không thấy data\\dsound.dll trong thư mục game. Bản game này không hợp với mod.",
                                     "data\\dsound.dll not found in the game folder. This game version does not fit the mod."));
        if (!File.Exists(orig)) File.Copy(target, orig);              // sao lưu bản gốc (chỉ lần đầu)
        if (File.Exists(cu)) { try { File.Delete(cu); } catch { } }
        if (File.Exists(target)) {
            // DLL đang được game nạp thì không ghi đè được, nhưng đổi tên được
            if (File.Exists(cu)) cu = Path.Combine(data, "dsound_mod_cu" + DateTime.Now.Ticks + ".dll");
            File.Move(target, cu);
        }
        File.WriteAllBytes(target, Res("aoetips_mod.dll"));
        foreach (var name in Cfg.AllFiles()) {   // nội dung tips: 3 cấp độ + đối thủ, tiếng Việt và tiếng Anh
            string tips = Path.Combine(game, name);
            if (File.Exists(tips)) File.Copy(tips, tips + ".bak", true);
            File.WriteAllBytes(tips, Res(name));
        }
        // giữ cài đặt cũ, chỉ bổ sung khoá mới
        Cfg.Load(game).Save(game);
        return GameRunning()
            ? UI.S("Đã cài mod. Game đang mở: hãy thoát và mở lại game để mod có hiệu lực.", "Mod installed. The game is running: restart it for the mod to take effect.")
            : UI.S("Đã cài mod. Mở game và vào trận để xem tips.", "Mod installed. Start the game and enter a match to see the tips.");
    }

    public static string Uninstall(string game)
    {
        string data = Path.Combine(game, "data");
        string orig = Path.Combine(data, "dsound_o.dll");
        if (!File.Exists(orig)) throw new Exception(UI.S("Mod chưa được cài trong thư mục này.", "The mod is not installed in this folder."));
        if (GameRunning()) throw new Exception(UI.S("Hãy thoát game trước khi gỡ mod.", "Close the game before uninstalling."));
        File.Copy(orig, Path.Combine(data, "dsound.dll"), true);
        File.Delete(orig);
        foreach (var f in Directory.GetFiles(data, "dsound_mod_cu*.dll")) { try { File.Delete(f); } catch { } }
        foreach (var n in Cfg.AllFiles()) {
            try { File.Delete(Path.Combine(game, n)); File.Delete(Path.Combine(game, n + ".bak")); } catch { }
        }
        foreach (var n in new[] { "aoe_tips.ini", "aoe_tips.log" }) {
            try { File.Delete(Path.Combine(game, n)); } catch { }
        }
        return UI.S("Đã gỡ mod. Game đã trở về như trước khi cài.", "Mod removed. The game is back to how it was before.");
    }

    // hỏi GitHub bản phát hành mới nhất; trả về (tag, url) nếu mới hơn bản này, không thì null
    public static string[] CheckUpdate()
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2
        using (var wc = new WebClient()) {
            wc.Headers[HttpRequestHeader.UserAgent] = "AoE-Tips-Installer";
            wc.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
            string json = wc.DownloadString("https://api.github.com/repos/" + Repo + "/releases/latest");
            var mt = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9][0-9.]*)\"");
            var mu = Regex.Match(json, "\"html_url\"\\s*:\\s*\"(https://github\\.com/[^\"]+/releases/tag/[^\"]+)\"");
            if (!mt.Success) return null;
            System.Version latest, mine = new System.Version(Version);
            if (!System.Version.TryParse(mt.Groups[1].Value.Contains(".") ? mt.Groups[1].Value : mt.Groups[1].Value + ".0", out latest)) return null;
            if (latest <= mine) return null;
            return new[] { mt.Groups[1].Value, mu.Success ? mu.Groups[1].Value : "https://github.com/" + Repo + "/releases/latest" };
        }
    }
}

// ---------------------------------------------------------------- giao diện
static class Theme
{
    public static readonly Color Bg = Color.FromArgb(24, 22, 20);
    public static readonly Color Panel = Color.FromArgb(36, 33, 30);
    public static readonly Color Line = Color.FromArgb(62, 56, 48);
    public static readonly Color Text = Color.FromArgb(236, 228, 214);
    public static readonly Color Muted = Color.FromArgb(160, 150, 134);
    public static readonly Color Gold = Color.FromArgb(222, 172, 76);
    public static readonly Color GoldDark = Color.FromArgb(170, 124, 42);
    public static readonly Color Green = Color.FromArgb(110, 196, 120);
    public static readonly Color Red = Color.FromArgb(232, 108, 92);
    public static Font F(float size, FontStyle st = FontStyle.Regular) { return new Font("Segoe UI", size, st); }
}

class FlatBtn : Button
{
    public bool Primary;
    bool hover;
    public FlatBtn(string text, bool primary)
    {
        Text = text; Primary = primary;
        FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand; Font = Theme.F(10.5f, FontStyle.Bold);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Round(r, 8)) {
            Color fill, fg, border;
            if (!Enabled) { fill = Theme.Panel; fg = Theme.Muted; border = Theme.Line; }
            else if (Primary) { fill = hover ? Theme.Gold : Theme.GoldDark; fg = Color.FromArgb(28, 22, 12); border = fill; }
            else { fill = hover ? Theme.Line : Theme.Panel; fg = Theme.Text; border = Theme.Line; }
            using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            using (var p = new Pen(border)) g.DrawPath(p, path);
            TextRenderer.DrawText(g, Text, Font, r, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
    public static GraphicsPath Round(Rectangle r, int rad)
    {
        var p = new GraphicsPath(); int d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }
}

class TabBtn : Label
{
    public bool Active;
    public TabBtn(string t) { Text = t; Cursor = Cursors.Hand; Font = Theme.F(10.5f, FontStyle.Bold); TextAlign = ContentAlignment.MiddleCenter; }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent.BackColor);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Active ? Theme.Gold : Theme.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        if (Active) using (var b = new SolidBrush(Theme.Gold)) e.Graphics.FillRectangle(b, 12, Height - 3, Width - 24, 3);
    }
}

class Header : Panel
{
    public Header() { DoubleBuffered = true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var b = new LinearGradientBrush(ClientRectangle, Color.FromArgb(70, 48, 22), Color.FromArgb(28, 24, 20), 0f))
            g.FillRectangle(b, ClientRectangle);
        // huy hiệu
        var badge = new Rectangle(24, 20, 56, 56);
        using (var b = new LinearGradientBrush(badge, Theme.Gold, Theme.GoldDark, 90f)) g.FillEllipse(b, badge);
        using (var p = new Pen(Color.FromArgb(255, 232, 170), 2)) g.DrawEllipse(p, badge);
        TextRenderer.DrawText(g, "AoE", Theme.F(13f, FontStyle.Bold), badge, Color.FromArgb(40, 26, 8),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g, "AoE Tips Mod", Theme.F(19f, FontStyle.Bold), new Point(94, 18), Theme.Text);
        TextRenderer.DrawText(g, UI.S("Gợi ý quân và nâng cấp ngay trong trận", "Unit and upgrade tips right in the match") + " · Rise of Rome HD (XArena) · v" + Mod.Version,
            Theme.F(9.5f), new Point(97, 54), Theme.Muted);
        using (var p = new Pen(Theme.GoldDark)) g.DrawLine(p, 0, Height - 1, Width, Height - 1);
    }
}

// nút chọn ngôn ngữ giao diện trên header: "VI | EN"
class LangSwitch : Control
{
    public event EventHandler Switch;
    public LangSwitch()
    {
        Cursor = Cursors.Hand; Size = new Size(96, 28);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }
    protected override void OnClick(EventArgs e)
    {
        var p = PointToClient(Cursor.Position);
        bool en = p.X >= Width / 2;
        if (en != UI.En && Switch != null) Switch(this, e);
        base.OnClick(e);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = FlatBtn.Round(r, 13)) {
            using (var b = new SolidBrush(Color.FromArgb(150, 20, 16, 12))) g.FillPath(b, path);
            using (var p = new Pen(Theme.GoldDark)) g.DrawPath(p, path);
        }
        var half = new Rectangle(UI.En ? Width / 2 : 0, 0, Width / 2, Height - 1);
        using (var path = FlatBtn.Round(Rectangle.Inflate(half, -3, -3), 10)) using (var b = new SolidBrush(Theme.GoldDark)) g.FillPath(b, path);
        TextRenderer.DrawText(g, "VI", Theme.F(9f, FontStyle.Bold), new Rectangle(0, 0, Width / 2, Height), UI.En ? Theme.Muted : Color.FromArgb(28, 22, 12),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g, "EN", Theme.F(9f, FontStyle.Bold), new Rectangle(Width / 2, 0, Width / 2, Height), UI.En ? Color.FromArgb(28, 22, 12) : Theme.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

// Trang hướng dẫn tự vẽ: chữ nhiều màu, tự xuống dòng, thanh cuộn mảnh màu vàng
class GuideView : Control
{
    struct Item { public int Kind; public string Key, Text; }
    readonly System.Collections.Generic.List<Item> items = new System.Collections.Generic.List<Item>();
    int scroll, contentH, dragY = -1, dragStart;
    readonly Font fH = Theme.F(11.5f, FontStyle.Bold), fT = Theme.F(10f), fK = Theme.F(10f, FontStyle.Bold);
    const int Pad = 12, KeyW = 120, Bar = 6;
    const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

    public GuideView()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Theme.Bg;
    }
    public void Add(int kind, string key, string text) { items.Add(new Item { Kind = kind, Key = key, Text = text }); Invalidate(); }

    int Indent(string t) { int n = 0; while (n < t.Length && t[n] == ' ') n++; return n; }

    // vẽ (g != null) hoặc chỉ đo; trả về chiều cao nội dung
    int DoLayout(Graphics g)
    {
        int w = Width - Pad * 2 - Bar - 8, y = Pad - scroll;
        foreach (var it in items) {
            if (it.Kind == 3) { y += 10; continue; }
            if (it.Kind == 0) {
                if (g != null) {
                    using (var b = new SolidBrush(Theme.Gold)) g.FillRectangle(b, Pad, y + 5, 3, 16);
                    TextRenderer.DrawText(g, it.Text, fH, new Point(Pad + 10, y), Theme.Gold, TextFormatFlags.NoPrefix);
                }
                y += TextRenderer.MeasureText(it.Text, fH).Height + 6;
                continue;
            }
            int x = Pad + 10, tw;
            if (it.Kind == 2) {
                if (g != null) {
                    var ks = TextRenderer.MeasureText(it.Key, fK);
                    var kr = new Rectangle(x + 8, y - 1, ks.Width + 6, ks.Height + 2);
                    using (var path = FlatBtn.Round(kr, 4)) using (var b = new SolidBrush(Theme.Panel)) using (var p = new Pen(Theme.Line)) { g.FillPath(b, path); g.DrawPath(p, path); }
                    TextRenderer.DrawText(g, it.Key, fK, new Point(x + 11, y), Theme.Gold, TextFormatFlags.NoPrefix);
                }
                x += KeyW;
            } else {
                int ind = Indent(it.Text);
                x += ind * 5;
            }
            string text = it.Kind == 2 ? it.Text : it.Text.TrimStart(' ');
            tw = w - (x - Pad);
            var sz = TextRenderer.MeasureText(text, fT, new Size(tw, 0), Wrap);
            if (g != null) TextRenderer.DrawText(g, text, fT, new Rectangle(x, y, tw, sz.Height), Theme.Text, Wrap);
            y += sz.Height + (it.Kind == 2 ? 7 : 3);
        }
        return y + scroll + Pad;
    }

    int MaxScroll { get { return Math.Max(0, contentH - Height); } }
    public void End() { contentH = DoLayout(null); ScrollTo(MaxScroll); }
    void ScrollTo(int v) { scroll = Math.Max(0, Math.Min(MaxScroll, v)); Invalidate(); }

    Rectangle Thumb()
    {
        if (contentH <= Height) return Rectangle.Empty;
        int th = Math.Max(30, Height * Height / contentH);
        int ty = MaxScroll == 0 ? 0 : (Height - th) * scroll / MaxScroll;
        return new Rectangle(Width - Bar - 2, ty, Bar, th);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        contentH = DoLayout(null);
        if (scroll > MaxScroll) scroll = MaxScroll;
        e.Graphics.Clear(BackColor);
        DoLayout(e.Graphics);
        var th = Thumb();
        if (!th.IsEmpty) {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Theme.Panel)) e.Graphics.FillRectangle(b, Width - Bar - 2, 0, Bar, Height);
            using (var path = FlatBtn.Round(th, 3)) using (var b = new SolidBrush(Theme.GoldDark)) e.Graphics.FillPath(b, path);
        }
    }
    protected override void OnMouseEnter(EventArgs e) { Focus(); base.OnMouseEnter(e); }
    protected override void OnMouseWheel(MouseEventArgs e) { ScrollTo(scroll - e.Delta / 3); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        var th = Thumb();
        if (th.IsEmpty || e.X < Width - Bar - 10) return;
        if (!th.Contains(e.Location)) ScrollTo(MaxScroll * e.Y / Math.Max(1, Height));
        dragY = e.Y; dragStart = scroll;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (dragY < 0) return;
        var th = Thumb();
        int range = Height - th.Height;
        if (range > 0) ScrollTo(dragStart + (e.Y - dragY) * MaxScroll / range);
    }
    protected override void OnMouseUp(MouseEventArgs e) { dragY = -1; }
    protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Down) ScrollTo(scroll + 40);
        else if (e.KeyCode == Keys.Up) ScrollTo(scroll - 40);
        else if (e.KeyCode == Keys.PageDown) ScrollTo(scroll + Height - 40);
        else if (e.KeyCode == Keys.PageUp) ScrollTo(scroll - Height + 40);
        else if (e.KeyCode == Keys.Home) ScrollTo(0);
        else if (e.KeyCode == Keys.End) ScrollTo(MaxScroll);
    }
}

class MainForm : Form
{
    TextBox txtDir;
    Label lblGame, lblMod, lblMsg, lblUpdate;
    FlatBtn btnInstall, btnUninstall, btnOpenDir, btnEditTips, btnLog;
    TabBtn[] tabs = new TabBtn[4];
    Panel pageInstall, pageGuide;
    SettingsPage pageSettings;
    Toggle tUpdate;
    string updateUrl;
    const int FW = 900, FH = 660;

    public string GameDir { get { return txtDir.Text.Trim(); } }
    public int Page { get; private set; }

    public MainForm(string dir, bool checkUpdate)
    {
        Text = UI.S("AoE Tips Mod - Cài đặt", "AoE Tips Mod - Setup");
        ClientSize = new Size(FW, FH);
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg; ForeColor = Theme.Text; Font = Theme.F(10f);
        AutoScaleMode = AutoScaleMode.Dpi;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        var header = new Header { Bounds = new Rectangle(0, 0, FW, 96) };
        var ls = new LangSwitch { Location = new Point(FW - 96 - 24, 18) };
        ls.Switch += delegate { UI.En = !UI.En; Prefs.Save(); Program.Restart = true; Close(); };
        header.Controls.Add(ls);
        lblUpdate = new Label { AutoSize = true, Location = new Point(FW - 24, 60), Font = Theme.F(9.5f, FontStyle.Bold | FontStyle.Underline),
                                ForeColor = Theme.Gold, BackColor = Color.Transparent, Cursor = Cursors.Hand, Visible = false };
        lblUpdate.Click += delegate { if (updateUrl != null) try { Process.Start(updateUrl); } catch { } };
        header.Controls.Add(lblUpdate);
        Controls.Add(header);

        var tabBar = new Panel { Bounds = new Rectangle(0, 96, FW, 44), BackColor = Theme.Bg };
        string[] names = UI.En ? new[] { "INSTALL", "APPEARANCE", "FEATURES", "GUIDE" } : new[] { "CÀI MOD", "TÙY CHỈNH", "TÍNH NĂNG", "HƯỚNG DẪN" };
        int[] widths = { 120, 140, 130, 140 };
        int tx = 16;
        for (int i = 0; i < 4; i++) {
            int k = i;
            tabs[i] = new TabBtn(names[i]) { Bounds = new Rectangle(tx, 0, widths[i], 44) };
            tabs[i].Click += delegate { ShowPageNo(k); };
            tabBar.Controls.Add(tabs[i]);
            tx += widths[i] + 4;
        }
        tabBar.Paint += (s, e) => { using (var p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, 0, 43, FW, 43); };
        Controls.Add(tabBar);

        var page = new Rectangle(0, 140, FW, FH - 140);
        pageInstall = new Panel { Bounds = page, BackColor = Theme.Bg };
        pageSettings = new SettingsPage(() => txtDir.Text.Trim(), TipsText) { Bounds = page, Visible = false };
        pageGuide = new Panel { Bounds = page, BackColor = Theme.Bg, Visible = false };
        Controls.Add(pageInstall); Controls.Add(pageSettings); Controls.Add(pageGuide);
        BuildInstallPage();
        BuildGuidePage();
        ShowPageNo(0);

        txtDir.Text = dir ?? Mod.FindGameDir() ?? "";
        Refresh2();
        pageSettings.Reload(true);
        Shown += delegate {
            ActiveControl = btnInstall; txtDir.SelectionLength = 0;
            if (checkUpdate && Prefs.CheckUpdate) StartUpdateCheck(false);
        };
    }

    GuideView guide;
    public void ShowGuide(bool end) { ShowPageNo(3); if (end) guide.End(); }

    public void ShowPageNo(int i)
    {
        Page = i;
        for (int k = 0; k < 4; k++) { tabs[k].Active = k == i; tabs[k].Invalidate(); }
        pageInstall.Visible = i == 0; pageSettings.Visible = i == 1 || i == 2; pageGuide.Visible = i == 3;
        if (i == 1 || i == 2) { pageSettings.SetMode(i - 1); pageSettings.Reload(false); }
    }

    // kiểm tra bản mới trên GitHub (chạy nền, lỗi mạng thì im lặng trừ khi người dùng bấm kiểm tra)
    void StartUpdateCheck(bool manual)
    {
        ThreadPool.QueueUserWorkItem(delegate {
            string[] r = null; bool fail = false;
            try { r = Mod.CheckUpdate(); } catch { fail = true; }
            try {
                BeginInvoke((Action)delegate {
                    if (r != null) {
                        updateUrl = r[1];
                        lblUpdate.Text = UI.S("Có bản mới v" + r[0] + " — bấm để tải", "New version v" + r[0] + " available — click to download");
                        lblUpdate.Visible = true;
                        lblUpdate.Left = FW - 24 - lblUpdate.PreferredWidth;
                    }
                    if (manual) {
                        lblMsg.ForeColor = fail ? Theme.Red : r != null ? Theme.Gold : Theme.Green;
                        lblMsg.Text = fail ? UI.S("Không kiểm tra được bản mới (không có mạng?).", "Could not check for updates (offline?).")
                                    : r != null ? UI.S("Có bản mới v" + r[0] + ". Bấm dòng chữ vàng trên cùng để tải.", "Version v" + r[0] + " is available. Click the gold link at the top to download.")
                                    : UI.S("Bạn đang dùng bản mới nhất (v" + Mod.Version + ").", "You have the latest version (v" + Mod.Version + ").");
                    }
                });
            } catch { }
        });
    }

    // nội dung tips cho khung xem trước: ưu tiên file trong thư mục game (có thể đã được sửa)
    string TipsText(string name)
    {
        try {
            string p = Path.Combine(txtDir.Text.Trim(), name);
            if (Mod.IsGameDir(txtDir.Text.Trim()) && File.Exists(p)) return File.ReadAllText(p, System.Text.Encoding.UTF8);
        } catch { }
        return System.Text.Encoding.UTF8.GetString(Mod.Res(name));
    }

    Label L(Control parent, string text, int x, int y, Font f, Color c)
    {
        var l = new Label { Text = text, Location = new Point(x, y), AutoSize = true, Font = f, ForeColor = c, BackColor = Color.Transparent };
        parent.Controls.Add(l); return l;
    }

    void BuildInstallPage()
    {
        var p = pageInstall;
        L(p, UI.S("THƯ MỤC GAME", "GAME FOLDER"), 28, 20, Theme.F(9f, FontStyle.Bold), Theme.Muted);
        L(p, UI.S("Thư mục AoE-HD, nơi có file EMPIRESX.EXE. Bộ cài đã tự tìm; nếu sai, bấm \"Chọn...\".",
                  "The AoE-HD folder that contains EMPIRESX.EXE. The installer found it; if it is wrong, click \"Browse...\"."),
            28, 40, Theme.F(9.5f), Theme.Muted);

        var box = new Panel { Bounds = new Rectangle(28, 68, 700, 36), BackColor = Theme.Panel };
        box.Paint += (s, e) => { using (var pen = new Pen(Theme.Line)) e.Graphics.DrawRectangle(pen, 0, 0, box.Width - 1, box.Height - 1); };
        txtDir = new TextBox { Bounds = new Rectangle(10, 8, 682, 22), BorderStyle = BorderStyle.None, BackColor = Theme.Panel, ForeColor = Theme.Text, Font = Theme.F(10.5f) };
        txtDir.TextChanged += delegate { Refresh2(); };
        box.Controls.Add(txtDir);
        p.Controls.Add(box);

        var browse = new FlatBtn(UI.S("Chọn...", "Browse..."), false) { Bounds = new Rectangle(738, 68, 134, 36) };
        browse.Click += delegate { Browse(); };
        p.Controls.Add(browse);

        // trạng thái
        var st = new Panel { Bounds = new Rectangle(28, 122, 844, 78), BackColor = Theme.Panel };
        st.Paint += (s, e) => { using (var pen = new Pen(Theme.Line)) e.Graphics.DrawRectangle(pen, 0, 0, st.Width - 1, st.Height - 1); };
        L(st, "Game:", 18, 14, Theme.F(10f), Theme.Muted);
        L(st, "Mod:", 18, 44, Theme.F(10f), Theme.Muted);
        lblGame = L(st, "", 80, 14, Theme.F(10f, FontStyle.Bold), Theme.Text);
        lblMod = L(st, "", 80, 44, Theme.F(10f, FontStyle.Bold), Theme.Text);
        p.Controls.Add(st);

        btnInstall = new FlatBtn(UI.S("CÀI MOD", "INSTALL MOD"), true) { Bounds = new Rectangle(28, 222, 420, 56) };
        btnInstall.Font = Theme.F(12f, FontStyle.Bold);
        btnInstall.Click += delegate { Run(true); };
        p.Controls.Add(btnInstall);
        btnUninstall = new FlatBtn(UI.S("Gỡ mod", "Uninstall"), false) { Bounds = new Rectangle(462, 222, 410, 56) };
        btnUninstall.Click += delegate { Run(false); };
        p.Controls.Add(btnUninstall);

        lblMsg = new Label { Bounds = new Rectangle(28, 292, 844, 46), Font = Theme.F(10f), ForeColor = Theme.Muted, BackColor = Color.Transparent };
        lblMsg.Text = UI.S("Có thể cài khi game đang mở; mod có hiệu lực từ lần mở game tiếp theo.\r\nSau khi cài, vào tab TÙY CHỈNH và TÍNH NĂNG để chỉnh theo ý bạn.",
                           "You can install while the game is running; the mod takes effect the next time the game starts.\r\nAfter installing, use the APPEARANCE and FEATURES tabs to set it up your way.");
        p.Controls.Add(lblMsg);

        L(p, UI.S("TIỆN ÍCH", "TOOLS"), 28, 350, Theme.F(9f, FontStyle.Bold), Theme.Muted);
        btnOpenDir = new FlatBtn(UI.S("Mở thư mục game", "Open game folder"), false) { Bounds = new Rectangle(28, 374, 200, 40) };
        btnOpenDir.Font = Theme.F(10f);
        btnOpenDir.Click += delegate { try { Process.Start("explorer.exe", "\"" + txtDir.Text.Trim() + "\""); } catch { } };
        p.Controls.Add(btnOpenDir);
        btnEditTips = new FlatBtn(UI.S("Sửa nội dung tips", "Edit tips text"), false) { Bounds = new Rectangle(240, 374, 200, 40) };
        btnEditTips.Font = Theme.F(10f);
        btnEditTips.Click += delegate {
            var c = Cfg.Load(txtDir.Text.Trim());
            string f = Path.Combine(txtDir.Text.Trim(), Cfg.LevelFile(c.Lang, c.Level));
            if (File.Exists(f)) try { Process.Start("notepad.exe", "\"" + f + "\""); } catch { }
        };
        p.Controls.Add(btnEditTips);
        btnLog = new FlatBtn(UI.S("Xem log của mod", "View mod log"), false) { Bounds = new Rectangle(452, 374, 200, 40) };
        btnLog.Font = Theme.F(10f);
        btnLog.Click += delegate {
            string f = Path.Combine(txtDir.Text.Trim(), "aoe_tips.log");
            if (File.Exists(f)) try { Process.Start("notepad.exe", "\"" + f + "\""); } catch { }
            else { lblMsg.ForeColor = Theme.Muted; lblMsg.Text = UI.S("Chưa có file log. Mod tạo log sau khi bạn mở game lần đầu.", "No log yet. The mod writes it after the game starts once."); }
        };
        p.Controls.Add(btnLog);
        var btnCheck = new FlatBtn(UI.S("Kiểm tra bản mới", "Check for updates"), false) { Bounds = new Rectangle(664, 374, 208, 40) };
        btnCheck.Font = Theme.F(10f);
        btnCheck.Click += delegate { lblMsg.ForeColor = Theme.Muted; lblMsg.Text = UI.S("Đang kiểm tra...", "Checking..."); StartUpdateCheck(true); };
        p.Controls.Add(btnCheck);
        L(p, UI.S("\"Sửa nội dung tips\" mở file tips của cấp độ đang chọn bằng Notepad. Lưu file là mod tự cập nhật, kể cả khi game đang mở.",
                  "\"Edit tips text\" opens the tips file of the chosen level in Notepad. Saving it updates the mod, even while the game runs."),
            28, 424, Theme.F(9f), Theme.Muted);
        tUpdate = new Toggle(UI.S("Tự kiểm tra bản mới trên GitHub khi mở bộ cài", "Check GitHub for a new version when the installer opens")) { Bounds = new Rectangle(28, 456, 600, 26) };
        tUpdate.On = Prefs.CheckUpdate;
        tUpdate.Changed += delegate { Prefs.CheckUpdate = tUpdate.On; Prefs.Save(); };
        p.Controls.Add(tUpdate);
    }

    void BuildGuidePage()
    {
        var rt = guide = new GuideView { Bounds = new Rectangle(16, 10, FW - 32, FH - 140 - 20) };
        Action<string, string> H = (v, e) => rt.Add(0, null, UI.S(v, e));
        Action<string, string> T = (v, e) => rt.Add(1, null, UI.S(v, e));
        Action<string, string, string> K = (k, v, e) => rt.Add(2, k, UI.S(v, e));
        Action<string, string, string, string> K2 = (kv, ke, v, e) => rt.Add(2, UI.S(kv, ke), UI.S(v, e));
        Action Gap = () => rt.Add(3, null, "");
        H("Mod làm gì?", "What does the mod do?");
        T("Khi vào trận, góc màn hình hiện:", "In a match, a corner of the screen shows:");
        T("   • Dân tộc bạn đang chơi (mod tự nhận ra) và đặc điểm của dân đó", "   • The civilization you play (detected automatically) and its traits");
        T("   • Đồng hồ trận và mốc nên lên đời tiếp theo", "   • The match clock and when to reach the next age");
        T("   • Quân nên đánh và nâng cấp nên làm ở đời hiện tại; nâng cấp đã làm tự biến mất", "   • Units to build and upgrades to research in your current age; finished upgrades disappear");
        T("   • Đối thủ là dân gì và cách đánh với họ; mẹo riêng cho bản đồ nước", "   • Which civs your enemies play and how to beat them; extra tips on water maps");
        T("Có 3 cấp độ hướng dẫn (Người mới, Cơ bản, Nâng cao), bằng tiếng Việt hoặc tiếng Anh.", "There are 3 guide levels (Beginner, Standard, Advanced), in Vietnamese or English.");
        T("Mod cũng tự bật F4 và F11 của game khi vào trận. Tips chỉ hiện trong trận, không hiện ở menu.", "The mod also turns on the game's F4 and F11 panels in a match. Tips only show in matches, not in menus.");
        Gap();
        H("Cách cài", "How to install");
        T("   1. Ở tab CÀI MOD, kiểm tra ô THƯ MỤC GAME. Bộ cài đã tự tìm thư mục game.", "   1. On the INSTALL tab, check the GAME FOLDER box. The installer looks for it by itself.");
        T("       Nếu ô trống hoặc sai, bấm \"Chọn...\" và chọn thư mục AoE-HD (có file EMPIRESX.EXE).", "       If it is empty or wrong, click \"Browse...\" and pick the AoE-HD folder (with EMPIRESX.EXE).");
        T("       Mặc định thường là C:\\Program Files\\XArena\\Game\\AoE-HD", "       It is usually C:\\Program Files\\XArena\\Game\\AoE-HD");
        T("   2. Bấm CÀI MOD. Khi dòng Mod chuyển sang \"Đã cài\" là xong.", "   2. Click INSTALL MOD. When the Mod line says \"Installed\", you are done.");
        T("   3. Nếu game đang mở, hãy thoát rồi mở lại game.", "   3. If the game is running, close it and start it again.");
        T("   4. (Tuỳ chọn) Chỉnh ở tab TÙY CHỈNH và TÍNH NĂNG rồi bấm LƯU CÀI ĐẶT.", "   4. (Optional) Adjust the APPEARANCE and FEATURES tabs, then click SAVE SETTINGS.");
        T("Mẹo: chép file cài này vào thư mục game rồi chạy, bộ cài sẽ nhận đúng thư mục ngay.", "Tip: copy this installer into the game folder and run it there; it picks the right folder at once.");
        T("Có bản mod mới thì chỉ cần chạy bản mới và bấm CÀI MOD, không cần gỡ bản cũ. Cài đặt của bạn được giữ lại.", "For a new version, just run it and click INSTALL MOD; no need to uninstall first. Your settings are kept.");
        Gap();
        H("Phím tắt trong trận (mặc định, đổi được ở tab TÍNH NĂNG)", "In-match hotkeys (defaults, change them on the FEATURES tab)");
        K("F7", "Ẩn / hiện tips", "Show / hide the tips");
        K("F9", "Đổi góc hiển thị (4 góc màn hình)", "Move to another screen corner");
        K("Shift+F9", "Đổi cấp độ hướng dẫn: Người mới → Cơ bản → Nâng cao", "Change guide level: Beginner → Standard → Advanced");
        K("F8", "Xem tips của dân tộc khác (Shift+F8 để lùi lại)", "Browse other civilizations (Shift+F8 to go back)");
        K("F6", "Quay về tips dân tộc của bạn", "Back to your own civilization");
        T("Các phím này không trùng với phím chức năng của game.", "These keys do not clash with the game's own keys.");
        Gap();
        H("Tab TÙY CHỈNH", "APPEARANCE tab");
        K2("Cấp độ", "Level", "Người mới · Cơ bản · Nâng cao", "Beginner · Standard · Advanced");
        K2("Chữ", "Text", "Font, cỡ chữ (tự động hoặc 9–24 px), độ rộng khung, chữ đậm, viền đen", "Font, size (auto or 9–24 px), box width, bold, black outline");
        K2("Màu", "Colors", "Chọn bảng màu dựng sẵn, hoặc bấm vào từng ô màu để tự chọn", "Pick a preset palette, or click each swatch to choose your own");
        K2("Hiển thị", "Display", "Góc màn hình; tự ẩn sau N phút; ẩn/hiện dòng đặc điểm, nâng cấp; tự bật F4/F11", "Screen corner; auto-hide after N minutes; traits and upgrade lines; auto F4/F11");
        Gap();
        H("Tab TÍNH NĂNG (mỗi tính năng đều bật/tắt được)", "FEATURES tab (each one can be turned on or off)");
        K2("Theo đời", "By age", "Chỉ hiện mục của đời bạn đang ở", "Show only the section for the age you are in");
        K2("Đồng hồ", "Clock", "Thời gian trận và mốc nên lên đời 2/3/4 (đổi số phút được); trễ mốc thì chữ đỏ", "Match time and target minutes for ages 2/3/4 (adjustable); turns red when late");
        K2("Nâng cấp", "Upgrades", "Nâng cấp đã nghiên cứu tự biến mất khỏi danh sách", "Researched upgrades drop off the list");
        K2("Đối thủ", "Enemies", "Dân tộc của đối thủ và cách đánh với họ", "Enemy civilizations and how to beat them");
        K2("Bản đồ nước", "Water map", "Mẹo đánh thuyền khi chơi bản đồ đảo, ven biển, Địa Trung Hải...", "Naval tips on island, coastal, Mediterranean... maps");
        K2("Ngôn ngữ", "Language", "Nội dung tips bằng tiếng Việt hoặc tiếng Anh", "Tips text in Vietnamese or English");
        K2("Phím tắt", "Hotkeys", "Chọn phím riêng cho từng việc (F1, F2, F6–F9, F12)", "Choose your own key for each action (F1, F2, F6–F9, F12)");
        T("Khung XEM TRƯỚC cho thấy ngay tips sẽ trông thế nào. Bấm LƯU CÀI ĐẶT để áp dụng; nếu game đang mở, mod tự áp dụng trong khoảng 1 giây.",
          "The PREVIEW shows how the tips will look. Click SAVE SETTINGS to apply; if the game is running, the mod picks it up within about 1 second.");
        T("Muốn tự viết tips: ở tab CÀI MOD bấm \"Sửa nội dung tips\". Lưu file là mod tự cập nhật.", "To write your own tips: on the INSTALL tab click \"Edit tips text\". Saving the file updates the mod.");
        Gap();
        H("Bản mới", "Updates");
        T("Bộ cài tự hỏi GitHub xem có bản mới không (tắt được ở tab CÀI MOD). Có bản mới thì dòng chữ vàng hiện trên cùng, bấm vào để tải.",
          "The installer asks GitHub whether a new version exists (you can turn this off on the INSTALL tab). If there is one, a gold link appears at the top; click it to download.");
        Gap();
        H("Gỡ mod", "Uninstall");
        T("Thoát game, mở bộ cài này và bấm \"Gỡ mod\". Game sẽ trở về như trước khi cài mod.", "Close the game, open this installer and click \"Uninstall\". The game goes back to how it was.");
        Gap();
        H("Lưu ý", "Notes");
        T("   • Mod chỉ dùng cho bản AoE-HD của XArena. Với bản game khác, tips có thể không hiện.", "   • The mod is made for the XArena AoE-HD build. With other versions the tips may not show.");
        T("   • Mod chỉ hiển thị thông tin, không can thiệp vào lối chơi.", "   • The mod only displays information; it does not change gameplay.");
        T("   • Một số phần mềm diệt virus có thể cảnh báo vì mod thay file data\\dsound.dll của game.", "   • Some antivirus programs may warn because the mod replaces the game's data\\dsound.dll.");
        T("      Nếu bị chặn, hãy cho phép file này.", "      If it is blocked, allow this file.");
        T("   • Nếu tips không hiện hoặc bị lỗi, gửi file aoe_tips.log (trong thư mục game)", "   • If the tips do not show or look wrong, send aoe_tips.log (in the game folder)");
        T("      cho người đã đưa mod cho bạn.", "      to whoever gave you the mod.");
        pageGuide.Controls.Add(rt);
    }

    void Browse()
    {
        using (var dlg = new FolderBrowserDialog()) {
            dlg.Description = UI.S("Chọn thư mục game AoE-HD (thư mục có file EMPIRESX.EXE)", "Pick the AoE-HD game folder (the one with EMPIRESX.EXE)");
            dlg.ShowNewFolderButton = false;
            if (Directory.Exists(txtDir.Text)) dlg.SelectedPath = txtDir.Text;
            while (dlg.ShowDialog(this) == DialogResult.OK) {
                if (Mod.IsGameDir(dlg.SelectedPath)) { txtDir.Text = dlg.SelectedPath; return; }
                MessageBox.Show(this, UI.S("Thư mục này không có EMPIRESX.EXE:\n", "This folder has no EMPIRESX.EXE:\n") + dlg.SelectedPath
                    + UI.S("\n\nHãy chọn lại thư mục game AoE-HD.", "\n\nPlease pick the AoE-HD game folder."),
                    "AoE Tips Mod", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    void Refresh2()
    {
        string d = txtDir.Text.Trim();
        bool ok = Mod.IsGameDir(d);
        bool inst = ok && Mod.IsInstalled(d);
        lblGame.Text = ok ? UI.S("✔  Đã tìm thấy game", "✔  Game found")
                     : (d.Length == 0 ? UI.S("✖  Chưa chọn thư mục game", "✖  No game folder chosen") : UI.S("✖  Thư mục này không phải thư mục game", "✖  This is not the game folder"));
        lblGame.ForeColor = ok ? Theme.Green : Theme.Red;
        lblMod.Text = !ok ? "—" : inst ? UI.S("✔  Đã cài", "✔  Installed") : UI.S("Chưa cài", "Not installed");
        lblMod.ForeColor = inst ? Theme.Green : Theme.Muted;
        btnInstall.Enabled = ok;
        btnInstall.Text = inst ? UI.S("CÀI LẠI / CẬP NHẬT", "REINSTALL / UPDATE") : UI.S("CÀI MOD", "INSTALL MOD");
        btnUninstall.Enabled = inst;
        btnOpenDir.Enabled = ok; btnEditTips.Enabled = inst; btnLog.Enabled = ok;
        foreach (var b in new[] { btnInstall, btnUninstall, btnOpenDir, btnEditTips, btnLog }) b.Invalidate();
    }

    void Run(bool install)
    {
        string d = txtDir.Text.Trim();
        try {
            lblMsg.ForeColor = Theme.Green;
            lblMsg.Text = install ? Mod.Install(d) : Mod.Uninstall(d);
        } catch (UnauthorizedAccessException) {
            lblMsg.ForeColor = Theme.Red;
            lblMsg.Text = UI.S("Không đủ quyền ghi vào thư mục game. Hãy chạy bộ cài bằng quyền Administrator.", "No permission to write to the game folder. Run the installer as Administrator.");
        } catch (Exception ex) {
            lblMsg.ForeColor = Theme.Red;
            lblMsg.Text = UI.S("Lỗi: ", "Error: ") + ex.Message;
        }
        Refresh2();
        pageSettings.Reload(true);
    }
}
