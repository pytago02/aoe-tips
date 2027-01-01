// Tab TÙY CHỈNH + TÍNH NĂNG của bộ cài: đọc/ghi aoe_tips.ini, xem trước tips (giả lập trong trận).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

// ---------------------------------------------------------------- ngôn ngữ giao diện + tuỳ chọn của bộ cài
static class UI
{
    public static bool En;
    public static string S(string vi, string en) { return En ? en : vi; }
}

static class Prefs
{
    public static bool CheckUpdate = true;
    public static int WinW, WinH; public static bool WinMax;   // kích thước cửa sổ bộ cài lần trước (pixel)
    public static string GameDir = "";                           // thư mục game đã chọn lần trước
    static string File_ { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AoETipsMod", "installer.ini"); } }
    public static void Load()
    {
        UI.En = false;   // lần đầu: tiếng Việt (KHÔNG theo ngôn ngữ của Windows)
        try {
            if (!File.Exists(File_)) return;
            foreach (var raw in File.ReadAllLines(File_)) {
                int eq = raw.IndexOf('=');
                if (eq <= 0) continue;
                string k = raw.Substring(0, eq).Trim(), v = raw.Substring(eq + 1).Trim();
                if (k == "ui_lang") UI.En = v == "en";
                else if (k == "check_update") CheckUpdate = v != "0";
                else if (k == "win_w") int.TryParse(v, out WinW);
                else if (k == "win_h") int.TryParse(v, out WinH);
                else if (k == "win_max") WinMax = v == "1";
                else if (k == "game_dir") GameDir = v;
            }
        } catch { }
    }
    public static void Save()
    {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(File_));
            File.WriteAllText(File_, "ui_lang=" + (UI.En ? "en" : "vi") + "\r\ncheck_update=" + (CheckUpdate ? 1 : 0) + "\r\n"
                + "win_w=" + WinW + "\r\nwin_h=" + WinH + "\r\nwin_max=" + (WinMax ? 1 : 0) + "\r\n"
                + "game_dir=" + (GameDir ?? "").Replace("\r", "").Replace("\n", "") + "\r\n", Encoding.UTF8);
        } catch { }
    }
}

// ---------------------------------------------------------------- cấu hình (aoe_tips.ini)
class Cfg
{
    public int Corner = 1, Font = 0, Bold = 0, Outline = 1, Level = 1, Visible = 1, Width = 36,
               MarginX = 8, MarginY = 0, AutoHide = 0, ShowTraits = 1, ShowUpg = 1, AutoF4 = 1, AutoF11 = 1;
    // tính năng v1.2
    public int OnlyAge = 1, EnemyInfo = 1, HideDone = 1, MapTips = 1, FixRClick = 1, BlockF1 = 1, Lang = 0, D3kt = 1, Stats = 1, StatsOverlay = 1,
               KeyHome = 6, KeyToggle = 7, KeyCiv = 8, KeyCorner = 9;
    public string FontName = "Arial";
    public Color CTitle = Color.FromArgb(255, 220, 80), CTrait = Color.FromArgb(120, 210, 255),
                 CHead = Color.FromArgb(255, 220, 80), CUnit = Color.FromArgb(120, 255, 120), CText = Color.White;

    public Cfg() { Lang = UI.En ? 1 : 0; }

    public static string[] LevelName { get { return UI.En ? new[] { "Detailed", "Standard", "Brief" } : new[] { "Chi tiết", "Trung bình", "Tóm tắt" }; } }
    // [ngôn ngữ][0 luật D3KT, 1 luật tự do]: 3 mức (Chi tiết, Trung bình, Tóm tắt) + đối thủ
    static readonly string[][][] Files = {
        new[] {
            new[] { "aoe_tips_chitiet.txt", "aoe_tips.txt", "aoe_tips_tomtat.txt", "aoe_tips_doithu.txt" },
            new[] { "aoe_tips_tudo_chitiet.txt", "aoe_tips_tudo.txt", "aoe_tips_tudo_tomtat.txt", "aoe_tips_tudo_doithu.txt" },
        },
        new[] {
            new[] { "aoe_tips_en_detailed.txt", "aoe_tips_en.txt", "aoe_tips_en_brief.txt", "aoe_tips_en_enemy.txt" },
            new[] { "aoe_tips_en_open_detailed.txt", "aoe_tips_en_open.txt", "aoe_tips_en_open_brief.txt", "aoe_tips_en_open_enemy.txt" },
        },
    };
    // file tips của các bản trước v1.5 (3 cấp Người mới / Cơ bản / Nâng cao): cài hoặc gỡ thì xoá
    public static readonly string[] OldFiles = { "aoe_tips_nguoimoi.txt", "aoe_tips_nangcao.txt", "aoe_tips_en_beginner.txt", "aoe_tips_en_advanced.txt" };
    public static string LevelFile(int lang, int d3kt, int level) { return Files[lang & 1][d3kt != 0 ? 0 : 1][level]; }
    public static string FoeFile(int lang, int d3kt) { return Files[lang & 1][d3kt != 0 ? 0 : 1][3]; }
    public static IEnumerable<string> AllFiles()
    {
        foreach (var l in Files) foreach (var r in l) foreach (var f in r) yield return f;
    }
    public static readonly int[] KeyOpts = { 1, 2, 6, 7, 8, 9, 12 };   // phím F game KHÔNG dùng

    static Color Hex(string v, Color def)
    {
        v = v.Trim().TrimStart('#');
        int x;
        if (v.Length != 6 || !int.TryParse(v, NumberStyles.HexNumber, null, out x)) return def;
        return Color.FromArgb((x >> 16) & 255, (x >> 8) & 255, x & 255);
    }
    static string Hex(Color c) { return c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }
    static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
    static int Key(string v, int def)
    {
        int n;
        v = v.Trim().ToUpperInvariant();
        if (v.StartsWith("F") && int.TryParse(v.Substring(1), out n) && n >= 1 && n <= 12) return n;
        return def;
    }

