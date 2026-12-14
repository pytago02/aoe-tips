// Bộ cài AoE Tips Mod (WinForms, C# 5 — biên dịch bằng csc.exe có sẵn trong Windows).
// Các file của mod được nhúng làm resource: aoetips_mod.dll, aoe_tips.txt.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        // chế độ dòng lệnh (không giao diện): --install <thư mục game> | --uninstall <thư mục game>
        // kết quả ghi vào %TEMP%\aoe_tips_setup.txt
        if (args.Length >= 2 && (args[0] == "--install" || args[0] == "--uninstall")) {
            string msg;
            try {
                if (!Mod.IsGameDir(args[1])) throw new Exception("Không phải thư mục game: " + args[1]);
                msg = args[0] == "--install" ? Mod.Install(args[1]) : Mod.Uninstall(args[1]);
            } catch (Exception ex) { msg = "Lỗi: " + ex.Message; Environment.ExitCode = 1; }
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "aoe_tips_setup.txt"), msg); } catch { }
            return;
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var f = new MainForm();
        // --shot <file.png> [guide]: chụp giao diện ra ảnh để kiểm tra (không cài gì)
        if (args.Length >= 2 && args[0] == "--shot") {
            if (args.Length >= 3) f.ShowGuide(args[2] == "end");
            f.Shown += delegate {
                Application.DoEvents();
                var bmp = new Bitmap(f.Width, f.Height);
                f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                bmp.Save(args[1]);
                f.Close();
            };
        }
        Application.Run(f);
    }
}

static class Mod
{
    public const string Version = "1.0";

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

    static byte[] Res(string name)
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
            throw new Exception("Không thấy data\\dsound.dll trong thư mục game. Bản game này không hợp với mod.");
        if (!File.Exists(orig)) File.Copy(target, orig);              // sao lưu bản gốc (chỉ lần đầu)
        if (File.Exists(cu)) { try { File.Delete(cu); } catch { } }
        if (File.Exists(target)) {
            // DLL đang được game nạp thì không ghi đè được, nhưng đổi tên được
            if (File.Exists(cu)) cu = Path.Combine(data, "dsound_mod_cu" + DateTime.Now.Ticks + ".dll");
            File.Move(target, cu);
        }
        File.WriteAllBytes(target, Res("aoetips_mod.dll"));
        string tips = Path.Combine(game, "aoe_tips.txt");
        byte[] newTips = Res("aoe_tips.txt");
        if (File.Exists(tips)) File.Copy(tips, tips + ".bak", true);
        File.WriteAllBytes(tips, newTips);
        string ini = Path.Combine(game, "aoe_tips.ini");
        if (!File.Exists(ini))
            File.WriteAllText(ini, "corner=1\r\nfont=0\r\nvisible=1\r\nauto_f4=1\r\nauto_f11=1\r\n");
        return GameRunning()
            ? "Đã cài mod. Game đang mở: hãy thoát và mở lại game để mod có hiệu lực."
            : "Đã cài mod. Mở game và vào trận để xem tips.";
    }

    public static string Uninstall(string game)
    {
        string data = Path.Combine(game, "data");
        string orig = Path.Combine(data, "dsound_o.dll");
        if (!File.Exists(orig)) throw new Exception("Mod chưa được cài trong thư mục này.");
        if (GameRunning()) throw new Exception("Hãy thoát game trước khi gỡ mod.");
        File.Copy(orig, Path.Combine(data, "dsound.dll"), true);
        File.Delete(orig);
        foreach (var f in Directory.GetFiles(data, "dsound_mod_cu*.dll")) { try { File.Delete(f); } catch { } }
        foreach (var n in new[] { "aoe_tips.txt", "aoe_tips.txt.bak", "aoe_tips.ini", "aoe_tips.log" }) {
            try { File.Delete(Path.Combine(game, n)); } catch { }
        }
        return "Đã gỡ mod. Game đã trở về như trước khi cài.";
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
        TextRenderer.DrawText(g, "Gợi ý quân và nâng cấp ngay trong trận · Rise of Rome HD (XArena) · v" + Mod.Version,
            Theme.F(9.5f), new Point(97, 54), Theme.Muted);
        using (var p = new Pen(Theme.GoldDark)) g.DrawLine(p, 0, Height - 1, Width, Height - 1);
    }
}

