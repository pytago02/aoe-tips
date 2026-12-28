// Bộ cài AoE Tips Mod (WinForms, C# 5 — biên dịch bằng csc.exe có sẵn trong Windows).
// Các file của mod được nhúng làm resource: aoetips_mod.dll, aoe_tips*.txt (VN + EN). Tab TÙY CHỈNH/TÍNH NĂNG ở Settings.cs.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static class Program
{
    public static bool Restart;   // đổi ngôn ngữ giao diện: dựng lại cửa sổ
    public static bool Shot;      // đang chụp ảnh kiểm tra: KHÔNG lưu kích thước cửa sổ

    [STAThread]
    static void Main(string[] args)
    {
        WebView2Libs.Hook();   // thư viện WebView2 nhúng trong exe (dải quảng cáo)
        Prefs.Load();
        Theme.Init(null);
        // chế độ dòng lệnh (KHÔNG giao diện): --install <thư mục game> | --uninstall <thư mục game>
        // kết quả ghi vào %TEMP%\aoe_tips_setup.txt
        if (args.Length >= 2 && (args[0] == "--install" || args[0] == "--uninstall")) {
            string msg;
            try {
                string g = Mod.IsGameDir(args[1]) ? args[1] : Mod.Resolve(args[1]);
                if (g == null) throw new Exception(UI.S("KHÔNG phải thư mục game: ", "Not a game folder: ") + args[1]);
                msg = args[0] == "--install" ? Mod.Install(g) : Mod.Uninstall(g);
            } catch (Exception ex) { msg = UI.S("Lỗi: ", "Error: ") + ex.Message; Environment.ExitCode = 1; }
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "aoe_tips_setup.txt"), msg); } catch { }
            return;
        }
        if (args.Length >= 1 && args[0] == "--find") {   // dò thư mục game, kết quả vào %TEMP%\aoe_tips_setup.txt
            string r; try { r = args.Length >= 2 ? (Mod.Resolve(args[1]) ?? "(none)") : (Mod.FindGameDir() ?? "(none)"); } catch (Exception ex) { r = "error " + ex; }
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "aoe_tips_setup.txt"), r); } catch { }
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
        // --shot <file.png> [install|settings|features|stats[:y]|guide|end] [vi|en] [dark|light]: chụp giao diện ra ảnh để kiểm tra (KHÔNG cài gì)
        if (args.Length >= 2 && args[0] == "--shot") {
            if (args.Length >= 4) UI.En = args[3] == "en";
            if (args.Length >= 5) Theme.Init(args[4]);
            Program.Shot = true; Prefs.WinW = Prefs.WinH = 0; Prefs.WinMax = false;
            var f = new MainForm(null, false);
            string sz = Environment.GetEnvironmentVariable("AOETIPS_SHOT_SIZE");
            if (!string.IsNullOrEmpty(sz)) { var p2 = sz.Split('x'); f.Load += delegate { f.MinimumSize = Size.Empty; f.ClientSize = new Size(int.Parse(p2[0]), int.Parse(p2[1])); }; }
            string pg = args.Length >= 3 ? args[2] : "install";
            if (pg == "settings") f.ShowPageNo(1); else if (pg == "features") f.ShowPageNo(2); else if (pg.StartsWith("stats")) { f.ShowPageNo(3); if (pg.Length > 6) f.ScrollStats(int.Parse(pg.Substring(6))); }
            else if (pg == "guide" || pg == "end") f.ShowGuide(pg == "end");
            if (pg == "popup") {   // mở danh sách font rồi chụp màn hình thật
                f.ShowPageNo(1);
                f.Shown += delegate {
                    f.OpenFontList();
                    var t = new System.Windows.Forms.Timer { Interval = 700 };
                    t.Tick += delegate {
                        t.Stop();
                        var b = f.Bounds;
                        using (var bmp = new Bitmap(b.Width, b.Height)) {
                            using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(b.Location, Point.Empty, b.Size);
                            bmp.Save(args[1]);
                        }
                        f.Close();
                    };
                    t.Start();
                };
                Application.Run(f);
                return;
            }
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
            dir = f.ClosedDir; page = f.Page;
        } while (Restart);
    }
}

static class Mod
{
    public const string Version = "1.5.1";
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