    public static Cfg Load(string gameDir)
    {
        var c = new Cfg();
        string p = Path.Combine(gameDir ?? "", "aoe_tips.ini");
        if (string.IsNullOrEmpty(gameDir) || !File.Exists(p)) return c;
        bool hasLang = false;
        foreach (var raw in File.ReadAllLines(p, Encoding.UTF8)) {
            int eq = raw.IndexOf('=');
            if (eq <= 0) continue;
            string k = raw.Substring(0, eq).Trim(), v = raw.Substring(eq + 1).Trim();
            int n; int.TryParse(v, out n);
            switch (k) {
                case "corner": c.Corner = n & 3; break;
                case "font": c.Font = Clamp(n, 0, 40); break;
                case "font_name": if (v.Length > 0) c.FontName = v; break;
                case "bold": c.Bold = n != 0 ? 1 : 0; break;
                case "outline": c.Outline = n != 0 ? 1 : 0; break;
                case "level": c.Level = Clamp(n, 0, 2); break;
                case "visible": c.Visible = n != 0 ? 1 : 0; break;
                case "width": c.Width = Clamp(n, 20, 60); break;
                case "margin_x": c.MarginX = Clamp(n, 0, 400); break;
                case "margin_y": c.MarginY = Clamp(n, 0, 400); break;
                case "auto_hide_min": c.AutoHide = Clamp(n, 0, 120); break;
                case "show_traits": c.ShowTraits = n != 0 ? 1 : 0; break;
                case "show_upgrades": c.ShowUpg = n != 0 ? 1 : 0; break;
                case "auto_f4": c.AutoF4 = n != 0 ? 1 : 0; break;
                case "auto_f11": c.AutoF11 = n != 0 ? 1 : 0; break;
                case "color_title": c.CTitle = Hex(v, c.CTitle); break;
                case "color_trait": c.CTrait = Hex(v, c.CTrait); break;
                case "color_head": c.CHead = Hex(v, c.CHead); break;
                case "color_unit": c.CUnit = Hex(v, c.CUnit); break;
                case "color_text": c.CText = Hex(v, c.CText); break;
                case "only_current_age": c.OnlyAge = n != 0 ? 1 : 0; break;
                case "enemy_info": c.EnemyInfo = n != 0 ? 1 : 0; break;
                case "hide_done_upgrades": c.HideDone = n != 0 ? 1 : 0; break;
                case "map_tips": c.MapTips = n != 0 ? 1 : 0; break;
                case "fix_rclick": c.FixRClick = n != 0 ? 1 : 0; break;
                case "block_f1": c.BlockF1 = n != 0 ? 1 : 0; break;
                case "d3kt": c.D3kt = n != 0 ? 1 : 0; break;
                case "stats": c.Stats = n != 0 ? 1 : 0; break;
                case "stats_overlay": c.StatsOverlay = n != 0 ? 1 : 0; break;
                case "lang": c.Lang = v.ToLowerInvariant() == "en" ? 1 : 0; hasLang = true; break;
                case "key_home": c.KeyHome = Key(v, c.KeyHome); break;
                case "key_toggle": c.KeyToggle = Key(v, c.KeyToggle); break;
                case "key_civ": c.KeyCiv = Key(v, c.KeyCiv); break;
                case "key_corner": c.KeyCorner = Key(v, c.KeyCorner); break;
            }
        }
        if (!hasLang) c.Lang = 0;   // ini của bản cũ (chưa có lang) = tiếng Việt
        return c;
    }

    public void Save(string gameDir)
    {
        var sb = new StringBuilder();
        Action<string, object> W = (k, v) => sb.Append(k).Append('=').Append(v).Append("\r\n");
        W("corner", Corner); W("font", Font); W("font_name", FontName); W("bold", Bold); W("outline", Outline);
        W("level", Level); W("visible", Visible); W("width", Width); W("margin_x", MarginX); W("margin_y", MarginY);
        W("auto_hide_min", AutoHide); W("show_traits", ShowTraits); W("show_upgrades", ShowUpg);
        W("auto_f4", AutoF4); W("auto_f11", AutoF11);
        W("color_title", Hex(CTitle)); W("color_trait", Hex(CTrait)); W("color_head", Hex(CHead));
        W("color_unit", Hex(CUnit)); W("color_text", Hex(CText));
        W("only_current_age", OnlyAge); W("enemy_info", EnemyInfo); W("hide_done_upgrades", HideDone); W("map_tips", MapTips);
        W("lang", Lang == 1 ? "en" : "vi");
        W("key_home", "F" + KeyHome); W("key_toggle", "F" + KeyToggle); W("key_civ", "F" + KeyCiv); W("key_corner", "F" + KeyCorner);
        W("fix_rclick", FixRClick); W("block_f1", BlockF1); W("d3kt", D3kt); W("stats", Stats); W("stats_overlay", StatsOverlay);
        File.WriteAllText(Path.Combine(gameDir, "aoe_tips.ini"), sb.ToString(), new UTF8Encoding(false));
    }

    public Cfg Clone() { return (Cfg)MemberwiseClone(); }

    // bảng màu dựng sẵn: tiêu đề, đặc điểm, mục, quân, chữ thường
    public static string[] PaletteName { get { return UI.En
        ? new[] { "Default", "Clean white", "Classic gold", "High contrast", "Soft" }
        : new[] { "Mặc định", "Trắng gọn", "Vàng cổ điển", "Tương phản cao", "Dịu mắt" }; } }
    static readonly int[][] Palettes = {
        new[] { 0xFFDC50, 0x78D2FF, 0xFFDC50, 0x78FF78, 0xFFFFFF },
        new[] { 0xFFFFFF, 0xD0D0D0, 0xFFFFFF, 0xFFFFFF, 0xD0D0D0 },
        new[] { 0xFFD24A, 0xF0E0B0, 0xE0A030, 0xFFD24A, 0xF5ECD8 },
        new[] { 0xFFFF00, 0x00FFFF, 0xFFFF00, 0x00FF00, 0xFFFFFF },
        new[] { 0xE8C878, 0xA8C8E0, 0xD8B070, 0xA8D8A0, 0xE0E0D8 },
    };
    public void ApplyPalette(int i)
    {
        var p = Palettes[i];
        Func<int, Color> C = x => Color.FromArgb((x >> 16) & 255, (x >> 8) & 255, x & 255);
        CTitle = C(p[0]); CTrait = C(p[1]); CHead = C(p[2]); CUnit = C(p[3]); CText = C(p[4]);
    }
    public int MatchPalette()
    {
        for (int i = 0; i < Palettes.Length; i++) {
            var t = Clone(); t.ApplyPalette(i);
            if (t.CTitle.ToArgb() == CTitle.ToArgb() && t.CTrait.ToArgb() == CTrait.ToArgb() && t.CHead.ToArgb() == CHead.ToArgb()
                && t.CUnit.ToArgb() == CUnit.ToArgb() && t.CText.ToArgb() == CText.ToArgb()) return i;
        }
        return -1;
    }
}