// Trang hướng dẫn tự vẽ: chữ nhiều màu, tự xuống dòng, thanh cuộn mảnh màu vàng
class GuideView : Control
{
    struct Item { public int Kind; public string Key, Text; }
    readonly System.Collections.Generic.List<Item> items = new System.Collections.Generic.List<Item>();
    int scroll, contentH, dragY = -1, dragStart;
    readonly Font fH = Theme.F(11.5f, FontStyle.Bold), fT = Theme.F(10f), fK = Theme.F(10f, FontStyle.Bold);
    const int Pad = 12, KeyW = 110, Bar = 6;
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
    Label lblGame, lblMod, lblMsg;
    FlatBtn btnInstall, btnUninstall;
    TabBtn tabInstall, tabGuide;
    Panel pageInstall, pageGuide;

    public MainForm()
    {
        Text = "AoE Tips Mod - Cài đặt";
        ClientSize = new Size(680, 520);
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg; ForeColor = Theme.Text; Font = Theme.F(10f);
        AutoScaleMode = AutoScaleMode.Dpi;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        var header = new Header { Bounds = new Rectangle(0, 0, 680, 96) };
        Controls.Add(header);

        var tabs = new Panel { Bounds = new Rectangle(0, 96, 680, 44), BackColor = Theme.Bg };
        tabInstall = new TabBtn("CÀI ĐẶT") { Bounds = new Rectangle(16, 0, 130, 44) };
        tabGuide = new TabBtn("HƯỚNG DẪN") { Bounds = new Rectangle(150, 0, 140, 44) };
        tabInstall.Click += delegate { ShowPage(true); };
        tabGuide.Click += delegate { ShowPage(false); };
        tabs.Controls.Add(tabInstall); tabs.Controls.Add(tabGuide);
        tabs.Paint += (s, e) => { using (var p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, 0, 43, 680, 43); };
        Controls.Add(tabs);

        pageInstall = new Panel { Bounds = new Rectangle(0, 140, 680, 380), BackColor = Theme.Bg };
        pageGuide = new Panel { Bounds = new Rectangle(0, 140, 680, 380), BackColor = Theme.Bg, Visible = false };
        Controls.Add(pageInstall); Controls.Add(pageGuide);
        BuildInstallPage();
        BuildGuidePage();
        ShowPage(true);

        string d = Mod.FindGameDir();
        txtDir.Text = d ?? "";
        Refresh2();
    }

    GuideView guide;
    public void ShowGuide(bool end) { ShowPage(false); if (end) guide.End(); }

    void ShowPage(bool install)
    {
        tabInstall.Active = install; tabGuide.Active = !install;
        pageInstall.Visible = install; pageGuide.Visible = !install;
        tabInstall.Invalidate(); tabGuide.Invalidate();
    }

    Label L(Control parent, string text, int x, int y, Font f, Color c)
    {
        var l = new Label { Text = text, Location = new Point(x, y), AutoSize = true, Font = f, ForeColor = c, BackColor = Color.Transparent };
        parent.Controls.Add(l); return l;
    }