    // 2 = bản AoE-HD của XArena (đúng bản mod hỗ trợ), 1 = thư mục game AoE khác, 0 = KHÔNG phải game
    static int Score(string d)
    {
        if (!IsGameDir(d)) return 0;
        try {
            if (File.Exists(Path.Combine(d, "EMPIRESX_HD.EXE")) || d.IndexOf("XArena", StringComparison.OrdinalIgnoreCase) >= 0) return 2;
        } catch { }
        return 1;
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr OpenProcess(int access, bool inherit, int pid);
    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern bool QueryFullProcessImageName(IntPtr h, int flags, System.Text.StringBuilder name, ref int size);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern bool CloseHandle(IntPtr h);

    // đường dẫn exe của tiến trình, chạy được cả khi game mở bằng quyền Administrator
    static string ProcessPath(int pid)
    {
        IntPtr h = OpenProcess(0x1000, false, pid);   // PROCESS_QUERY_LIMITED_INFORMATION
        if (h == IntPtr.Zero) return null;
        try {
            var sb = new System.Text.StringBuilder(1024); int n = sb.Capacity;
            return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : null;
        } finally { CloseHandle(h); }
    }

    static void AddReg(System.Collections.Generic.List<string> list, Microsoft.Win32.RegistryHive hive, string key, Action<Microsoft.Win32.RegistryKey> f)
    {
        foreach (var view in new[] { Microsoft.Win32.RegistryView.Registry32, Microsoft.Win32.RegistryView.Registry64 }) {
            try {
                using (var root = Microsoft.Win32.RegistryKey.OpenBaseKey(hive, view))
                using (var k = root.OpenSubKey(key)) if (k != null) f(k);
            } catch { }
        }
    }

    static System.Collections.Generic.List<string> Candidates()
    {
        var list = new System.Collections.Generic.List<string>();
        // 1. file cài nằm trong thư mục game (hoặc thư mục con của nó)
        string p = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        for (int i = 0; i < 3 && !string.IsNullOrEmpty(p); i++) { list.Add(p); p = Path.GetDirectoryName(p); }
        // 2. game đang chạy
        foreach (var pr in Process.GetProcesses()) {
            try {
                if (pr.ProcessName.ToUpperInvariant().StartsWith("EMPIRES")) {
                    string f = ProcessPath(pr.Id);
                    if (f != null) list.Add(Path.GetDirectoryName(f));
                }
            } catch { }
        }
        // 3. registry: thư mục cài của AoE, của XArena, danh sách tương thích của Windows
        foreach (var hive in new[] { Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryHive.CurrentUser }) {
            AddReg(list, hive, @"SOFTWARE\Microsoft\Games\Age of Empires\1.00", k => {
                foreach (var v in new[] { "InstallationDirectory", "EXE Path", "Path", "CDPath" }) {
                    var s = k.GetValue(v) as string; if (!string.IsNullOrEmpty(s)) list.Add(s.Trim().TrimEnd('\\'));
                }
            });
            AddReg(list, hive, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", k => {
                foreach (var n in k.GetSubKeyNames()) {
                    try {
                        using (var sk = k.OpenSubKey(n)) {
                            var name = sk.GetValue("DisplayName") as string;
                            if (name == null || name.IndexOf("XArena", StringComparison.OrdinalIgnoreCase) < 0) continue;
                            var loc = sk.GetValue("InstallLocation") as string;
                            if (string.IsNullOrEmpty(loc)) { var ic = sk.GetValue("DisplayIcon") as string; if (ic != null) loc = Path.GetDirectoryName(ic.Trim('"')); }
                            if (!string.IsNullOrEmpty(loc)) { list.Add(Path.Combine(loc, @"Game\AoE-HD")); list.Add(loc); }
                        }
                    } catch { }
                }
            });
            AddReg(list, hive, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers", k => {
                foreach (var n in k.GetValueNames())
                    if (Path.GetFileName(n).StartsWith("empires", StringComparison.OrdinalIgnoreCase)) list.Add(Path.GetDirectoryName(n));
            });
        }
        // 4. đường dẫn XArena thường gặp trên mọi ổ đĩa
        string[] subs = { @"Program Files\XArena\Game\AoE-HD", @"Program Files (x86)\XArena\Game\AoE-HD", @"XArena\Game\AoE-HD", @"Games\XArena\Game\AoE-HD", @"Game\XArena\Game\AoE-HD" };
        foreach (var drv in DriveInfo.GetDrives()) {
            try {
                if (drv.DriveType != DriveType.Fixed) continue;
                foreach (var s in subs) list.Add(Path.Combine(drv.RootDirectory.FullName, s));
            } catch { }
        }
        return list;
    }

    // chọn thư mục tốt nhất: ưu tiên bản AoE-HD của XArena, giữ thứ tự ưu tiên ở trên
    static string Best(System.Collections.Generic.IEnumerable<string> dirs)
    {
        string best = null; int bs = 0;
        foreach (var d in dirs) {
            int sc = Score(d);
            if (sc > bs) { best = Path.GetFullPath(d).TrimEnd('\\'); bs = sc; if (sc == 2) break; }
        }
        return best;
    }

    public static string FindGameDir()
    {
        try { return Best(Candidates()); } catch { return null; }
    }

    // người dùng chọn/dán nhầm (thư mục data, thư mục XArena, file EMPIRESX.EXE...): tìm thư mục game gần nhất
    public static string Resolve(string d)
    {
        try {
            if (string.IsNullOrWhiteSpace(d)) return null;
            d = d.Trim().Trim('"').TrimEnd('\\');
            if (d.Length == 2 && d[1] == ':') d += "\\";
            if (File.Exists(d)) d = Path.GetDirectoryName(d);
            if (!Directory.Exists(d)) return null;
            var list = new System.Collections.Generic.List<string>();
            string p = d;
            for (int i = 0; i < 3 && !string.IsNullOrEmpty(p); i++) { list.Add(p); p = Path.GetDirectoryName(p); }
            foreach (var sub in new[] { @"AoE-HD", @"Game\AoE-HD", @"XArena\Game\AoE-HD" }) list.Add(Path.Combine(d, sub));
            AddChildren(list, d, 3);
            return Best(list);
        } catch { return null; }
    }

    static void AddChildren(System.Collections.Generic.List<string> list, string d, int depth)
    {
        if (depth == 0 || list.Count > 400) return;
        string[] subs;
        try { subs = Directory.GetDirectories(d); } catch { return; }
        foreach (var s in subs) {
            string n = Path.GetFileName(s);
            if (n.StartsWith("$") || n.Equals("Windows", StringComparison.OrdinalIgnoreCase)) continue;
            list.Add(s);
        }
        foreach (var s in subs) {
            string n = Path.GetFileName(s);
            if (n.StartsWith("$") || n.Equals("Windows", StringComparison.OrdinalIgnoreCase) || n.Equals("data", StringComparison.OrdinalIgnoreCase)) continue;
            AddChildren(list, s, depth - 1);
        }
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
            throw new Exception(UI.S("KHÔNG thấy data\\dsound.dll trong thư mục game. Bản game này KHÔNG hợp với mod.",
                                     "data\\dsound.dll not found in the game folder. This game version does not fit the mod."));
        if (!File.Exists(orig)) File.Copy(target, orig);              // sao lưu bản gốc (chỉ lần đầu)
        if (File.Exists(cu)) { try { File.Delete(cu); } catch { } }
        if (File.Exists(target)) {
            // DLL đang được game nạp thì KHÔNG ghi đè được, nhưng đổi tên được
            if (File.Exists(cu)) cu = Path.Combine(data, "dsound_mod_cu" + DateTime.Now.Ticks + ".dll");
            File.Move(target, cu);
        }
        File.WriteAllBytes(target, Res("aoetips_mod.dll"));
        foreach (var name in Cfg.AllFiles()) {   // nội dung tips: 3 mức + đối thủ, tiếng Việt và tiếng Anh
            string tips = Path.Combine(game, name);
            if (File.Exists(tips)) File.Copy(tips, tips + ".bak", true);
            File.WriteAllBytes(tips, Res(name));
        }
        foreach (var name in Cfg.OldFiles) {     // file của 3 cấp độ cũ: đổi thành .bak, giữ lại phần bạn đã sửa
            string old = Path.Combine(game, name);
            try { if (File.Exists(old)) { File.Copy(old, old + ".bak", true); File.Delete(old); } } catch { }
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
        foreach (var n in Cfg.AllFiles().Concat(Cfg.OldFiles)) {
            try { File.Delete(Path.Combine(game, n)); File.Delete(Path.Combine(game, n + ".bak")); } catch { }
        }
        foreach (var n in new[] { "aoe_tips.ini", "aoe_tips.log" }) {
            try { File.Delete(Path.Combine(game, n)); } catch { }
        }
        return UI.S("Đã gỡ mod. Game đã trở về như trước khi cài.", "Mod removed. The game is back to how it was before.");
    }

    // hỏi GitHub bản phát hành mới nhất; trả về (tag, url) nếu mới hơn bản này, KHÔNG thì null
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
// Trang hướng dẫn tự vẽ trên một thẻ: tiêu đề mục, phím tắt dạng chip, thanh cuộn mảnh
class GuideView : FControl
{
    struct Item { public int Kind; public string Key, Text; }
    readonly System.Collections.Generic.List<Item> items = new System.Collections.Generic.List<Item>();
    int scroll, contentH, dragY = -1, dragStart;
    const int Pad = 24, KeyW = 124, Bar = 14;
    const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

    public GuideView() { SetStyle(ControlStyles.Selectable, true); }
    public void Add(int kind, string key, string text) { items.Add(new Item { Kind = kind, Key = key, Text = text }); Invalidate(); }

    int Indent(string t) { int n = 0; while (n < t.Length && t[n] == ' ') n++; return n; }

    // vẽ (g != null) hoặc chỉ đo; trả về chiều cao nội dung
    int DoLayout(Graphics g)
    {
        Font fH = Theme.F(12f, true), fT = Theme.F(10f), fK = Theme.F(9.5f, true);
        int w = Width - Pad * 2 - Bar, y = Pad - scroll;
        foreach (var it in items) {
            if (it.Kind == 3) { y += 14; continue; }
            if (it.Kind == 0) {
                if (g != null) TextRenderer.DrawText(g, it.Text, fH, new Point(Pad, y), Theme.Text, TextFormatFlags.NoPrefix);
                y += TextRenderer.MeasureText(it.Text, fH).Height + 8;
                continue;
            }
            int x = Pad, tw;
            if (it.Kind == 2) {
                if (g != null) {
                    var ks = TextRenderer.MeasureText(it.Key, fK);
                    var kr = new Rectangle(x, y - 2, ks.Width + 8, ks.Height + 4);
                    Theme.Box(g, kr, Theme.Ctrl, Theme.CtrlBorder, 4);
                    TextRenderer.DrawText(g, it.Key, fK, new Point(x + 4, y), Theme.Text, TextFormatFlags.NoPrefix);
                }
                x += KeyW;
            } else x += Indent(it.Text) * 5;
            string text = it.Kind == 2 ? it.Text : it.Text.TrimStart(' ');
            tw = w - (x - Pad);
            var sz = TextRenderer.MeasureText(text, fT, new Size(tw, 0), Wrap);
            if (g != null) TextRenderer.DrawText(g, text, fT, new Rectangle(x, y, tw, sz.Height), it.Kind == 2 ? Theme.Text : Theme.Text2, Wrap);
            y += sz.Height + (it.Kind == 2 ? 10 : 4);
        }
        return y + scroll + Pad;
    }

    int MaxScroll { get { return Math.Max(0, contentH - Height); } }
    public void End() { contentH = DoLayout(null); ScrollTo(MaxScroll); }
    void ScrollTo(int v) { scroll = Math.Max(0, Math.Min(MaxScroll, v)); Invalidate(); }
    Rectangle Thumb()
    {
        if (contentH <= Height) return Rectangle.Empty;
        int th = Math.Max(30, (Height - 16) * Height / contentH);
        return new Rectangle(Width - Bar / 2 - 3, 8 + (Height - 16 - th) * scroll / Math.Max(1, MaxScroll), 6, th);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        contentH = DoLayout(null);
        if (scroll > MaxScroll) scroll = MaxScroll;
        g.Clear(BackColor);
        Theme.Box(g, ClientRectangle, Theme.Card, Theme.CardBorder, 8);
        using (var p = Theme.Round(new RectangleF(1, 1, Width - 2, Height - 2), 8)) {
            g.SetClip(p);
            DoLayout(g);
            g.ResetClip();
        }
        var th = Thumb();
        if (!th.IsEmpty) {
            float w = hover || dragY >= 0 ? 6 : 3;
            Theme.Pill(g, new RectangleF(Width - Bar / 2f - w / 2, th.Y, w, th.Height), Theme.Text3);
        }
    }
    protected override void OnMouseEnter(EventArgs e) { Focus(); base.OnMouseEnter(e); }
    protected override void OnMouseWheel(MouseEventArgs e) { ScrollTo(scroll - e.Delta / 2); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e); Focus();
        var th = Thumb();
        if (th.IsEmpty || e.X < Width - Bar - 6) return;
        if (!th.Contains(e.Location)) ScrollTo(MaxScroll * e.Y / Math.Max(1, Height));
        dragY = e.Y; dragStart = scroll;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (dragY < 0) return;
        int range = Height - 16 - Thumb().Height;
        if (range > 0) ScrollTo(dragStart + (e.Y - dragY) * MaxScroll / range);
    }
    protected override void OnMouseUp(MouseEventArgs e) { dragY = -1; base.OnMouseUp(e); }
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

// cột điều hướng: logo, các trang, ngôn ngữ
class NavPane : Panel
{
    public NavPane() { DoubleBuffered = true; ResizeRedraw = true; BackColor = Theme.Bg; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var logo = new Rectangle(20, 22, 36, 36);
        using (var p = Theme.Round(new RectangleF(logo.X, logo.Y, logo.Width, logo.Height), 8))
        using (var b = new LinearGradientBrush(logo, Theme.Accent, Theme.Mix(Theme.Accent, Color.Black, 0.6f), 90f)) {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.FillPath(b, p);
        }
        TextRenderer.DrawText(g, "AoE", Theme.F(9f, true), logo, Theme.OnAccent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g, "AoE Tips Mod", Theme.F(11f, true), new Point(66, 20), Theme.Text);
        TextRenderer.DrawText(g, "v" + Mod.Version + " · Rise of Rome HD", Theme.F(8.5f), new Point(67, 41), Theme.Text2);
        TextRenderer.DrawText(g, UI.S("Ngôn ngữ giao diện", "Interface language"), Theme.F(9f), new Point(16, Height - 78), Theme.Text2);
    }
}

class MainForm : Form
{
    TextField txtDir;
    Row rowStatus, rowEdit, rowLog, rowOpen;
    Btn btnInstall, btnUninstall, btnUpdate, btnPlay;
    InfoBar lblMsg;
    NavItem[] nav = new NavItem[5];
    Panel pageInstall, pageGuide;
    SettingsPage pageSettings;
    StatsPage pageStats;
    Switch tUpdate;
    SponsorCard sponsor;
    AdBar adBar;
    NavPane navPane;
    string updateUrl;
    const int FW = 1100, FH = 660, NW = 220, P = 24;

    public string GameDir { get { return txtDir.Box.Text.Trim(); } }
    public string ClosedDir { get; private set; }   // thư mục game lúc đóng cửa sổ (đọc sau khi cửa sổ đã huỷ)
    public int Page { get; private set; }

    public MainForm(string dir, bool checkUpdate)
    {
        Text = UI.S("AoE Tips Mod - Cài đặt", "AoE Tips Mod - Setup");
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(FW, FH);
        FormBorderStyle = FormBorderStyle.Sizable; MaximizeBox = true;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg; ForeColor = Theme.Text; Font = Theme.F(10f);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        // thanh điều hướng
        var np = navPane = new NavPane { Bounds = new Rectangle(0, 0, NW, FH), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left };
        string[] names = UI.En ? new[] { "Install", "Appearance", "Features", "Statistics", "Guide" } : new[] { "Cài mod", "Tùy chỉnh", "Tính năng", "Thống kê", "Hướng dẫn" };
        string[] glyphs = { "\uE896", "\uE790", "\uE713", "\uE9D2", "\uE897" };
        for (int i = 0; i < 5; i++) {
            int k = i;
            nav[i] = new NavItem(glyphs[i], names[i]) { Bounds = new Rectangle(8, 84 + i * 44, NW - 16, 40) };
            nav[i].Click += delegate { ShowPageNo(k); };
            np.Controls.Add(nav[i]);
        }
        // nút mở game ngay dưới các mục menu
        btnPlay = new Btn(UI.S("Mở game", "Start the game"), true) { Bounds = new Rectangle(12, 84 + 5 * 44 + 14, NW - 24, 38), Glyph = "\uE768" };
        btnPlay.Click += delegate { StartGame(); };
        np.Controls.Add(btnPlay);
        btnUpdate = new Btn("", true) { Bounds = new Rectangle(12, FH - 128, NW - 24, 34), Glyph = "\uE896", Visible = false };
        btnUpdate.Click += delegate { if (updateUrl != null) try { Process.Start(updateUrl); } catch { } };
        np.Controls.Add(btnUpdate);
        // ô tài trợ: hiện bản đệm ngay, tải bản mới từ GitHub sau khi cửa sổ mở
        sponsor = new SponsorCard(NW - 24) { Left = 12, BackColor = Theme.Bg };
        sponsor.VisibleChanged += delegate { LayoutNavBottom(); };
        np.Controls.Add(sponsor);
        np.Resize += delegate { LayoutNavBottom(); };
        btnUpdate.VisibleChanged += delegate { LayoutNavBottom(); };
        var cached = Sponsor.LoadCached();
        sponsor.Ad = cached.Card;
        var seg = new Segmented(new[] { "Tiếng Việt", "English" }, UI.En ? 1 : 0, NW - 24) { Location = new Point(12, FH - 54), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
        seg.Picked += i => { UI.En = i == 1; Prefs.Save(); Program.Restart = true; Close(); };
        np.Controls.Add(seg);
        Controls.Add(np);

        var page = new Rectangle(NW, 0, FW - NW, FH);
        var all4 = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        pageInstall = new Panel { Bounds = page, BackColor = Theme.Bg, Anchor = all4 };
        pageSettings = new SettingsPage(() => GameDir, TipsText, page.Size) { Location = page.Location, Visible = false, Anchor = all4 };
        pageGuide = new Panel { Bounds = page, BackColor = Theme.Bg, Visible = false, Anchor = all4 };
        pageStats = new StatsPage(() => GameDir, page.Size, P) { Location = page.Location, Visible = false, Anchor = all4 };
        Controls.Add(pageInstall); Controls.Add(pageSettings); Controls.Add(pageStats); Controls.Add(pageGuide);
        // dải quảng cáo ở cạnh dưới vùng nội dung (ẩn khi chưa có mã AdsJumbo)
        adBar = new AdBar { Bounds = new Rectangle(NW, FH - AdBar.H, FW - NW, AdBar.H), Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        adBar.VisibleChanged += delegate { LayoutAdBar(); };
        Controls.Add(adBar);
        // đã biết có quảng cáo từ lần trước: cửa sổ cao thêm một dải để nội dung KHÔNG bị chật
        if (cached.AdApp.Length > 0) ClientSize = new Size(FW, FH + AdBar.H);
        BuildInstallPage();
        BuildGuidePage();
        ShowPageNo(0);

        // thư mục game: giữ khi đổi ngôn ngữ → thư mục đã chọn lần trước → tự dò
        if (string.IsNullOrEmpty(dir) && Mod.IsGameDir(Prefs.GameDir)) dir = Prefs.GameDir;
        txtDir.Box.Text = string.IsNullOrEmpty(dir) ? (Mod.FindGameDir() ?? "") : dir;
        Refresh2();
        pageSettings.Reload(true);
        HandleCreated += delegate { Theme.Window(Handle); };
        // cửa sổ kéo giãn được: KHÔNG nhỏ hơn kích thước gốc, nhớ kích thước lần trước
        Load += delegate {
            MinimumSize = Size;
            if (Prefs.WinW > 0 && Prefs.WinH > 0) {
                var wa = Screen.FromControl(this).WorkingArea;
                Size = new Size(Math.Min(Math.Max(Prefs.WinW, MinimumSize.Width), wa.Width), Math.Min(Math.Max(Prefs.WinH, MinimumSize.Height), wa.Height));
                CenterToScreen();
            }
            if (Prefs.WinMax) WindowState = FormWindowState.Maximized;
        };
        FormClosing += delegate {
            ClosedDir = GameDir;
            if (Program.Shot) return;
            if (Mod.IsGameDir(GameDir)) Prefs.GameDir = GameDir;
            Prefs.WinMax = WindowState == FormWindowState.Maximized;
            var b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            Prefs.WinW = b.Width; Prefs.WinH = b.Height;
            Prefs.Save();
        };
        Shown += delegate {
            ActiveControl = nav[Page]; txtDir.Box.SelectionLength = 0;
            if (checkUpdate && Prefs.CheckUpdate) StartUpdateCheck(false);
            if (Program.Shot) { if (cached.AdApp.Length > 0) adBar.Placeholder(); }
            else { adBar.Start(cached.AdApp, cached.AdSize); StartSponsorFetch(); }
        };
        LayoutNavBottom();
    }

    GuideView guide;
    public void OpenFontList() { pageSettings.OpenFontList(); }
    public void ShowGuide(bool end) { ShowPageNo(4); if (end) guide.End(); }
    public void ScrollStats(int y) { pageStats.ScrollTo(y); }

    public void ShowPageNo(int i)
    {
        Page = i;
        for (int k = 0; k < 5; k++) { nav[k].Selected = k == i; nav[k].Invalidate(); }
        pageInstall.Visible = i == 0; pageSettings.Visible = i == 1 || i == 2; pageStats.Visible = i == 3; pageGuide.Visible = i == 4;
        if (i == 3) pageStats.Reload();
        if (i == 1 || i == 2) { pageSettings.SetMode(i - 1); pageSettings.Reload(false); }
    }

    // xếp phần đáy cột trái từ dưới lên: nút ngôn ngữ (cố định) → ô tài trợ → nút tải bản mới
    void LayoutNavBottom()
    {
        if (navPane == null || sponsor == null) return;
        int y = navPane.Height - 86;
        if (sponsor.Visible) { sponsor.Top = y - sponsor.Height; y = sponsor.Top - 8; }
        btnUpdate.Top = y - btnUpdate.Height;
    }

    // có dải quảng cáo thì các trang ngắn lại đúng bằng chiều cao dải
    void LayoutAdBar()
    {
        if (adBar == null) return;
        int h = adBar.Visible ? AdBar.H : 0, ch = ClientSize.Height;
        adBar.Bounds = new Rectangle(NW, ch - AdBar.H, ClientSize.Width - NW, AdBar.H);
        foreach (Control c in new Control[] { pageInstall, pageSettings, pageStats, pageGuide }) c.Height = ch - h;
        if (adBar.Visible) adBar.BringToFront();
    }

    // tải nội dung ô tài trợ (chạy nền; lỗi mạng thì giữ bản đệm)
    void StartSponsorFetch()
    {
        ThreadPool.QueueUserWorkItem(delegate {
            bool ok; SponsorInfo info = null;
            try { info = Sponsor.Fetch(out ok); } catch { ok = false; }
            if (!ok) return;
            try { BeginInvoke((Action)delegate { sponsor.Ad = info.Card; LayoutNavBottom(); adBar.Start(info.AdApp, info.AdSize); }); } catch { }
        });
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
                        btnUpdate.Text = UI.S("Tải bản mới v", "Get version v") + r[0];
                        btnUpdate.Visible = true;
                    }
                    if (manual) {
                        lblMsg.Show(fail ? 3 : r != null ? 2 : 1,
                            fail ? UI.S("KHÔNG kiểm tra được bản mới (KHÔNG mạng?).", "Could not check for updates (offline?).")
                            : r != null ? UI.S("Có bản mới v" + r[0] + ". Bấm nút \"Tải bản mới\" ở cột bên trái.", "Version v" + r[0] + " is available. Click \"Get version\" on the left.")
                            : UI.S("Bạn đang dùng bản mới nhất (v" + Mod.Version + ").", "You have the latest version (v" + Mod.Version + ")."));
                        Reflow();
                    }
                });
            } catch { }
        });
    }

    // nội dung tips cho khung xem trước: ưu tiên file trong thư mục game (có thể đã được sửa)
    string TipsText(string name)
    {
        try {
            string p = Path.Combine(GameDir, name);
            if (Mod.IsGameDir(GameDir) && File.Exists(p)) return File.ReadAllText(p, System.Text.Encoding.UTF8);
        } catch { }
        return System.Text.Encoding.UTF8.GetString(Mod.Res(name));
    }

    ScrollHost installHost;
    void Reflow() { installHost.Reflow(); }

    static Label PageTitle(string t)
    {
        return new Label { Text = t, Location = new Point(P, 16), AutoSize = true, Font = Theme.Display(20f), ForeColor = Theme.Text, BackColor = Theme.Bg };
    }

    void BuildInstallPage()
    {
        var p = pageInstall;
        p.Controls.Add(PageTitle(UI.S("Cài mod", "Install")));
        var host = installHost = new ScrollHost { Bounds = new Rectangle(P, 72, p.Width - P - 10, FH - 72), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        p.Controls.Add(host);
        int W = host.Inner;

        // trạng thái + nút cài/gỡ
        var acts = new Panel { Size = new Size(316, 34) };
        btnInstall = new Btn("", true) { Bounds = new Rectangle(0, 0, 196, 34), BackColor = Theme.Card };
        btnInstall.Click += delegate { Run(true); };
        btnUninstall = new Btn(UI.S("Gỡ mod", "Uninstall"), false) { Bounds = new Rectangle(206, 0, 110, 34), BackColor = Theme.Card };
        btnUninstall.Click += delegate { Run(false); };
        acts.Controls.Add(btnInstall); acts.Controls.Add(btnUninstall);
        rowStatus = host.Add(new Row(W, "\uE930", "", "", acts, null, true), 0);

        lblMsg = host.Add(new InfoBar(W), 8);

        // thư mục game
        var dirp = new Panel { Size = new Size(W - 56 - 18, 34) };
        txtDir = new TextField { Bounds = new Rectangle(0, 0, dirp.Width - 120, 34), BackColor = Theme.Card, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        txtDir.Box.TextChanged += delegate { Refresh2(); };
        txtDir.Box.Leave += delegate { FixDir(); };
        txtDir.Box.KeyDown += (o, e) => { if (e.KeyCode == Keys.Enter) { FixDir(); e.SuppressKeyPress = true; } };
        var browse = new Btn(UI.S("Chọn...", "Browse..."), false) { Bounds = new Rectangle(dirp.Width - 110, 0, 110, 34), BackColor = Theme.Card, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        browse.Click += delegate { Browse(); };
        dirp.Controls.Add(txtDir); dirp.Controls.Add(browse);
        host.Add(new Row(W, "\uE8B7", UI.S("Thư mục game", "Game folder"),
            UI.S("Thư mục AoE-HD, nơi có file EMPIRESX.EXE. Bộ cài đã tự tìm; nếu sai, bấm Chọn.",
                 "The AoE-HD folder that contains EMPIRESX.EXE. The installer found it; if it is wrong, click Browse."), null, dirp, false), 8);

        host.Add(new Section(UI.S("Tiện ích", "Tools"), W), 20);
        rowOpen = host.Add(Row.Link(W, "\uE838", UI.S("Mở thư mục game", "Open game folder"), null,
            delegate { try { Process.Start("explorer.exe", "\"" + GameDir + "\""); } catch { } }), 6);
        rowOpen.ActionGlyph = "\uE8A7";
        rowEdit = host.Add(Row.Link(W, "\uE70F", UI.S("Sửa nội dung tips", "Edit tips text"),
            UI.S("Mở file tips của mức, luật và ngôn ngữ đang chọn bằng Notepad. Lưu file là mod tự cập nhật, kể cả khi game đang mở.",
                 "Opens the tips file of the chosen level, rules and language in Notepad. Saving updates the mod, even while the game runs."),
            delegate {
                var c = Cfg.Load(GameDir);
                string f = Path.Combine(GameDir, Cfg.LevelFile(c.Lang, c.D3kt, c.Level));
                if (File.Exists(f)) try { Process.Start("notepad.exe", "\"" + f + "\""); } catch { }
            }), 4);
        rowEdit.ActionGlyph = "\uE8A7";
        rowLog = host.Add(Row.Link(W, "\uE9F9", UI.S("Xem log của mod", "View mod log"),
            UI.S("Gửi file này nếu tips KHÔNG hiện hoặc bị lỗi", "Send this file if the tips do not show or look wrong"),
            delegate {
                string f = Path.Combine(GameDir, "aoe_tips.log");
                if (File.Exists(f)) try { Process.Start("notepad.exe", "\"" + f + "\""); } catch { }
                else { lblMsg.Show(0, UI.S("Chưa có file log. Mod tạo log sau khi bạn mở game lần đầu.", "No log yet. The mod writes it after the game starts once.")); Reflow(); }
            }), 4);
        rowLog.ActionGlyph = "\uE8A7";
        host.Add(Row.Link(W, "\uE895", UI.S("Kiểm tra bản mới", "Check for updates"), UI.S("Bản đang dùng: v", "Current version: v") + Mod.Version,
            delegate { lblMsg.Show(0, UI.S("Đang kiểm tra...", "Checking...")); Reflow(); StartUpdateCheck(true); }), 4);
        tUpdate = new Switch { On = Prefs.CheckUpdate };
        tUpdate.Changed += delegate { Prefs.CheckUpdate = tUpdate.On; Prefs.Save(); };
        host.Add(new Row(W, "\uE81C", UI.S("Tự kiểm tra bản mới khi mở bộ cài", "Check for updates when the installer opens"),
            UI.S("Chỉ hỏi GitHub số phiên bản mới nhất, KHÔNG gửi thông tin gì của bạn", "Only asks GitHub for the latest version number; sends nothing about you"), tUpdate), 4);
    }

    void BuildGuidePage()
    {
        pageGuide.Controls.Add(PageTitle(UI.S("Hướng dẫn", "Guide")));
        var rt = guide = new GuideView { Bounds = new Rectangle(P, 72, FW - NW - 2 * P, FH - 72 - P), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        Action<string, string> H = (v, e) => rt.Add(0, null, UI.S(v, e));
        Action<string, string> T = (v, e) => rt.Add(1, null, UI.S(v, e));
        Action<string, string, string> K = (k, v, e) => rt.Add(2, k, UI.S(v, e));
        Action<string, string, string, string> K2 = (kv, ke, v, e) => rt.Add(2, UI.S(kv, ke), UI.S(v, e));
        Action Gap = () => rt.Add(3, null, "");
        H("Mod làm gì?", "What does the mod do?");
        T("Khi vào trận, góc màn hình hiện:", "In a match, a corner of the screen shows:");
        T("   • Dân tộc bạn đang chơi (mod tự nhận ra), điểm mạnh và điểm yếu của dân đó", "   • The civilization you play (detected automatically), its strengths and weaknesses");
        T("   • Đời 3, Đời 4 nên đánh quân gì, nâng cấp gì; nâng cấp đã làm tự biến mất", "   • Which units to build and upgrades to research in Age 3 and Age 4; finished upgrades disappear");
        T("   • Đối thủ là dân gì và cách đánh với họ; mẹo riêng cho bản đồ nước", "   • Which civs your enemies play and how to beat them; extra tips on water maps");
        T("Có 3 mức hướng dẫn (Chi tiết, Trung bình, Tóm tắt), bằng tiếng Việt hoặc tiếng Anh.", "There are 3 guide levels (Detailed, Standard, Brief), in Vietnamese or English.");
        T("Mỗi mức có 2 bộ: theo luật D3KT (mặc định) hoặc luật tự do, bật/tắt ở trang Tính năng.", "Each level comes in 2 sets: D3KT rules (default) or open rules, switched on the Features page.");
        T("Mod cũng tự bật F4 và F11 của game khi vào trận. Tips chỉ hiện trong trận, KHÔNG hiện ở menu.", "The mod also turns on the game's F4 and F11 panels in a match. Tips only show in matches, not in menus.");
        Gap();
        H("Cách cài", "How to install");
        T("   1. Ở trang Cài mod, kiểm tra ô Thư mục game. Bộ cài đã tự tìm thư mục game.", "   1. On the Install page, check the Game folder box. The installer looks for it by itself.");
        T("       Nếu ô trống hoặc sai, bấm \"Chọn...\" và chọn thư mục AoE-HD (có file EMPIRESX.EXE).", "       If it is empty or wrong, click \"Browse...\" and pick the AoE-HD folder (with EMPIRESX.EXE).");
        T("       Mặc định thường là C:\\Program Files\\XArena\\Game\\AoE-HD", "       It is usually C:\\Program Files\\XArena\\Game\\AoE-HD");
        T("   2. Bấm Cài mod. Khi thẻ trạng thái báo \"Mod đã được cài\" là xong.", "   2. Click Install mod. When the status card says \"The mod is installed\", you are done.");
        T("   3. Nếu game đang mở, hãy thoát rồi mở lại game.", "   3. If the game is running, close it and start it again.");
        T("   4. (Tuỳ chọn) Chỉnh ở trang Tùy chỉnh và Tính năng rồi bấm Lưu cài đặt.", "   4. (Optional) Adjust the Appearance and Features pages, then click Save settings.");
        T("Mẹo: chép file cài này vào thư mục game rồi chạy, bộ cài sẽ nhận đúng thư mục ngay.", "Tip: copy this installer into the game folder and run it there; it picks the right folder at once.");
        T("Có bản mod mới thì chỉ cần chạy bản mới và bấm Cài mod, KHÔNG cần gỡ bản cũ. Cài đặt của bạn được giữ lại.", "For a new version, just run it and click Install mod; no need to uninstall first. Your settings are kept.");
        Gap();
        H("Phím tắt trong trận (mặc định, đổi được ở trang Tính năng)", "In-match hotkeys (defaults, change them on the Features page)");
        K("F7", "Ẩn / hiện tips", "Show / hide the tips");
        K("F9", "Đổi góc hiển thị (4 góc màn hình)", "Move to another screen corner");
        K("Shift+F9", "Đổi mức hướng dẫn: Chi tiết → Trung bình → Tóm tắt", "Change guide level: Detailed → Standard → Brief");
        K("F8", "Xem tips của dân tộc khác (Shift+F8 để lùi lại)", "Browse other civilizations (Shift+F8 to go back)");
        K("F6", "Quay về tips dân tộc của bạn", "Back to your own civilization");
        T("Các phím này KHÔNG trùng với phím chức năng của game.", "These keys do not clash with the game's own keys.");
        Gap();
        H("Trang Tùy chỉnh", "Appearance page");
        K2("Mức", "Level", "Chi tiết · Trung bình · Tóm tắt", "Detailed · Standard · Brief");
        K2("Chữ", "Text", "Font, cỡ chữ (tự động hoặc 9–24 px), độ rộng khung, chữ đậm, viền đen", "Font, size (auto or 9–24 px), box width, bold, black outline");
        K2("Màu", "Colors", "Chọn bảng màu dựng sẵn, hoặc bấm vào từng ô màu để tự chọn", "Pick a preset palette, or click each swatch to choose your own");
        K2("Hiển thị", "Display", "Góc màn hình; tự ẩn sau N phút; ẩn/hiện dòng mạnh/yếu, nâng cấp; tự bật F4/F11", "Screen corner; auto-hide after N minutes; strengths/weaknesses and upgrade lines; auto F4/F11");
        Gap();
        H("Trang Tính năng (mỗi tính năng đều bật/tắt được)", "Features page (each one can be turned on or off)");
        K2("Luật D3KT", "D3KT rules", "Bật: hướng dẫn theo luật Đời 3 KHÔNG Thành. Tắt: luật tự do (có thành, chòi)", "On: guide for D3KT rules. Off: open rules (walls, towers allowed)");
        K2("Theo đời", "By age", "Chỉ hiện mục của đời bạn đang ở", "Show only the section for the age you are in");
        K2("Nâng cấp", "Upgrades", "Nâng cấp đã nghiên cứu tự biến mất khỏi danh sách", "Researched upgrades drop off the list");
        K2("Đối thủ", "Enemies", "Dân tộc của đối thủ và cách đánh với họ", "Enemy civilizations and how to beat them");
        K2("Bản đồ nước", "Water map", "Mẹo đánh thuyền khi chơi bản đồ đảo, ven biển, Địa Trung Hải...", "Naval tips on island, coastal, Mediterranean... maps");
        K2("Thống kê", "Statistics", "Ghi số liệu mỗi trận; trong trận hiện mốc lên đời của bạn và bảng tổng kết khi hết trận", "Records every match; in the match shows your age-up times and a summary at the end");
        K2("Click phải", "Right-click", "Sửa lỗi click phải (đi quân, cắm cờ) bị mất lệnh khi click nhanh hoặc vừa rê chuột vừa click", "Fixes right-clicks (move, rally point) being dropped when clicking fast or while moving the mouse");
        K2("Ngôn ngữ", "Language", "Nội dung tips bằng tiếng Việt hoặc tiếng Anh", "Tips text in Vietnamese or English");
        K2("Phím tắt", "Hotkeys", "Chọn phím riêng cho từng việc (F1, F2, F6–F9, F12)", "Choose your own key for each action (F1, F2, F6–F9, F12)");
        T("Khung Xem trước cho thấy ngay tips sẽ trông thế nào. Bấm Lưu cài đặt để áp dụng; nếu game đang mở, mod tự áp dụng trong khoảng 1 giây.",
          "The Preview shows how the tips will look. Click Save settings to apply; if the game is running, the mod picks it up within about 1 second.");
        T("Muốn tự viết tips: ở trang Cài mod bấm \"Sửa nội dung tips\". Lưu file là mod tự cập nhật.", "To write your own tips: on the Install page click \"Edit tips text\". Saving the file updates the mod.");
        Gap();
        H("Trang Thống kê", "Statistics page");
        T("Mod tự ghi số liệu của mỗi trận dài hơn 1 phút vào thư mục stats trong thư mục game (chỉ trên máy bạn, KHÔNG gửi đi đâu).",
          "The mod records every match longer than 1 minute into the stats folder inside the game folder (only on your PC, nothing is sent anywhere).");
        T("   • Mốc lên Đời 2, 3, 4 so với mục tiêu của luật và trung bình 10 trận trước của bạn", "   • Age 2, 3, 4 times against the rules' target and your average over the last 10 matches");
        T("   • Dân số theo thời gian, lúc bị chặn nhà, tài nguyên tồn trong kho, nâng cấp Bánh xe", "   • Population over time, when you were housed, floating resources, the Wheel upgrade");
        T("   • Danh sách \"Cần cải thiện\" và \"Làm tốt\" cho từng trận", "   • A \"To improve\" and \"Done well\" list for each match");
        T("Lọc theo dân tộc, luật và số trận; bấm một trận trong bảng để xem chi tiết.", "Filter by civilization, rules and number of matches; click a match in the table for details.");
        Gap();
        H("Bản mới", "Updates");
        T("Bộ cài tự hỏi GitHub xem có bản mới KHÔNG (tắt được ở trang Cài mod). Có bản mới thì nút \"Tải bản mới\" hiện ở cột bên trái.",
          "The installer asks GitHub whether a new version exists (you can turn this off on the Install page). If there is one, a \"Get version\" button appears on the left.");
        Gap();
        H("Gỡ mod", "Uninstall");
        T("Thoát game, mở bộ cài này và bấm \"Gỡ mod\". Game sẽ trở về như trước khi cài mod.", "Close the game, open this installer and click \"Uninstall\". The game goes back to how it was.");
        Gap();
        H("Lưu ý", "Notes");
        T("   • Mod chỉ dùng cho bản AoE-HD của XArena. Với bản game khác, tips có thể KHÔNG hiện.", "   • The mod is made for the XArena AoE-HD build. With other versions the tips may not show.");
        T("   • Mod chỉ hiển thị thông tin, KHÔNG can thiệp vào lối chơi (riêng bản sửa lỗi click phải chỉ giúp game nhận đủ cú click, tắt được ở trang Tính năng).", "   • The mod only displays information; it does not change gameplay (the right-click fix only makes the game receive every click, and can be turned off on the Features page).");
        T("   • Một số phần mềm diệt virus có thể cảnh báo vì mod thay file data\\dsound.dll của game. Nếu bị chặn, hãy cho phép file này.",
          "   • Some antivirus programs may warn because the mod replaces the game's data\\dsound.dll. If it is blocked, allow this file.");
        T("   • Nếu tips KHÔNG hiện hoặc bị lỗi, gửi file aoe_tips.log (trong thư mục game) cho người đã đưa mod cho bạn.",
          "   • If the tips do not show or look wrong, send aoe_tips.log (in the game folder) to whoever gave you the mod.");
        T("   • Ô \"Tài trợ\" ở cột trái là quảng cáo giúp duy trì mod. Nội dung tải từ GitHub, KHÔNG gửi thông tin gì của bạn, và KHÔNG bao giờ hiện trong game.",
          "   • The \"Sponsored\" box on the left is an ad that helps keep the mod going. It is downloaded from GitHub, sends nothing about you, and never shows in the game.");
        T("   • Bộ cài có quảng cáo: dải nhỏ ở cạnh dưới cửa sổ do mạng quảng cáo AdsJumbo cung cấp (adsjumbo.com, xem chính sách quyền riêng tư của họ). Như mọi trang web, AdsJumbo nhận địa chỉ IP và thông tin trình duyệt để hiện quảng cáo. Quảng cáo chỉ có trong bộ cài, KHÔNG bao giờ hiện trong game.",
          "   • The installer is ad-supported: the small strip at the bottom of the window comes from the AdsJumbo ad network (adsjumbo.com, see their privacy policy). Like any website, AdsJumbo receives your IP address and browser details to show ads. Ads appear only in the installer, never in the game.");
        pageGuide.Controls.Add(rt);
    }

    void Browse()
    {
        using (var dlg = new FolderBrowserDialog()) {
            dlg.Description = UI.S("Chọn thư mục game AoE-HD (thư mục có file EMPIRESX.EXE)", "Pick the AoE-HD game folder (the one with EMPIRESX.EXE)");
            dlg.ShowNewFolderButton = false;
            if (Directory.Exists(GameDir)) dlg.SelectedPath = GameDir;
            while (dlg.ShowDialog(this) == DialogResult.OK) {
                string r = Mod.Resolve(dlg.SelectedPath);
                if (r != null) { txtDir.Box.Text = r; return; }
                MessageBox.Show(this, UI.S("Thư mục này KHÔNG EMPIRESX.EXE:\n", "This folder has no EMPIRESX.EXE:\n") + dlg.SelectedPath
                    + UI.S("\n\nHãy chọn lại thư mục game AoE-HD.", "\n\nPlease pick the AoE-HD game folder."),
                    "AoE Tips Mod", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    // ô thư mục: nếu gõ/dán nhầm cấp thư mục thì tự chuyển về thư mục game gần nhất
    void FixDir()
    {
        string d = GameDir;
        if (d.Length == 0 || Mod.IsGameDir(d)) return;
        string r = Mod.Resolve(d);
        if (r != null) txtDir.Box.Text = r;
    }

    void Refresh2()
    {
        string d = GameDir;
        bool ok = Mod.IsGameDir(d);
        bool inst = ok && Mod.IsInstalled(d);
        if (!ok) {
            rowStatus.Glyph = "\uEB90"; rowStatus.GlyphColor = Theme.Error;
            rowStatus.SetText(d.Length == 0 ? UI.S("Chưa chọn thư mục game", "No game folder chosen") : UI.S("KHÔNG phải thư mục game", "This is not the game folder"),
                UI.S("Chọn thư mục AoE-HD ở bên dưới.", "Pick the AoE-HD folder below."));
        } else if (inst) {
            rowStatus.Glyph = "\uEC61"; rowStatus.GlyphColor = Theme.Success;
            rowStatus.SetText(UI.S("Mod đã được cài", "The mod is installed"),
                UI.S("Cài lại để cập nhật lên v", "Reinstall to update to v") + Mod.Version + UI.S(". Cài đặt của bạn được giữ lại.", ". Your settings are kept."));
        } else {
            rowStatus.Glyph = "\uE896"; rowStatus.GlyphColor = Theme.Accent;
            rowStatus.SetText(UI.S("Đã tìm thấy game, chưa cài mod", "Game found, mod not installed"),
                UI.S("Có thể cài khi game đang mở; mod chạy từ lần mở game tiếp theo.", "You can install while the game runs; the mod starts the next time the game opens."));
        }
        btnInstall.Enabled = ok;
        btnInstall.Text = inst ? UI.S("Cài lại / cập nhật", "Reinstall / update") : UI.S("Cài mod", "Install mod");
        btnUninstall.Enabled = inst;
        rowOpen.Enabled = ok; rowEdit.Enabled = inst; rowLog.Enabled = ok; btnPlay.Enabled = ok;
        if (installHost != null) Reflow();
    }

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);

    // mở game; game đang mở thì đưa cửa sổ game lên trước
    void StartGame()
    {
        string d = GameDir;
        if (!Mod.IsGameDir(d)) return;
        foreach (var pr in Process.GetProcesses()) {
            string n = pr.ProcessName.ToUpperInvariant();
            if (!n.StartsWith("EMPIRESX") && n != "EMPIRES") continue;
            IntPtr h = IntPtr.Zero; try { h = pr.MainWindowHandle; } catch { }
            if (h != IntPtr.Zero) { if (IsIconic(h)) ShowWindow(h, 9); SetForegroundWindow(h); }
            return;   // đã đưa cửa sổ game lên trước
        }
        try {
            // UseShellExecute: Windows áp dụng chế độ tương thích (Run as admin...) đã đặt cho EMPIRESX.EXE
            Process.Start(new ProcessStartInfo(Path.Combine(d, "EMPIRESX.EXE")) { WorkingDirectory = d, UseShellExecute = true });
            if (!Mod.IsInstalled(d)) {
                ShowPageNo(0);
                lblMsg.Show(2, UI.S("Đang mở game. Mod chưa được cài nên KHÔNG có tips: bấm Cài mod trước.", "Starting the game. The mod is not installed, so there are no tips: click Install mod first."));
                Reflow();
            }
        } catch (Exception ex) {
            ShowPageNo(0);
            lblMsg.Show(3, UI.S("KHÔNG mở được game: ", "Could not start the game: ") + ex.Message);
            Reflow();
        }
    }

    void Run(bool install)
    {
        string d = GameDir;
        try {
            lblMsg.Show(1, install ? Mod.Install(d) : Mod.Uninstall(d));
        } catch (UnauthorizedAccessException) {
            lblMsg.Show(3, UI.S("KHÔNG đủ quyền ghi vào thư mục game. Hãy chạy bộ cài bằng quyền Administrator.", "No permission to write to the game folder. Run the installer as Administrator."));
        } catch (Exception ex) {
            lblMsg.Show(3, ex.Message);
        }
        Refresh2();
        pageSettings.Reload(true);
    }
}