// ---------------------------------------------------------------- chế độ cửa sổ của game (ddraw.ini của cnc-ddraw, XArena có sẵn)
static class WinMode
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int GetPrivateProfileString(string sec, string key, string def, StringBuilder buf, int size, string file);
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    static extern bool WritePrivateProfileString(string sec, string key, string val, string file);

    // mục riêng theo tên exe sẽ ghi đè [ddraw] nếu có khoá windowed/fullscreen/maintas
    static readonly string[] GameSections = { "empiresx", "EMPIRESX_HD", "EMPIRESX_HDR", "empires" };
    public static string[] Names { get { return UI.En
        ? new[] { "Fullscreen (changes resolution)", "Window, game size", "Window, fit screen", "Borderless fullscreen" }
        : new[] { "Toàn màn hình (đổi độ phân giải)", "Cửa sổ nhỏ (bằng game)", "Cửa sổ vừa màn hình", "Toàn màn hình KHÔNG viền" }; } }

    static string File_(string gameDir) { return Path.Combine(gameDir ?? "", "ddraw.ini"); }
    public static bool Available(string gameDir)
    {
        return !string.IsNullOrEmpty(gameDir) && File.Exists(File_(gameDir)) && File.Exists(Path.Combine(gameDir, "ddraw.dll"));
    }
    static string Get(string file, string sec, string key)
    {
        var sb = new StringBuilder(64);
        GetPrivateProfileString(sec, key, "\u0001", sb, sb.Capacity, file);
        string v = sb.ToString();
        return v == "\u0001" ? null : v.Trim();
    }
    // giá trị thật cnc-ddraw dùng: mục của game (nếu có) ghi đè [ddraw]
    static bool Flag(string file, string key)
    {
        string v = Get(file, "ddraw", key);
        foreach (var s in GameSections) { string v2 = Get(file, s, key); if (v2 != null) { v = v2; break; } }
        return v != null && (v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1" || v.Equals("yes", StringComparison.OrdinalIgnoreCase));
    }
    static void Set(string file, string key, bool on) { Set(file, key, on ? "true" : "false"); }
    static void Set(string file, string key, string v)
    {
        if (!WritePrivateProfileString("ddraw", key, v, file))
            throw new IOException(UI.S("KHÔNG ghi được ddraw.ini (lỗi ", "Could not write ddraw.ini (error ") + System.Runtime.InteropServices.Marshal.GetLastWin32Error() + ").");
        foreach (var s in GameSections) if (Get(file, s, key) != null) WritePrivateProfileString(s, key, v, file);
    }

    // mode: 0 = toàn màn hình thật (đổi độ phân giải máy), 1 = cửa sổ bằng độ phân giải game,
    //       2 = cửa sổ có viền kéo giãn vừa màn hình, 3 = toàn màn hình KHÔNG viền (kéo giãn, KHÔNG đổi độ phân giải);
    // aspect: giữ tỉ lệ khung hình khi kéo giãn (maintas)
    public static int Load(string gameDir, out bool aspect)
    {
        aspect = true;
        if (!Available(gameDir)) return 0;
        string f = File_(gameDir);
        aspect = Flag(f, "maintas");
        if (!Flag(f, "windowed")) return 0;
        if (Flag(f, "fullscreen")) return 3;
        int w; int.TryParse(Get(f, "ddraw", "width"), out w);
        return w > 0 ? 2 : 1;
    }

    const int WS_OVERLAPPEDWINDOW = 0x00CF0000;
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    struct RECT { public int L, T, R, B; }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool AdjustWindowRectEx(ref RECT r, int style, bool menu, int exStyle);

    // cửa sổ có thanh tiêu đề, lớn nhất mà vẫn nằm trọn trong màn hình (trừ taskbar): trả về vị trí cửa sổ + cỡ vùng hình.
    // KHÔNG cho cửa sổ tràn ra ngoài màn hình (kể cả viền ẩn): cnc-ddraw tính toạ độ chuột theo vị trí cửa sổ,
    // posX âm làm chuột KHÔNG chạm được mép trái của game nên KHÔNG cuộn bản đồ sang trái được.
    static Rectangle FitScreen()
    {
        var wa = Screen.PrimaryScreen.WorkingArea;
        var r = new RECT();
        AdjustWindowRectEx(ref r, WS_OVERLAPPEDWINDOW, false, 0);
        int top = -r.T, side = -r.L, bottom = r.B;
        if (top < 20 || side < 0 || bottom < 0) { top = SystemInformation.CaptionHeight + 8; side = bottom = 8; }
        return new Rectangle(wa.Left, wa.Top, wa.Width - 2 * side, wa.Height - top - bottom);
    }

    public static void Save(string gameDir, int mode, bool aspect)
    {
        string f = File_(gameDir);
        Set(f, "windowed", mode != 0);
        Set(f, "fullscreen", mode == 3);
        Set(f, "maintas", aspect);
        // Alt+Enter: chuyển cửa sổ <-> KHÔNG viền, KHÔNG đổi độ phân giải của máy
        Set(f, "toggle_borderless", mode != 0);
        if (mode == 2) {
            var c = FitScreen();
            Set(f, "width", c.Width.ToString()); Set(f, "height", c.Height.ToString());
            Set(f, "posX", c.X.ToString()); Set(f, "posY", c.Y.ToString());
            Set(f, "border", true); Set(f, "resizable", true);
        } else {
            Set(f, "width", "0"); Set(f, "height", "0");
            Set(f, "posX", "-32000"); Set(f, "posY", "-32000");   // giữa màn hình
        }
    }
}

// ---------------------------------------------------------------- độ phân giải của game
// Lưu ở HKCU\Software\Microsoft\Games\Age of Empires\1.00, khoá "Screen Size" (chiều rộng).
// EMPIRESX.EXE bản HD (0x416d8c) chỉ nhận 1366 → 1366x768, 1600 → 1600x900, 1920 → 1920x1080.
// Game ghi lại khoá này lúc thoát, nên chỉ đổi khi game đã tắt.
static class GameRes
{
    const string Key = @"Software\Microsoft\Games\Age of Empires\1.00", Val = "Screen Size";
    public static readonly int[] Widths = { 1366, 1600, 1920 };
    public static readonly string[] Names = { "1366 × 768", "1600 × 900", "1920 × 1080" };

    // chỉ số trong Widths, -1 nếu chưa có hoặc là giá trị khác
    public static int Load()
    {
        try {
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Key)) {
                object v = k == null ? null : k.GetValue(Val);
                return v is int ? Array.IndexOf(Widths, (int)v) : -1;
            }
        } catch { return -1; }
    }

    public static void Save(int idx)
    {
        using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Key))
            k.SetValue(Val, Widths[idx], Microsoft.Win32.RegistryValueKind.DWord);
    }
}

// ---------------------------------------------------------------- đọc file tips (giống mod)
class TipsCiv
{
    public int Id; public string Title;
    public List<string> General = new List<string>();
    public List<KeyValuePair<string, List<string>>> Subs = new List<KeyValuePair<string, List<string>>>();
}

static class TipsDoc
{
    public static List<TipsCiv> Parse(string text)
    {
        var list = new List<TipsCiv>();
        TipsCiv cur = null; List<string> target = null;
        foreach (var raw in text.Replace("\r", "").Split('\n')) {
            string s = raw.TrimEnd(' ', '\t');
            if (s.StartsWith("//")) continue;
            if (s.StartsWith("# CIV ")) {
                cur = new TipsCiv();
                string t = s.Substring(6).Trim();
                int sp = t.IndexOf(' ');
                int id;
                if (sp > 0 && int.TryParse(t.Substring(0, sp), out id)) { cur.Id = id; t = t.Substring(sp + 1).Trim(); }
                cur.Title = t; target = cur.General; list.Add(cur);
            } else if (s.StartsWith("# ")) { cur = null; target = null; }
            else if (s.StartsWith("## ") && cur != null) {
                var l = new List<string>();
                cur.Subs.Add(new KeyValuePair<string, List<string>>(s.Substring(3), l)); target = l;
            } else if (target != null && s.Length > 0) target.Add(s);
        }
        return list;
    }
}

// ---------------------------------------------------------------- xem trước (giả lập: Đời 3, bản đồ đất Hill Country, 1 đối thủ)
class PreviewBox : Control
{
    public Cfg Cfg; public TipsCiv Civ; public List<TipsCiv> Foes;
    public const int SimAge = 3;
    public const bool SimWater = false;   // D3KT chơi Hill Country: KHÔNG phải bản đồ nước
    static readonly string[] SimDone = { "Chặt gỗ 2", "Bánh xe", "Artisanship", "Wheel" };   // giả lập đã nâng

    public PreviewBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    struct Ln { public string T; public Color C; public bool B; }

    static int SectionAge(string name)
    {
        int n;
        if ((name.StartsWith("Đời ") || name.StartsWith("Age ")) && int.TryParse(Digits(name.Substring(4)), out n)) return n;
        return 0;
    }
    static string Digits(string s) { int i = 0; while (i < s.Length && s[i] >= '0' && s[i] <= '9') i++; return s.Substring(0, i); }
    static bool IsWater(string name) { return name.StartsWith("Bản đồ nước") || name.StartsWith("Water map"); }
    static bool IsUpg(string t) { return t.StartsWith("Nâng cấp") || t.StartsWith("Upgrades"); }