    void BuildInstallPage()
    {
        var p = pageInstall;
        L(p, "THƯ MỤC GAME", 28, 20, Theme.F(9f, FontStyle.Bold), Theme.Muted);
        L(p, "Thư mục AoE-HD, nơi có file EMPIRESX.EXE. Bộ cài đã tự tìm; nếu sai, bấm \"Chọn...\".",
            28, 40, Theme.F(9.5f), Theme.Muted);

        var box = new Panel { Bounds = new Rectangle(28, 68, 500, 36), BackColor = Theme.Panel };
        box.Paint += (s, e) => { using (var pen = new Pen(Theme.Line)) e.Graphics.DrawRectangle(pen, 0, 0, box.Width - 1, box.Height - 1); };
        txtDir = new TextBox { Bounds = new Rectangle(10, 8, 482, 22), BorderStyle = BorderStyle.None, BackColor = Theme.Panel, ForeColor = Theme.Text, Font = Theme.F(10.5f) };
        txtDir.TextChanged += delegate { Refresh2(); };
        box.Controls.Add(txtDir);
        p.Controls.Add(box);

        var browse = new FlatBtn("Chọn...", false) { Bounds = new Rectangle(538, 68, 114, 36) };
        browse.Click += delegate { Browse(); };
        p.Controls.Add(browse);

        // trạng thái
        var st = new Panel { Bounds = new Rectangle(28, 122, 624, 78), BackColor = Theme.Panel };
        st.Paint += (s, e) => { using (var pen = new Pen(Theme.Line)) e.Graphics.DrawRectangle(pen, 0, 0, st.Width - 1, st.Height - 1); };
        L(st, "Game:", 18, 14, Theme.F(10f), Theme.Muted);
        L(st, "Mod:", 18, 44, Theme.F(10f), Theme.Muted);
        lblGame = L(st, "", 80, 14, Theme.F(10f, FontStyle.Bold), Theme.Text);
        lblMod = L(st, "", 80, 44, Theme.F(10f, FontStyle.Bold), Theme.Text);
        p.Controls.Add(st);

        btnInstall = new FlatBtn("CÀI MOD", true) { Bounds = new Rectangle(28, 222, 300, 52) };
        btnInstall.Font = Theme.F(12f, FontStyle.Bold);
        btnInstall.Click += delegate { Run(true); };
        p.Controls.Add(btnInstall);
        btnUninstall = new FlatBtn("Gỡ mod", false) { Bounds = new Rectangle(342, 222, 310, 52) };
        btnUninstall.Click += delegate { Run(false); };
        p.Controls.Add(btnUninstall);

        lblMsg = new Label { Bounds = new Rectangle(28, 290, 624, 60), Font = Theme.F(10f), ForeColor = Theme.Muted, BackColor = Color.Transparent };
        lblMsg.Text = "Có thể cài khi game đang mở; mod có hiệu lực từ lần mở game tiếp theo.\r\nXem tab HƯỚNG DẪN để biết phím tắt trong trận.";
        p.Controls.Add(lblMsg);
    }

    void BuildGuidePage()
    {
        var rt = guide = new GuideView { Bounds = new Rectangle(16, 10, 648, 360) };
        Action<string> H = t => rt.Add(0, null, t);
        Action<string> T = t => rt.Add(1, null, t);
        Action<string, string> K = (k, t) => rt.Add(2, k, t);
        Action Gap = () => rt.Add(3, null, "");
        H("Mod làm gì?");
        T("Khi vào trận, góc trên bên phải màn hình hiện:");
        T("   • Dân tộc bạn đang chơi (mod tự nhận ra) và đặc điểm của dân đó");
        T("   • Đời 3, đời 4 nên đánh quân gì");
        T("   • Nên nâng cấp gì, ở nhà nào (BM, BC, BS, BP...)");
        T("Mod cũng tự bật F4 và F11 của game khi vào trận. Tips chỉ hiện trong trận, không hiện ở menu.");
        Gap();
        H("Cách cài");
        T("   1. Ở tab CÀI ĐẶT, kiểm tra ô THƯ MỤC GAME. Bộ cài đã tự tìm thư mục game.");
        T("       Nếu ô trống hoặc sai, bấm \"Chọn...\" và chọn thư mục AoE-HD (có file EMPIRESX.EXE).");
        T("       Mặc định thường là C:\\Program Files\\XArena\\Game\\AoE-HD");
        T("   2. Bấm CÀI MOD. Khi dòng Mod chuyển sang \"Đã cài\" là xong.");
        T("   3. Nếu game đang mở, hãy thoát rồi mở lại game.");
        T("Mẹo: chép file cài này vào thư mục game rồi chạy, bộ cài sẽ nhận đúng thư mục ngay.");
        T("Có bản mod mới thì chỉ cần chạy bản mới và bấm CÀI MOD, không cần gỡ bản cũ.");
        Gap();
        H("Phím tắt trong trận");
        K("F7", "Ẩn / hiện tips");
        K("F9", "Đổi góc hiển thị (4 góc màn hình)");
        K("F8", "Xem tips của dân tộc khác (Shift+F8 để lùi lại)");
        K("F6", "Quay về tips dân tộc của bạn");
        T("Các phím này không trùng với phím chức năng của game.");
        Gap();
        H("Tuỳ chỉnh (không bắt buộc)");
        T("Mở file aoe_tips.ini trong thư mục game bằng Notepad:");
        K("font=0", "Cỡ chữ; 0 = tự chọn theo màn hình, hoặc ghi số, ví dụ font=12");
        K("auto_f4=1", "Tự bật F4 khi vào trận (đổi thành 0 để tắt)");
        K("auto_f11=1", "Tự bật F11 khi vào trận (đổi thành 0 để tắt)");
        T("Có thể sửa nội dung tips trong file aoe_tips.txt (thư mục game). Sửa xong, mở lại game là thấy nội dung mới.");
        Gap();
        H("Gỡ mod");
        T("Thoát game, mở bộ cài này và bấm \"Gỡ mod\". Game sẽ trở về như trước khi cài mod.");
        Gap();
        H("Lưu ý");
        T("   • Mod chỉ dùng cho bản AoE-HD của XArena. Với bản game khác, tips có thể không hiện.");
        T("   • Mod chỉ hiển thị thông tin, không can thiệp vào lối chơi.");
        T("   • Một số phần mềm diệt virus có thể cảnh báo vì mod thay file data\\dsound.dll của game.");
        T("      Nếu bị chặn, hãy cho phép file này.");
        T("   • Nếu tips không hiện hoặc bị lỗi, gửi file aoe_tips.log (trong thư mục game)");
        T("      cho người đã đưa mod cho bạn.");
        pageGuide.Controls.Add(rt);
    }