    // giống strip_done của mod: bỏ các nâng cấp đã nghiên cứu; null = đã nâng hết
    static string Strip(string src)
    {
        int c = src.IndexOf(':');
        if (c < 0) return src;
        var sb = new StringBuilder(src.Substring(0, c + 1)); int kept = 0;
        foreach (var g0 in src.Substring(c + 1).Split(new[] { " · " }, StringSplitOptions.None)) {
            string g = g0, suf = "";
            int p = g.LastIndexOf('(');
            if (p > 0 && g.EndsWith(")")) { suf = g.Substring(p); g = g.Substring(0, p); }
            var items = new List<string>();
            foreach (var it0 in g.Split(new[] { ", " }, StringSplitOptions.None)) {
                string it = it0.Trim();
                if (it.Length == 0) continue;
                bool done = false;
                foreach (var d in SimDone) if (it == d || it.StartsWith(d + " ") || it.StartsWith(d + "(")) done = true;
                if (!done) items.Add(it);
            }
            if (items.Count > 0) {
                sb.Append(kept++ > 0 ? " · " : " ").Append(string.Join(", ", items.ToArray()));
                if (suf.Length > 0) sb.Append(' ').Append(suf);
            }
        }
        return kept > 0 ? sb.ToString() : null;
    }

    List<Ln> Lines()
    {
        var L = new List<Ln>();
        if (Civ == null) { L.Add(new Ln { T = UI.S("(KHÔNG đọc được nội dung tips)", "(could not read the tips file)"), C = Color.Silver }); return L; }
        bool bold = Cfg.Bold != 0, en = Cfg.Lang == 1;
        Func<string, string, string> TR = (vi, e) => en ? e : vi;
        L.Add(new Ln { T = Civ.Title, C = Cfg.CTitle, B = true });
        if (Cfg.ShowTraits != 0) foreach (var t in Civ.General) L.Add(new Ln { T = t, C = Cfg.CTrait, B = bold });

        int target = 0;
        if (Cfg.OnlyAge != 0) {
            int best = 0, maxA = 0;
            foreach (var s in Civ.Subs) {
                int a = SectionAge(s.Key);
                if (a > maxA) maxA = a;
                if (a >= SimAge && (best == 0 || a < best)) best = a;
            }
            target = best != 0 ? best : maxA;
        }
        foreach (var s in Civ.Subs) {
            int a = SectionAge(s.Key);
            if (target != 0 && a != 0 && a != target) continue;
            if (IsWater(s.Key) && (Cfg.MapTips == 0 || !SimWater)) continue;   // như trong game: chỉ hiện trên bản đồ nước
            L.Add(new Ln { T = target != 0 && a > SimAge ? s.Key + TR(" (sắp tới)", " (next)") : s.Key, C = Cfg.CHead, B = true });
            foreach (var t in s.Value) {
                if (IsUpg(t)) {
                    if (Cfg.ShowUpg == 0) continue;
                    if (Cfg.HideDone != 0) {
                        string r = Strip(t);
                        if (r == null) L.Add(new Ln { T = t.Substring(0, t.IndexOf(':') + 1) + TR(" đã nâng hết", " all done"), C = Cfg.CUnit, B = bold });
                        else L.Add(new Ln { T = r, C = Cfg.CText, B = bold });
                        continue;
                    }
                }
                if (t.StartsWith("!")) L.Add(new Ln { T = t.Substring(1), C = Cfg.CUnit, B = true });
                else L.Add(new Ln { T = t, C = Cfg.CText, B = bold });
            }
        }
        if (Cfg.Stats != 0 && Cfg.StatsOverlay != 0) {   // mốc của bạn (số liệu giả lập)
            L.Add(new Ln { T = TR("Mốc: Đời 3 lúc 15:40 · nhanh hơn TB 0:57", "You: Age 3 at 15:40 · 0:57 faster than avg"), C = Color.FromArgb(120, 255, 120), B = bold });
            L.Add(new Ln { T = TR("Đời 4: mục tiêu ", "Age 4: target ") + (Cfg.D3kt != 0 ? "30:00" : "28:00") + TR(" · trung bình của bạn 31:20", " · your average 31:20"),
                C = Color.FromArgb(190, 190, 190), B = bold });
        }
        if (Cfg.EnemyInfo != 0 && Foes != null) {
            TipsCiv foe = null;
            int want = Civ.Id == 9 ? 2 : 9;   // giả lập đối thủ: Persian (hoặc Greek)
            foreach (var f in Foes) if (f.Id == want) foe = f;
            if (foe != null) {
                L.Add(new Ln { T = TR("Đối thủ:", "Enemies:"), C = Cfg.CHead, B = true });
                L.Add(new Ln { T = "Player 2 (" + foe.Title + ")" + (foe.General.Count > 0 ? ": " + foe.General[0] : ""), C = Cfg.CTrait, B = bold });
            }
        }
        return L;
    }

    // vẽ tips đúng cỡ thật (giả lập màn hình 1366x768) rồi thu nhỏ nếu cần
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        const int SW = 1366, SH = 768;
        int fs = Cfg.Font > 0 ? Cfg.Font : Math.Max(10, SH / 74);
        int width = Math.Min(fs * Cfg.Width, SW * 60 / 100), pad = fs / 2 + 1, textW = width - 2 * pad;
        bool right = (Cfg.Corner & 1) != 0, bottom = (Cfg.Corner & 2) != 0;
        var lines = Lines();

        Font fN, fB;
        try { fN = new Font(Cfg.FontName, fs, FontStyle.Regular, GraphicsUnit.Pixel); fB = new Font(Cfg.FontName, fs, FontStyle.Bold, GraphicsUnit.Pixel); }
        catch { fN = new Font("Arial", fs, GraphicsUnit.Pixel); fB = new Font("Arial", fs, FontStyle.Bold, GraphicsUnit.Pixel); }
        var fmt = new StringFormat { Alignment = right ? StringAlignment.Far : StringAlignment.Near };
        var heights = new int[lines.Count]; int total = pad * 2;
        using (var tmp = new Bitmap(1, 1)) using (var tg = Graphics.FromImage(tmp)) {
            tg.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
            for (int i = 0; i < lines.Count; i++) {
                heights[i] = (int)Math.Ceiling(tg.MeasureString(lines[i].T, lines[i].B ? fB : fN, textW, fmt).Height);
                total += heights[i];
            }
        }
        int ow = width, oh = Math.Max(total, 30);
        using (var bmp = new Bitmap(ow, oh)) {
            using (var bg = Graphics.FromImage(bmp)) {
                bg.Clear(Color.Transparent);
                bg.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                int y = pad;
                for (int i = 0; i < lines.Count; i++) {
                    var f = lines[i].B ? fB : fN;
                    if (Cfg.Outline != 0)
                        for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                            if (dx != 0 || dy != 0) bg.DrawString(lines[i].T, f, Brushes.Black, new RectangleF(pad + dx, y + dy, textW, heights[i]), fmt);
                    using (var b = new SolidBrush(lines[i].C)) bg.DrawString(lines[i].T, f, b, new RectangleF(pad, y, textW, heights[i]), fmt);
                    y += heights[i];
                }
            }
            // nền giả lập góc màn hình game
            int barH = SH / 26 + 4, panelH = SH * 22 / 100;
            float scale = Math.Min(1f, Math.Min((Width - 2f * 10) / ow, (Height - 2f * 10 - (bottom ? 34 : 18)) / oh));
            g.Clear(BackColor);
            var clip = Theme.Round(new RectangleF(0, 0, Width, Height), 8);
            g.SetClip(clip);
            using (var grass = new LinearGradientBrush(ClientRectangle, Color.FromArgb(62, 92, 38), Color.FromArgb(40, 66, 28), 60f))
                g.FillRectangle(grass, ClientRectangle);
            using (var dots = new HatchBrush(HatchStyle.DottedGrid, Color.FromArgb(28, 0, 0, 0), Color.Transparent))
                g.FillRectangle(dots, ClientRectangle);
            int stripH = Math.Max(8, (int)(barH * scale));
            using (var wood = new SolidBrush(Color.FromArgb(150, 110, 60))) {
                if (bottom) g.FillRectangle(wood, 0, Height - Math.Max(14, (int)(panelH * scale * 0.3f)), Width, Height);
                else g.FillRectangle(wood, 0, 0, Width, stripH);
            }
            int dw = (int)(ow * scale), dh = (int)(oh * scale);
            int mx = (int)(Cfg.MarginX * scale), my = (int)(Cfg.MarginY * scale);
            int px = right ? Width - dw - mx : mx;
            int py = bottom ? Height - Math.Max(14, (int)(panelH * scale * 0.3f)) - dh - my : stripH + my;
            g.InterpolationMode = scale < 1f ? InterpolationMode.HighQualityBicubic : InterpolationMode.NearestNeighbor;
            g.DrawImage(bmp, new Rectangle(px, py, dw, dh));
            if (scale < 0.999f)
                TextRenderer.DrawText(g, UI.S("thu nhỏ " + (int)(scale * 100) + "% để vừa khung", "scaled to " + (int)(scale * 100) + "% to fit"),
                    Theme.F(8f), new Point(right ? 8 : Width - 150, bottom ? 6 : Height - 22), Color.FromArgb(220, 255, 255, 255));
            g.ResetClip();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 8)) using (var p = new Pen(Theme.CardBorder)) g.DrawPath(p, path);
            clip.Dispose();
        }
        fN.Dispose(); fB.Dispose();
    }
}


// ---------------------------------------------------------------- trang TÙY CHỈNH (mode 0) và TÍNH NĂNG (mode 1), chung khung xem trước
class SettingsPage : Panel
{
    readonly Func<string> gameDir;
    readonly Func<string, string> tipsText;     // nội dung file tips theo tên file
    Cfg cfg = new Cfg();
    bool loading;
    string loadedDir;
    RadioList levels;
    DropDown cbFont, cbSize, cbCorner, cbHide, cbWidth, cbPalette, cbCiv, cbLang, cbWin, cbRes;
    int resIdx, resLoaded;    // độ phân giải đang chọn / đọc được từ registry (-1 = chưa có)
    int winMode, winLoaded;   // chế độ cửa sổ đang chọn / đọc được từ ddraw.ini
    bool winAspect, aspectLoaded;
    Switch tAspect;
    DropDown[] cbKey = new DropDown[4];
    Switch tBold, tOutline, tTraits, tUpg, tF4, tF11, tD3kt, tOnlyAge, tHideDone, tEnemy, tMap, tRClick, tF1, tStats, tStatsOv;
    Swatch[] sw = new Swatch[5];
    PreviewBox preview;
    InfoBar msg;
    Btn btnSave;
    Label title;
    ScrollHost look, feat;
    readonly Dictionary<string, List<TipsCiv>> docs = new Dictionary<string, List<TipsCiv>>();

    static readonly string[] Recommended = { "Arial", "Tahoma", "Segoe UI", "Verdana", "Calibri", "Times New Roman", "Trebuchet MS", "Cambria", "Georgia", "Consolas" };
    static readonly int[] HideMin = { 0, 5, 10, 15, 20, 30 };
    static readonly int[] Widths = { 28, 36, 46 };
    static readonly int[] CornerOf = { 1, 0, 3, 2 }; // Trên phải, Trên trái, Dưới phải, Dưới trái