    void Browse()
    {
        using (var dlg = new FolderBrowserDialog()) {
            dlg.Description = "Chọn thư mục game AoE-HD (thư mục có file EMPIRESX.EXE)";
            dlg.ShowNewFolderButton = false;
            if (Directory.Exists(txtDir.Text)) dlg.SelectedPath = txtDir.Text;
            while (dlg.ShowDialog(this) == DialogResult.OK) {
                if (Mod.IsGameDir(dlg.SelectedPath)) { txtDir.Text = dlg.SelectedPath; return; }
                MessageBox.Show(this, "Thư mục này không có EMPIRESX.EXE:\n" + dlg.SelectedPath + "\n\nHãy chọn lại thư mục game AoE-HD.",
                    "AoE Tips Mod", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    void Refresh2()
    {
        string d = txtDir.Text.Trim();
        bool ok = Mod.IsGameDir(d);
        bool inst = ok && Mod.IsInstalled(d);
        lblGame.Text = ok ? "✔  Đã tìm thấy game" : (d.Length == 0 ? "✖  Chưa chọn thư mục game" : "✖  Thư mục này không phải thư mục game");
        lblGame.ForeColor = ok ? Theme.Green : Theme.Red;
        lblMod.Text = !ok ? "—" : inst ? "✔  Đã cài" : "Chưa cài";
        lblMod.ForeColor = inst ? Theme.Green : Theme.Muted;
        btnInstall.Enabled = ok;
        btnInstall.Text = inst ? "CÀI LẠI / CẬP NHẬT" : "CÀI MOD";
        btnUninstall.Enabled = inst;
        btnInstall.Invalidate(); btnUninstall.Invalidate();
    }

    void Run(bool install)
    {
        string d = txtDir.Text.Trim();
        try {
            lblMsg.ForeColor = Theme.Green;
            lblMsg.Text = install ? Mod.Install(d) : Mod.Uninstall(d);
        } catch (UnauthorizedAccessException) {
            lblMsg.ForeColor = Theme.Red;
            lblMsg.Text = "Không đủ quyền ghi vào thư mục game. Hãy chạy bộ cài bằng quyền Administrator.";
        } catch (Exception ex) {
            lblMsg.ForeColor = Theme.Red;
            lblMsg.Text = "Lỗi: " + ex.Message;
        }
        Refresh2();
    }
}