    public SettingsPage(Func<string> gameDir, Func<string, string> tipsText, Size size)
    {
        this.gameDir = gameDir; this.tipsText = tipsText;
        BackColor = Theme.Bg; Size = size;
        const int P = 24, Top = 72, LW = 474;
        title = new Label { Location = new Point(P, 16), AutoSize = true, Font = Theme.Display(20f), ForeColor = Theme.Text, BackColor = Theme.Bg };
        Controls.Add(title);

        // ---------- TÙY CHỈNH
        look = new ScrollHost { Bounds = new Rectangle(P, Top, LW, size.Height - Top), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left };
        Controls.Add(look);
        int W = look.Inner;
        levels = new RadioList(W - 56 - 18, Cfg.LevelName, UI.En
            ? new[] { "Strengths, weaknesses, Age 3-4 units, why, upgrades, counters", "Strengths, weaknesses, Age 3-4 units, key upgrades, one tip", "One line each: strengths, weaknesses, Age 3-4 units" }
            : new[] { "Mạnh/yếu, quân đời 3-4, vì sao, nâng cấp, chia dân, khắc chế", "Mạnh/yếu, quân đời 3-4, nâng cấp chính, một mẹo", "Mạnh/yếu và quân đời 3-4, mỗi thứ một dòng" });
        levels.Changed += delegate { cfg.Level = levels.Selected; Sync(); };
        look.Add(new Row(W, "\uE8F1", UI.S("Mức hướng dẫn", "Guide level"),
            UI.S("Trong trận: Shift + phím Đổi góc để đổi nhanh", "In a match: Shift + the Move corner key to switch"), null, levels, false), 0);

        look.Add(new Section(UI.S("Cửa sổ game", "Game window"), W), 18);
        cbWin = new DropDown(240); look.Add(new Row(W, "", UI.S("Chế độ hiển thị", "Display mode"),
            UI.S("Alt+Enter: cửa sổ ↔ KHÔNG viền", "Alt+Enter: window ↔ borderless"), cbWin), 6);
        cbRes = new DropDown(160); look.Add(new Row(W, "\uE7F4", UI.S("Độ phân giải của game", "Game resolution"),
            UI.S("Cao hơn: thấy rộng bản đồ hơn, quân và chữ nhỏ hơn", "Higher: see more of the map, smaller units and text"), cbRes), 4);
        tAspect = new Switch(); look.Add(new Row(W, "\uE799", UI.S("Giữ tỉ lệ khung hình", "Keep aspect ratio"),
            UI.S("Khi kéo giãn: tắt thì hình lấp kín (bị bè ngang)", "When stretched: off fills it all (looks wider)"), tAspect), 4);
        look.Add(new Section(UI.S("Chữ", "Text"), W), 18);
        cbFont = new DropDown(180); look.Add(new Row(W, "\uE8D2", "Font", null, cbFont), 6);
        cbSize = new DropDown(130); look.Add(new Row(W, "\uE8E9", UI.S("Cỡ chữ", "Font size"), UI.S("Tự động: theo độ phân giải màn hình", "Auto: follows the screen resolution"), cbSize), 4);
        cbWidth = new DropDown(130); look.Add(new Row(W, "\uE740", UI.S("Độ rộng khung", "Box width"), null, cbWidth), 4);
        tBold = new Switch(); look.Add(new Row(W, "\uE8DD", UI.S("Chữ đậm", "Bold"), null, tBold), 4);
        tOutline = new Switch(); look.Add(new Row(W, "\uE7B3", UI.S("Viền đen", "Black outline"), UI.S("Dễ đọc trên nền sáng", "Easier to read on bright ground"), tOutline), 4);

        look.Add(new Section(UI.S("Màu chữ", "Colors"), W), 18);
        var swp = new Panel { Size = new Size(5 * 72, 54) };
        string[] sl = UI.En ? new[] { "Civ name", "Strengths", "Headings", "Units", "Text" } : new[] { "Tên dân", "Mạnh/yếu", "Tiêu đề", "Quân", "Chữ thường" };
        for (int i = 0; i < 5; i++) { sw[i] = new Swatch(sl[i]) { Location = new Point(i * 72, 0), BackColor = Theme.Card }; swp.Controls.Add(sw[i]); }
        cbPalette = new DropDown(160);
        look.Add(new Row(W, "\uE790", UI.S("Bảng màu", "Palette"), UI.S("Bấm vào ô màu để tự chọn", "Click a swatch to pick your own"), cbPalette, swp, false), 6);

        look.Add(new Section(UI.S("Hiển thị", "Display"), W), 18);
        cbCorner = new DropDown(140); look.Add(new Row(W, "\uE7C4", UI.S("Vị trí trên màn hình", "Screen corner"), null, cbCorner), 6);
        cbHide = new DropDown(150); look.Add(new Row(W, "\uE916", UI.S("Tự ẩn", "Auto-hide"), UI.S("Phím Ẩn/hiện để hiện lại", "Press Show/hide to bring it back"), cbHide), 4);
        tTraits = new Switch(); look.Add(new Row(W, "\uE946", UI.S("Dòng điểm mạnh/yếu", "Strengths & weaknesses lines"), null, tTraits), 4);
        tUpg = new Switch(); look.Add(new Row(W, "\uE8EC", UI.S("Dòng nâng cấp", "Upgrade lines"), null, tUpg), 4);
        look.Add(new Section(UI.S("Bảng của game", "Game panels"), W), 18);
        tF4 = new Switch(); look.Add(new Row(W, "\uE7FC", UI.S("Tự bật F4 khi vào trận", "Turn on F4 in a match"), null, tF4), 6);
        tF11 = new Switch(); look.Add(new Row(W, "\uE7FC", UI.S("Tự bật F11 khi vào trận", "Turn on F11 in a match"), null, tF11), 4);

        // ---------- TÍNH NĂNG
        feat = new ScrollHost { Bounds = new Rectangle(P, Top, LW, size.Height - Top), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left };
        Controls.Add(feat);
        feat.Add(new Section(UI.S("Trong trận", "In the match"), W), 0);
        tD3kt = new Switch(); feat.Add(new Row(W, "\uE8A5", UI.S("Hướng dẫn theo luật D3KT", "Guide for D3KT rules"),
            UI.S("Bật: KHÔNG thành, chòi; tự đặt trận offline theo luật. Tắt: luật tự do", "On: NO walls, NO towers; sets up offline games. Off: open rules"), tD3kt), 6);
        tOnlyAge = new Switch(); feat.Add(new Row(W, "\uE81C", UI.S("Chỉ hiện đời hiện tại", "Show only the current age"),
            UI.S("Đang Đời 3 thì chỉ hiện mục Đời 3; chưa tới thì hiện mục sắp tới", "In Age 3 only the Age 3 section shows; before that, the next one"), tOnlyAge), 4);
        tHideDone = new Switch(); feat.Add(new Row(W, "\uE73E", UI.S("Ẩn nâng cấp đã làm", "Hide researched upgrades"),
            UI.S("Nâng cấp đã nghiên cứu tự biến mất khỏi danh sách", "Upgrades you already researched drop off the list"), tHideDone), 4);
        tEnemy = new Switch(); feat.Add(new Row(W, "\uE716", UI.S("Thông tin đối thủ", "Enemy info"),
            UI.S("Dân tộc của đối thủ và cách đánh với họ", "Your enemies' civilizations and how to beat them"), tEnemy), 4);
        tMap = new Switch(); feat.Add(new Row(W, "\uE909", UI.S("Mẹo bản đồ nước", "Water-map tips"),
            UI.S("Mục 'Bản đồ nước' khi chơi bản đồ đảo, ven biển...", "The 'Water map' section on island, coastal... maps"), tMap), 4);

        feat.Add(new Section(UI.S("Thống kê", "Statistics"), W), 18);
        tStats = new Switch(); feat.Add(new Row(W, "\uE9D2", UI.S("Ghi số liệu mỗi trận", "Record every match"),
            UI.S("Mốc lên đời, dân số, nhà, tài nguyên... lưu trong thư mục stats của game; xem ở trang Thống kê", "Age-up times, population, housing, resources... saved in the game's stats folder; see the Statistics page"), tStats), 6);
        tStatsOv = new Switch(); feat.Add(new Row(W, "\uE7B3", UI.S("Mốc của bạn trong trận", "Your milestones in the match"),
            UI.S("Trong tips: lên đời nhanh/chậm hơn trung bình, mục tiêu đời kế; hết trận hiện bảng tổng kết", "In the tips: age-ups vs your average, the next age's target; a summary when the match ends"), tStatsOv), 4);

        feat.Add(new Section(UI.S("Sửa lỗi game", "Game fixes"), W), 18);
        tRClick = new Switch(); feat.Add(new Row(W, "\uE962", UI.S("Sửa lỗi mất click chuột phải", "Fix missed right-clicks"),
            UI.S("Click nhanh hoặc vừa rê chuột vừa click (đi quân, cắm cờ) KHÔNG còn mất lệnh", "Fast clicks or clicks while moving the mouse (move, rally point) no longer get dropped"), tRClick), 6);
        tF1 = new Switch(); feat.Add(new Row(W, "\uE897", UI.S("Tắt phím F1 (trợ giúp của game)", "Disable F1 (the game's help)"),
            UI.S("Bấm nhầm F1 KHÔNG còn mở bảng hướng dẫn của game", "Pressing F1 by accident no longer opens the game's help"), tF1), 4);

        feat.Add(new Section(UI.S("Ngôn ngữ", "Language"), W), 18);
        cbLang = new DropDown(140); feat.Add(new Row(W, "\uE8C1", UI.S("Ngôn ngữ của tips", "Tips language"), null, cbLang), 6);

        feat.Add(new Section(UI.S("Phím tắt trong trận", "In-match hotkeys"), W), 18);
        string[] kl = UI.En ? new[] { "Back to my civ", "Show / hide", "Other civs", "Move corner" } : new[] { "Về dân mình", "Ẩn / hiện", "Dân khác", "Đổi góc" };
        string[] kd = UI.En ? new[] { null, null, "Shift + this key: go back", "Shift + this key: change level" }
                            : new[] { null, null, "Shift + phím này: lùi lại", "Shift + phím này: đổi cấp độ" };
        int[] order = { 1, 3, 2, 0 };
        for (int j = 0; j < 4; j++) {
            int i = order[j];
            cbKey[i] = new DropDown(90);
            feat.Add(new Row(W, "\uE765", kl[i], kd[i], cbKey[i]), j == 0 ? 6 : 4);
        }
        feat.Add(new Label { Size = new Size(W, 40), Font = Theme.F(9f), ForeColor = Theme.Text3, BackColor = Theme.Bg, TextAlign = ContentAlignment.MiddleLeft,
            Text = UI.S("F3, F4, F5, F10, F11 game đã dùng nên KHÔNG trong danh sách.", "F3, F4, F5, F10, F11 are used by the game, so they are not offered.") }, 6);

        // ---------- cột phải: xem trước (chung)
        int R = P + LW + 12, RW = size.Width - R - P;
        Controls.Add(new Label { Text = UI.S("Xem trước", "Preview"), Location = new Point(R, Top + 6), AutoSize = true, Font = Theme.F(10.5f, true), ForeColor = Theme.Text, BackColor = Theme.Bg });
        cbCiv = new DropDown(180) { Location = new Point(R + RW - 180, Top), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        Controls.Add(cbCiv);
        preview = new PreviewBox { Bounds = new Rectangle(R, Top + 42, RW, 300), Cfg = cfg, BackColor = Theme.Bg, Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        Controls.Add(preview);
        btnSave = new Btn(UI.S("Lưu cài đặt", "Save settings"), true) { Bounds = new Rectangle(R, Top + 356, RW - 128, 34), Glyph = "\uE74E", Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        btnSave.Click += delegate { Save(); };
        Controls.Add(btnSave);
        var btnReset = new Btn(UI.S("Mặc định", "Defaults"), false) { Bounds = new Rectangle(R + RW - 118, Top + 356, 118, 34), Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
        btnReset.Click += delegate {
            var lv = cfg.Level; var lg = cfg.Lang; cfg = new Cfg(); cfg.Level = lv; cfg.Lang = lg; preview.Cfg = cfg; Fill();
            msg.Show(0, UI.S("Đã đặt lại mặc định (chưa lưu).", "Defaults restored (not saved yet)."));
        };
        Controls.Add(btnReset);
        msg = new InfoBar(RW) { Location = new Point(R, Top + 402), Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        Controls.Add(msg);
        Controls.Add(new Label { Bounds = new Rectangle(R, size.Height - 52, RW, 44), Font = Theme.F(8.5f), ForeColor = Theme.Text3, BackColor = Theme.Bg,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Text = UI.S("Xem trước: Đời 3, bản đồ Hill Country (mục Bản đồ nước ẩn), đối thủ Persian, đã nâng Chặt gỗ 2, Bánh xe.",
                        "Preview: Age 3, Hill Country (Water map section hidden), a Persian enemy, Artisanship and Wheel done.") });

        // nạp danh sách
        var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in FontFamily.Families) installed.Add(f.Name);
        foreach (var f in Recommended) if (installed.Contains(f)) cbFont.Items.Add(f);
        foreach (var f in FontFamily.Families) if (!cbFont.Items.Contains(f.Name) && !f.Name.StartsWith("@")) cbFont.Items.Add(f.Name);
        cbSize.Items.Add(UI.S("Tự động", "Auto")); for (int s = 9; s <= 24; s++) cbSize.Items.Add(s + " px");
        cbWidth.Items.AddRange(UI.En ? new[] { "Narrow", "Medium", "Wide" } : new[] { "Hẹp", "Vừa", "Rộng" });
        cbCorner.Items.AddRange(UI.En ? new[] { "Top right", "Top left", "Bottom right", "Bottom left" } : new[] { "Trên phải", "Trên trái", "Dưới phải", "Dưới trái" });
        cbHide.Items.Add(UI.S("KHÔNG tự ẩn", "Never")); for (int i = 1; i < HideMin.Length; i++) cbHide.Items.Add(UI.S("Sau " + HideMin[i] + " phút", "After " + HideMin[i] + " min"));
        cbPalette.Items.AddRange(Cfg.PaletteName); cbPalette.Items.Add(UI.S("Tùy chọn", "Custom"));
        cbLang.Items.AddRange(new[] { "Tiếng Việt", "English" });
        cbWin.Items.AddRange(WinMode.Names);
        cbWin.SelectedIndexChanged += delegate { if (!loading) winMode = Math.Max(0, cbWin.SelectedIndex); };
        tAspect.Changed += delegate { if (!loading) winAspect = tAspect.On; };
        cbRes.Items.AddRange(GameRes.Names);
        cbRes.SelectedIndexChanged += delegate { if (!loading) resIdx = cbRes.SelectedIndex; };
        foreach (var cb in cbKey) foreach (var k in Cfg.KeyOpts) cb.Items.Add("F" + k);

        EventHandler ch = delegate { if (!loading) Read(); };
        foreach (var c in new[] { cbFont, cbSize, cbCorner, cbHide, cbWidth, cbLang }) c.SelectedIndexChanged += ch;
        foreach (var c in cbKey) c.SelectedIndexChanged += ch;
        foreach (var t in new[] { tBold, tOutline, tTraits, tUpg, tF4, tF11, tD3kt, tOnlyAge, tHideDone, tEnemy, tMap, tRClick, tF1, tStats, tStatsOv }) t.Changed += ch;
        foreach (var s in sw) s.Changed += delegate { if (!loading) { Read(); loading = true; cbPalette.SelectedIndex = PalIndex(); loading = false; } };
        cbPalette.SelectedIndexChanged += delegate {
            if (loading || cbPalette.SelectedIndex >= Cfg.PaletteName.Length) return;
            cfg.ApplyPalette(cbPalette.SelectedIndex); Fill();
        };
        cbCiv.SelectedIndexChanged += delegate { UpdatePreview(); };
        SetMode(0);
    }

    public void OpenFontList() { cbFont.Open(); }   // dùng khi chụp ảnh kiểm tra

    public void SetMode(int m)
    {
        look.Visible = m == 0; feat.Visible = m == 1;
        title.Text = m == 0 ? UI.S("Tùy chỉnh", "Appearance") : UI.S("Tính năng", "Features");
    }

    int PalIndex() { int m = cfg.MatchPalette(); return m < 0 ? Cfg.PaletteName.Length : m; }

    List<TipsCiv> Doc(string file)
    {
        List<TipsCiv> d;
        if (!docs.TryGetValue(file, out d)) {
            try { d = TipsDoc.Parse(tipsText(file)); } catch { d = new List<TipsCiv>(); }
            docs[file] = d;
        }
        return d;
    }

    // nạp lại từ thư mục game: khi đổi thư mục, sau khi cài, hoặc lần đầu (force)
    public void Reload(bool force)
    {
        string dir = gameDir();
        if (!force && dir == loadedDir) return;
        loadedDir = dir;
        cfg = Cfg.Load(dir);
        preview.Cfg = cfg;
        winMode = winLoaded = WinMode.Load(dir, out winAspect);
        aspectLoaded = winAspect;
        resIdx = resLoaded = GameRes.Load();
        cbWin.Enabled = tAspect.Enabled = WinMode.Available(dir);
        docs.Clear();
        loading = true;
        int keep = cbCiv.SelectedIndex;
        cbCiv.Items.Clear();
        foreach (var c in Doc(Cfg.LevelFile(cfg.Lang, cfg.D3kt, 1))) cbCiv.Items.Add(c.Title);
        cbCiv.SelectedIndex = keep >= 0 && keep < cbCiv.Items.Count ? keep : cbCiv.Items.Count > 0 ? 0 : -1;
        cbCiv.Invalidate();
        loading = false;
        Fill();
        bool ok = Mod.IsGameDir(dir);
        btnSave.Enabled = ok;
        if (ok) msg.Show(0, ""); else msg.Show(2, UI.S("Chưa có thư mục game. Hãy chọn ở trang Cài mod trước.", "No game folder yet. Pick it on the Install page first."));
    }

    static int Nearest(int[] arr, int v)
    {
        int bi = 0;
        for (int i = 0; i < arr.Length; i++) if (Math.Abs(arr[i] - v) < Math.Abs(arr[bi] - v)) bi = i;
        return bi;
    }

    void Fill()
    {
        loading = true;
        int fi = cbFont.Items.IndexOf(cfg.FontName);
        if (fi < 0) { cbFont.Items.Insert(0, cfg.FontName); fi = 0; }
        cbFont.SelectedIndex = fi;
        cbSize.SelectedIndex = cfg.Font >= 9 && cfg.Font <= 24 ? cfg.Font - 8 : 0;
        cbWidth.SelectedIndex = Nearest(Widths, cfg.Width);
        cbCorner.SelectedIndex = Array.IndexOf(CornerOf, cfg.Corner & 3);
        int hi = 0; for (int i = 0; i < HideMin.Length; i++) if (HideMin[i] == cfg.AutoHide) hi = i;
        cbHide.SelectedIndex = hi;
        tBold.On = cfg.Bold != 0; tOutline.On = cfg.Outline != 0; tTraits.On = cfg.ShowTraits != 0; tUpg.On = cfg.ShowUpg != 0;
        tF4.On = cfg.AutoF4 != 0; tF11.On = cfg.AutoF11 != 0;
        sw[0].Color = cfg.CTitle; sw[1].Color = cfg.CTrait; sw[2].Color = cfg.CHead; sw[3].Color = cfg.CUnit; sw[4].Color = cfg.CText;
        cbPalette.SelectedIndex = PalIndex();
        tD3kt.On = cfg.D3kt != 0;
        tOnlyAge.On = cfg.OnlyAge != 0; tHideDone.On = cfg.HideDone != 0; tEnemy.On = cfg.EnemyInfo != 0; tMap.On = cfg.MapTips != 0; tRClick.On = cfg.FixRClick != 0; tF1.On = cfg.BlockF1 != 0;
        tStats.On = cfg.Stats != 0; tStatsOv.On = cfg.StatsOverlay != 0;
        cbLang.SelectedIndex = cfg.Lang;
        cbWin.SelectedIndex = winMode; tAspect.On = winAspect;
        cbRes.SelectedIndex = resIdx;
        int[] keys = { cfg.KeyHome, cfg.KeyToggle, cfg.KeyCiv, cfg.KeyCorner };
        for (int i = 0; i < 4; i++) cbKey[i].SelectedIndex = Math.Max(0, Array.IndexOf(Cfg.KeyOpts, keys[i]));
        loading = false;
        Sync();
    }

    void Read()
    {
        cfg.FontName = cbFont.SelectedItem ?? "Arial";
        cfg.Font = cbSize.SelectedIndex <= 0 ? 0 : cbSize.SelectedIndex + 8;
        cfg.Width = Widths[Math.Max(0, cbWidth.SelectedIndex)];
        cfg.Corner = CornerOf[Math.Max(0, cbCorner.SelectedIndex)];
        cfg.AutoHide = HideMin[Math.Max(0, cbHide.SelectedIndex)];
        cfg.Bold = tBold.On ? 1 : 0; cfg.Outline = tOutline.On ? 1 : 0; cfg.ShowTraits = tTraits.On ? 1 : 0; cfg.ShowUpg = tUpg.On ? 1 : 0;
        cfg.AutoF4 = tF4.On ? 1 : 0; cfg.AutoF11 = tF11.On ? 1 : 0;
        cfg.CTitle = sw[0].Color; cfg.CTrait = sw[1].Color; cfg.CHead = sw[2].Color; cfg.CUnit = sw[3].Color; cfg.CText = sw[4].Color;
        cfg.D3kt = tD3kt.On ? 1 : 0;
        cfg.OnlyAge = tOnlyAge.On ? 1 : 0; cfg.HideDone = tHideDone.On ? 1 : 0; cfg.EnemyInfo = tEnemy.On ? 1 : 0; cfg.MapTips = tMap.On ? 1 : 0; cfg.FixRClick = tRClick.On ? 1 : 0; cfg.BlockF1 = tF1.On ? 1 : 0;
        cfg.Stats = tStats.On ? 1 : 0; cfg.StatsOverlay = tStatsOv.On ? 1 : 0;
        cfg.Lang = Math.Max(0, cbLang.SelectedIndex);
        cfg.KeyHome = Cfg.KeyOpts[Math.Max(0, cbKey[0].SelectedIndex)]; cfg.KeyToggle = Cfg.KeyOpts[Math.Max(0, cbKey[1].SelectedIndex)];
        cfg.KeyCiv = Cfg.KeyOpts[Math.Max(0, cbKey[2].SelectedIndex)]; cfg.KeyCorner = Cfg.KeyOpts[Math.Max(0, cbKey[3].SelectedIndex)];
        Sync();
    }

    void Sync()
    {
        levels.Selected = cfg.Level;
        UpdatePreview();
    }

    void UpdatePreview()
    {
        var doc = Doc(Cfg.LevelFile(cfg.Lang, cfg.D3kt, cfg.Level));
        var basic = Doc(Cfg.LevelFile(cfg.Lang, cfg.D3kt, 1));
        TipsCiv civ = null;
        if (cbCiv.SelectedIndex >= 0 && cbCiv.SelectedIndex < basic.Count) {
            int id = basic[cbCiv.SelectedIndex].Id;
            foreach (var c in doc) if (c.Id == id) civ = c;
        }
        if (civ == null && doc.Count > 0) civ = doc[0];
        preview.Civ = civ; preview.Foes = Doc(Cfg.FoeFile(cfg.Lang, cfg.D3kt)); preview.Cfg = cfg; preview.Invalidate();
    }

    void Save()
    {
        string d = gameDir();
        try {
            if (!Mod.IsGameDir(d)) throw new Exception(UI.S("Chưa có thư mục game.", "No game folder."));
            Read();
            var ks = new HashSet<int> { cfg.KeyHome, cfg.KeyToggle, cfg.KeyCiv, cfg.KeyCorner };
            if (ks.Count < 4) throw new Exception(UI.S("Mỗi phím tắt phải là một phím khác nhau (trang Tính năng).", "Each hotkey must be a different key (Features page)."));
            cfg.Save(d);
            // cnc-ddraw (chế độ cửa sổ) và game (độ phân giải) ghi lại cài đặt khi thoát, nên phải đổi lúc game đã tắt.
            bool running = Mod.GameRunning(), resDirty = resIdx >= 0 && resIdx != resLoaded;
            bool winDirty = WinMode.Available(d) && (winMode != winLoaded || winAspect != aspectLoaded);
            if (running && (winDirty || resDirty)) {
                msg.Show(2, UI.S("Đã lưu tips. Chế độ cửa sổ / độ phân giải chưa đổi vì game đang mở: thoát game rồi bấm Lưu lại.",
                                 "Tips saved. The window mode / resolution was not changed because the game is running: quit the game and save again."));
                return;
            }
            if (!running) {
                // luôn ghi lại chế độ cửa sổ (kể cả chọn lại chế độ cũ) để sửa vị trí/cỡ cửa sổ cũ còn lưu trong ddraw.ini
                if (WinMode.Available(d)) { WinMode.Save(d, winMode, winAspect); winLoaded = winMode; aspectLoaded = winAspect; }
                if (resDirty) { GameRes.Save(resIdx); resLoaded = resIdx; }
            }
            msg.Show(1, Mod.GameRunning()
                ? UI.S("Đã lưu. Game đang mở: mod sẽ tự áp dụng trong khoảng 1 giây.", "Saved. The game is running: the mod applies it within about 1 second.")
                : (Mod.IsInstalled(d) ? UI.S("Đã lưu. Áp dụng khi bạn mở game.", "Saved. Applies when you start the game.")
                                      : UI.S("Đã lưu. Hãy cài mod ở trang Cài mod để dùng.", "Saved. Install the mod on the Install page to use it.")));
        } catch (Exception ex) {
            msg.Show(3, ex.Message);
        }
    }
}
