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
    static string File_ { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AoETipsMod", "installer.ini"); } }
    public static void Load()
    {
        UI.En = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "vi";
        try {
            if (!File.Exists(File_)) return;
            foreach (var raw in File.ReadAllLines(File_)) {
                int eq = raw.IndexOf('=');
                if (eq <= 0) continue;
                string k = raw.Substring(0, eq).Trim(), v = raw.Substring(eq + 1).Trim();
                if (k == "ui_lang") UI.En = v == "en";
                else if (k == "check_update") CheckUpdate = v != "0";
            }
        } catch { }
    }
    public static void Save()
    {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(File_));
            File.WriteAllText(File_, "ui_lang=" + (UI.En ? "en" : "vi") + "\r\ncheck_update=" + (CheckUpdate ? 1 : 0) + "\r\n");
        } catch { }
    }
}

// ---------------------------------------------------------------- cấu hình (aoe_tips.ini)
class Cfg
{
    public int Corner = 1, Font = 0, Bold = 0, Outline = 1, Level = 1, Visible = 1, Width = 36,
               MarginX = 8, MarginY = 0, AutoHide = 0, ShowTraits = 1, ShowUpg = 1, AutoF4 = 1, AutoF11 = 1;
    // tính năng v1.2
    public int OnlyAge = 1, EnemyInfo = 1, HideDone = 1, Clock = 1, Age2 = 6, Age3 = 15, Age4 = 28, MapTips = 1, Lang = 0,
               KeyHome = 6, KeyToggle = 7, KeyCiv = 8, KeyCorner = 9;
    public string FontName = "Arial";
    public Color CTitle = Color.FromArgb(255, 220, 80), CTrait = Color.FromArgb(120, 210, 255),
                 CHead = Color.FromArgb(255, 220, 80), CUnit = Color.FromArgb(120, 255, 120), CText = Color.White;

    public Cfg() { Lang = UI.En ? 1 : 0; }

    public static string[] LevelName { get { return UI.En ? new[] { "Beginner", "Standard", "Advanced" } : new[] { "Người mới", "Cơ bản", "Nâng cao" }; } }
    static readonly string[][] Files = {
        new[] { "aoe_tips_nguoimoi.txt", "aoe_tips.txt", "aoe_tips_nangcao.txt", "aoe_tips_doithu.txt" },
        new[] { "aoe_tips_en_beginner.txt", "aoe_tips_en.txt", "aoe_tips_en_advanced.txt", "aoe_tips_en_enemy.txt" },
    };
    public static string LevelFile(int lang, int level) { return Files[lang & 1][level]; }
    public static string FoeFile(int lang) { return Files[lang & 1][3]; }
    public static IEnumerable<string> AllFiles()
    {
        foreach (var a in Files) foreach (var f in a) yield return f;
    }
    public static readonly int[] KeyOpts = { 1, 2, 6, 7, 8, 9, 12 };   // phím F game không dùng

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
                case "clock": c.Clock = n != 0 ? 1 : 0; break;
                case "age2_min": c.Age2 = Clamp(n, 0, 99); break;
                case "age3_min": c.Age3 = Clamp(n, 0, 99); break;
                case "age4_min": c.Age4 = Clamp(n, 0, 99); break;
                case "map_tips": c.MapTips = n != 0 ? 1 : 0; break;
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
        W("only_current_age", OnlyAge); W("enemy_info", EnemyInfo); W("hide_done_upgrades", HideDone); W("clock", Clock);
        W("age2_min", Age2); W("age3_min", Age3); W("age4_min", Age4); W("map_tips", MapTips); W("lang", Lang == 1 ? "en" : "vi");
        W("key_home", "F" + KeyHome); W("key_toggle", "F" + KeyToggle); W("key_civ", "F" + KeyCiv); W("key_corner", "F" + KeyCorner);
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

// ---------------------------------------------------------------- điều khiển tự vẽ
class Toggle : Control
{
    bool on;
    public event EventHandler Changed;
    public bool On { get { return on; } set { on = value; Invalidate(); } }
    public Toggle(string text)
    {
        Text = text; Cursor = Cursors.Hand; Font = Theme.F(10f); Height = 26;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Theme.Bg;
    }
    protected override void OnClick(EventArgs e) { On = !On; if (Changed != null) Changed(this, e); base.OnClick(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(BackColor);
        var r = new Rectangle(0, 5, 34, 16);
        using (var path = FlatBtn.Round(r, 8)) using (var b = new SolidBrush(on ? Theme.GoldDark : Theme.Line)) g.FillPath(b, path);
        using (var b = new SolidBrush(on ? Theme.Gold : Theme.Muted)) g.FillEllipse(b, on ? 20 : 2, 7, 12, 12);
        TextRenderer.DrawText(g, Text, Font, new Point(42, 4), Theme.Text);
    }
}

class Choice : Control
{
    public bool Selected; public string Sub;
    bool hover;
    public Choice(string title, string sub)
    {
        Text = title; Sub = sub; Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Parent.BackColor);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = FlatBtn.Round(r, 8)) {
            using (var b = new SolidBrush(Selected ? Color.FromArgb(58, 46, 26) : hover ? Theme.Line : Theme.Panel)) g.FillPath(b, path);
            using (var p = new Pen(Selected ? Theme.Gold : Theme.Line, Selected ? 2 : 1)) g.DrawPath(p, path);
        }
        TextRenderer.DrawText(g, Text, Theme.F(10.5f, FontStyle.Bold), new Rectangle(10, 6, Width - 20, 22), Selected ? Theme.Gold : Theme.Text, TextFormatFlags.Left);
        TextRenderer.DrawText(g, Sub, Theme.F(8.5f), new Rectangle(10, 28, Width - 16, Height - 30), Theme.Muted, TextFormatFlags.WordBreak | TextFormatFlags.Left);
    }
}

class Swatch : Control
{
    Color c;
    public event EventHandler Changed;
    public Color Color { get { return c; } set { c = value; Invalidate(); } }
    public Swatch(string label)
    {
        Text = label; Cursor = Cursors.Hand; Size = new Size(76, 52);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnClick(EventArgs e)
    {
        using (var d = new ColorDialog { Color = c, FullOpen = true, AnyColor = true }) {
            if (d.ShowDialog(FindForm()) == DialogResult.OK) { Color = d.Color; if (Changed != null) Changed(this, e); }
        }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Parent.BackColor);
        var r = new Rectangle((Width - 30) / 2, 2, 30, 24);
        using (var path = FlatBtn.Round(r, 5)) {
            using (var b = new SolidBrush(c)) g.FillPath(b, path);
            using (var p = new Pen(Theme.Line, 2)) g.DrawPath(p, path);
        }
        TextRenderer.DrawText(g, Text, Theme.F(8.5f), new Rectangle(0, 30, Width, 20), Theme.Muted, TextFormatFlags.HorizontalCenter);
    }
}

// ô chọn tối màu
class DarkCombo : ComboBox
{
    public DarkCombo(int w)
    {
        DropDownStyle = ComboBoxStyle.DropDownList; FlatStyle = FlatStyle.Flat;
        BackColor = Theme.Panel; ForeColor = Theme.Text; Font = Theme.F(10f); Width = w;
        DrawMode = DrawMode.OwnerDrawFixed; ItemHeight = 22; MaxDropDownItems = 14;
    }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        bool sel = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
        using (var b = new SolidBrush(sel ? Theme.GoldDark : Theme.Panel)) e.Graphics.FillRectangle(b, e.Bounds);
        TextRenderer.DrawText(e.Graphics, Items[e.Index].ToString(), Font, new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 6, e.Bounds.Height),
            sel ? Color.FromArgb(28, 22, 12) : Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }
}

// ---------------------------------------------------------------- xem trước (giả lập: 12:31, Đời 3, bản đồ nước, 1 đối thủ)
class PreviewBox : Control
{
    public Cfg Cfg; public TipsCiv Civ; public List<TipsCiv> Foes;
    public const int SimSec = 12 * 60 + 31, SimAge = 3;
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
        if (Civ == null) { L.Add(new Ln { T = UI.S("(không đọc được nội dung tips)", "(could not read the tips file)"), C = Color.Silver }); return L; }
        bool bold = Cfg.Bold != 0, en = Cfg.Lang == 1;
        Func<string, string, string> TR = (vi, e) => en ? e : vi;
        L.Add(new Ln { T = Civ.Title, C = Cfg.CTitle, B = true });
        if (Cfg.Clock != 0) {
            string clk = (SimSec / 60) + ":" + (SimSec % 60).ToString("00");
            if (Cfg.Age4 > 0) {
                bool late = SimSec >= Cfg.Age4 * 60;
                L.Add(new Ln { T = string.Format(late ? TR("{0} · Đời {1} · đã trễ mốc lên đời {2} ({3}:00)", "{0} · Age {1} · late for age {2} ({3}:00)")
                                                      : TR("{0} · Đời {1} · nên lên đời {2} trước {3}:00", "{0} · Age {1} · aim for age {2} by {3}:00"),
                                                 clk, SimAge, SimAge + 1, Cfg.Age4), C = late ? Color.FromArgb(255, 90, 80) : Cfg.CText, B = bold });
            } else L.Add(new Ln { T = string.Format(TR("{0} · Đời {1}", "{0} · Age {1}"), clk, SimAge), C = Cfg.CText, B = bold });
        }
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
            if (IsWater(s.Key) && Cfg.MapTips == 0) continue;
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
                    Theme.F(8f), new Point(right ? 8 : Width - 150, bottom ? 6 : stripH + 4), Color.FromArgb(220, 255, 255, 255));
        }
        fN.Dispose(); fB.Dispose();
        using (var p = new Pen(Theme.Line)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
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
    Choice[] levels = new Choice[3];
    DarkCombo cbFont, cbSize, cbCorner, cbHide, cbWidth, cbPalette, cbCiv, cbLang, cbA2, cbA3, cbA4;
    DarkCombo[] cbKey = new DarkCombo[4];
    Toggle tBold, tOutline, tTraits, tUpg, tF4, tF11, tOnlyAge, tClock, tHideDone, tEnemy, tMap;
    Swatch[] sw = new Swatch[5];
    PreviewBox preview;
    Label msg;
    FlatBtn btnSave;
    readonly Dictionary<string, List<TipsCiv>> docs = new Dictionary<string, List<TipsCiv>>();
    readonly List<Control> look = new List<Control>(), feat = new List<Control>();

    static readonly string[] Recommended = { "Arial", "Tahoma", "Segoe UI", "Verdana", "Calibri", "Times New Roman", "Trebuchet MS", "Cambria", "Georgia", "Consolas" };
    static readonly int[] HideMin = { 0, 5, 10, 15, 20, 30 };
    static readonly int[] Widths = { 28, 36, 46 };
    static readonly int[] CornerOf = { 1, 0, 3, 2 }; // Trên phải, Trên trái, Dưới phải, Dưới trái
    static readonly int[] AgeMins = { 0, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 20, 22, 24, 25, 26, 28, 30, 32, 35, 40, 45, 50, 60 };

    Label H(string t, int x, int y)
    {
        var l = new Label { Text = t, Location = new Point(x, y), AutoSize = true, Font = Theme.F(9f, FontStyle.Bold), ForeColor = Theme.Muted, BackColor = Color.Transparent };
        Controls.Add(l); return l;
    }
    Label T(string t, int x, int y)
    {
        var l = new Label { Text = t, Location = new Point(x, y), AutoSize = true, Font = Theme.F(10f), ForeColor = Theme.Text, BackColor = Color.Transparent };
        Controls.Add(l); return l;
    }
    Label Sub(string t, int x, int y)
    {
        var l = new Label { Text = t, Location = new Point(x, y), AutoSize = true, Font = Theme.F(8.5f), ForeColor = Theme.Muted, BackColor = Color.Transparent };
        Controls.Add(l); return l;
    }
    T Add<T>(T c) where T : Control { Controls.Add(c); return c; }

    public SettingsPage(Func<string> gameDir, Func<string, string> tipsText)
    {
        this.gameDir = gameDir; this.tipsText = tipsText;
        BackColor = Theme.Bg;
        int L = 28;
        int mark = Controls.Count;

        // ---------- TÙY CHỈNH (giao diện chữ)
        H(UI.S("CẤP ĐỘ HƯỚNG DẪN", "GUIDE LEVEL"), L, 14);
        string[] subs = UI.En
            ? new[] { "Short, says which building trains each unit", "Age 3 & 4 units and key upgrades", "Adds Age 2 and counters" }
            : new[] { "Ít chữ, ghi rõ nhà ra quân", "Quân đời 3, đời 4 và các nâng cấp chính", "Thêm đời 2 và cách khắc chế" };
        for (int i = 0; i < 3; i++) {
            int k = i;
            levels[i] = Add(new Choice(Cfg.LevelName[i], subs[i]) { Bounds = new Rectangle(L + i * 146, 36, 138, 70) });
            levels[i].Click += delegate { cfg.Level = k; Sync(); };
        }

        H(UI.S("CHỮ", "TEXT"), L, 122);
        T("Font", L, 146); cbFont = Add(new DarkCombo(178) { Location = new Point(L + 44, 142) });
        T(UI.S("Cỡ", "Size"), L + 228, 146); cbSize = Add(new DarkCombo(98) { Location = new Point(L + 264, 142) });
        T(UI.S("Rộng", "Width"), L + 222, 182); cbWidth = Add(new DarkCombo(98) { Location = new Point(L + 264, 178) });
        tBold = Add(new Toggle(UI.S("Chữ đậm", "Bold")) { Bounds = new Rectangle(L, 180, 110, 26) });
        tOutline = Add(new Toggle(UI.S("Viền đen", "Outline")) { Bounds = new Rectangle(L + 112, 180, 110, 26) });

        H(UI.S("MÀU CHỮ", "COLORS"), L, 222);
        cbPalette = Add(new DarkCombo(150) { Location = new Point(L + 212, 216) });
        string[] sl = UI.En ? new[] { "Civ name", "Traits", "Headings", "Units", "Text" } : new[] { "Tên dân", "Đặc điểm", "Tiêu đề", "Quân", "Chữ thường" };
        for (int i = 0; i < 5; i++) sw[i] = Add(new Swatch(sl[i]) { Location = new Point(L + i * 86, 246) });

        H(UI.S("HIỂN THỊ", "DISPLAY"), L, 312);
        T(UI.S("Vị trí", "Corner"), L, 336); cbCorner = Add(new DarkCombo(130) { Location = new Point(L + 56, 332) });
        T(UI.S("Tự ẩn", "Auto-hide"), L + 196, 336); cbHide = Add(new DarkCombo(150) { Location = new Point(L + 262, 332) });
        tTraits = Add(new Toggle(UI.S("Đặc điểm dân", "Civ traits")) { Bounds = new Rectangle(L, 370, 140, 26) });
        tUpg = Add(new Toggle(UI.S("Dòng nâng cấp", "Upgrade lines")) { Bounds = new Rectangle(L + 146, 370, 150, 26) });
        tF4 = Add(new Toggle(UI.S("Tự bật F4", "Auto F4")) { Bounds = new Rectangle(L, 400, 140, 26) });
        tF11 = Add(new Toggle(UI.S("Tự bật F11", "Auto F11")) { Bounds = new Rectangle(L + 146, 400, 150, 26) });
        Add(new Label { Bounds = new Rectangle(L, 440, 430, 40), Font = Theme.F(9f), ForeColor = Theme.Muted, BackColor = Color.Transparent,
            Text = UI.S("Các tính năng trong trận (đồng hồ, đối thủ, phím tắt...) ở tab TÍNH NĂNG.\r\nLưu khi game đang mở thì mod tự áp dụng sau khoảng 1 giây.",
                        "In-match features (clock, enemies, hotkeys...) are on the FEATURES tab.\r\nSaving while the game runs applies within about 1 second.") });
        for (int i = mark; i < Controls.Count; i++) look.Add(Controls[i]);
        mark = Controls.Count;

        // ---------- TÍNH NĂNG
        H(UI.S("TÍNH NĂNG TRONG TRẬN", "IN-MATCH FEATURES"), L, 14);
        tOnlyAge = Add(new Toggle(UI.S("Chỉ hiện đời hiện tại", "Show only the current age")) { Bounds = new Rectangle(L, 36, 420, 26) });
        Sub(UI.S("Đang Đời 3 thì chỉ hiện mục Đời 3; chưa tới thì hiện mục sắp tới", "In Age 3 only the Age 3 section shows; before that, the next one"), L + 42, 60);
        tClock = Add(new Toggle(UI.S("Đồng hồ trận + nhắc mốc lên đời", "Match clock + age-up reminder")) { Bounds = new Rectangle(L, 86, 420, 26) });
        string a = UI.S("Đời ", "Age ");
        T(a + "2", L + 42, 116); cbA2 = Add(new DarkCombo(64) { Location = new Point(L + 92, 112) });
        T(a + "3", L + 166, 116); cbA3 = Add(new DarkCombo(64) { Location = new Point(L + 216, 112) });
        T(a + "4", L + 290, 116); cbA4 = Add(new DarkCombo(64) { Location = new Point(L + 340, 112) });
        T(UI.S("phút", "min"), L + 410, 116);
        tHideDone = Add(new Toggle(UI.S("Ẩn nâng cấp đã làm", "Hide researched upgrades")) { Bounds = new Rectangle(L, 152, 420, 26) });
        Sub(UI.S("Nâng cấp đã nghiên cứu xong thì tự biến mất khỏi danh sách", "Upgrades you already researched drop off the list"), L + 42, 176);
        tEnemy = Add(new Toggle(UI.S("Thông tin đối thủ", "Enemy info")) { Bounds = new Rectangle(L, 200, 420, 26) });
        Sub(UI.S("Dân tộc của đối thủ và cách đánh với họ", "Your enemies' civilizations and how to beat them"), L + 42, 224);
        tMap = Add(new Toggle(UI.S("Mẹo bản đồ nước", "Water-map tips")) { Bounds = new Rectangle(L, 248, 420, 26) });
        Sub(UI.S("Hiện mục 'Bản đồ nước' khi chơi bản đồ đảo, ven biển...", "Shows the 'Water map' section on island, coastal... maps"), L + 42, 272);

        H(UI.S("NGÔN NGỮ CỦA TIPS", "TIPS LANGUAGE"), L, 310);
        cbLang = Add(new DarkCombo(160) { Location = new Point(L + 200, 304) });

        H(UI.S("PHÍM TẮT TRONG TRẬN", "IN-MATCH HOTKEYS"), L, 346);
        string[] kl = UI.En ? new[] { "Back to my civ", "Show / hide", "Other civs", "Move corner" } : new[] { "Về dân mình", "Ẩn / hiện", "Dân khác", "Đổi góc" };
        int[] order = { 1, 3, 2, 0 };   // hiển thị: Ẩn/hiện, Đổi góc / Dân khác, Về dân mình
        for (int j = 0; j < 4; j++) {
            int i = order[j], x = L + (j % 2) * 216, y = 370 + (j / 2) * 36;
            T(kl[i], x, y + 4);
            cbKey[i] = Add(new DarkCombo(76) { Location = new Point(x + 118, y) });
        }
        Add(new Label { Bounds = new Rectangle(L, 446, 440, 40), Font = Theme.F(9f), ForeColor = Theme.Muted, BackColor = Color.Transparent,
            Text = UI.S("Shift + Đổi góc = đổi cấp độ · Shift + Dân khác = lùi lại.\r\nF3, F4, F5, F10, F11 game đã dùng nên không có trong danh sách.",
                        "Shift + Move corner = change level · Shift + Other civs = go back.\r\nF3, F4, F5, F10, F11 are used by the game, so they are not offered.") });
        for (int i = mark; i < Controls.Count; i++) feat.Add(Controls[i]);

        // ---------- cột phải: xem trước (chung)
        int R = 484;
        H(UI.S("XEM TRƯỚC", "PREVIEW"), R, 14);
        cbCiv = Add(new DarkCombo(190) { Location = new Point(R + 198, 8) });
        preview = Add(new PreviewBox { Bounds = new Rectangle(R, 40, 388, 322), Cfg = cfg });
        btnSave = Add(new FlatBtn(UI.S("LƯU CÀI ĐẶT", "SAVE SETTINGS"), true) { Bounds = new Rectangle(R, 374, 240, 46) });
        btnSave.Font = Theme.F(11f, FontStyle.Bold);
        btnSave.Click += delegate { Save(); };
        var btnReset = Add(new FlatBtn(UI.S("Mặc định", "Defaults"), false) { Bounds = new Rectangle(R + 252, 374, 136, 46) });
        btnReset.Click += delegate {
            var lv = cfg.Level; var lg = cfg.Lang; cfg = new Cfg(); cfg.Level = lv; cfg.Lang = lg; preview.Cfg = cfg; Fill();
            msg.ForeColor = Theme.Muted; msg.Text = UI.S("Đã đặt lại mặc định (chưa lưu).", "Defaults restored (not saved yet).");
        };
        msg = Add(new Label { Bounds = new Rectangle(R, 426, 388, 40), Font = Theme.F(9.5f), ForeColor = Theme.Muted, BackColor = Color.Transparent });
        Add(new Label { Bounds = new Rectangle(R, 470, 388, 44), Font = Theme.F(8.5f), ForeColor = Theme.Muted, BackColor = Color.Transparent,
            Text = UI.S("Xem trước giả lập trong trận: phút 12:31, Đời 3, bản đồ nước, đối thủ Persian, đã nâng Chặt gỗ 2 và Bánh xe.",
                        "Preview simulates a match: 12:31, Age 3, water map, a Persian enemy, Artisanship and Wheel researched.") });

        // nạp danh sách
        var fams = new List<string>();
        var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in FontFamily.Families) installed.Add(f.Name);
        foreach (var f in Recommended) if (installed.Contains(f)) fams.Add(f);
        foreach (var f in FontFamily.Families) if (!fams.Contains(f.Name) && !f.Name.StartsWith("@")) fams.Add(f.Name);
        cbFont.Items.AddRange(fams.ToArray());
        cbSize.Items.Add(UI.S("Tự động", "Auto")); for (int s = 9; s <= 24; s++) cbSize.Items.Add(s + " px");
        cbWidth.Items.AddRange(UI.En ? new object[] { "Narrow", "Medium", "Wide" } : new object[] { "Hẹp", "Vừa", "Rộng" });
        cbCorner.Items.AddRange(UI.En ? new object[] { "Top right", "Top left", "Bottom right", "Bottom left" } : new object[] { "Trên phải", "Trên trái", "Dưới phải", "Dưới trái" });
        cbHide.Items.Add(UI.S("Không tự ẩn", "Never")); for (int i = 1; i < HideMin.Length; i++) cbHide.Items.Add(UI.S("Sau " + HideMin[i] + " phút", "After " + HideMin[i] + " min"));
        cbPalette.Items.AddRange(Cfg.PaletteName); cbPalette.Items.Add(UI.S("Tùy chọn", "Custom"));
        foreach (var cb in new[] { cbA2, cbA3, cbA4 }) foreach (var m in AgeMins) cb.Items.Add(m == 0 ? UI.S("tắt", "off") : m.ToString());
        cbLang.Items.AddRange(new object[] { "Tiếng Việt", "English" });
        foreach (var cb in cbKey) foreach (var k in Cfg.KeyOpts) cb.Items.Add("F" + k);

        EventHandler ch = delegate { if (!loading) Read(); };
        foreach (var c in new ComboBox[] { cbFont, cbSize, cbCorner, cbHide, cbWidth, cbA2, cbA3, cbA4, cbLang }) c.SelectedIndexChanged += ch;
        foreach (var c in cbKey) c.SelectedIndexChanged += ch;
        foreach (var t in new[] { tBold, tOutline, tTraits, tUpg, tF4, tF11, tOnlyAge, tClock, tHideDone, tEnemy, tMap }) t.Changed += ch;
        foreach (var s in sw) s.Changed += delegate { if (!loading) { Read(); loading = true; cbPalette.SelectedIndex = PalIndex(); loading = false; } };
        cbPalette.SelectedIndexChanged += delegate {
            if (loading || cbPalette.SelectedIndex >= Cfg.PaletteName.Length) return;
            cfg.ApplyPalette(cbPalette.SelectedIndex); Fill();
        };
        cbCiv.SelectedIndexChanged += delegate { UpdatePreview(); };
        SetMode(0);
    }

    public void SetMode(int m)
    {
        foreach (var c in look) c.Visible = m == 0;
        foreach (var c in feat) c.Visible = m == 1;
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
        docs.Clear();
        loading = true;
        int keep = cbCiv.SelectedIndex;
        cbCiv.Items.Clear();
        foreach (var c in Doc(Cfg.LevelFile(cfg.Lang, 1))) cbCiv.Items.Add(c.Title);
        if (keep >= 0 && keep < cbCiv.Items.Count) cbCiv.SelectedIndex = keep;
        else if (cbCiv.Items.Count > 0) cbCiv.SelectedIndex = 0;
        loading = false;
        Fill();
        bool ok = Mod.IsGameDir(dir);
        btnSave.Enabled = ok; btnSave.Invalidate();
        msg.ForeColor = ok ? Theme.Muted : Theme.Red;
        msg.Text = ok ? "" : UI.S("Chưa có thư mục game. Hãy chọn ở tab CÀI MOD trước.", "No game folder yet. Pick it on the INSTALL tab first.");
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
        tOnlyAge.On = cfg.OnlyAge != 0; tClock.On = cfg.Clock != 0; tHideDone.On = cfg.HideDone != 0; tEnemy.On = cfg.EnemyInfo != 0; tMap.On = cfg.MapTips != 0;
        cbA2.SelectedIndex = Nearest(AgeMins, cfg.Age2); cbA3.SelectedIndex = Nearest(AgeMins, cfg.Age3); cbA4.SelectedIndex = Nearest(AgeMins, cfg.Age4);
        cbLang.SelectedIndex = cfg.Lang;
        foreach (var c in new Control[] { cbA2, cbA3, cbA4 }) c.Enabled = cfg.Clock != 0;
        int[] keys = { cfg.KeyHome, cfg.KeyToggle, cfg.KeyCiv, cfg.KeyCorner };
        for (int i = 0; i < 4; i++) cbKey[i].SelectedIndex = Math.Max(0, Array.IndexOf(Cfg.KeyOpts, keys[i]));
        loading = false;
        Sync();
    }

    void Read()
    {
        cfg.FontName = (string)cbFont.SelectedItem ?? "Arial";
        cfg.Font = cbSize.SelectedIndex <= 0 ? 0 : cbSize.SelectedIndex + 8;
        cfg.Width = Widths[Math.Max(0, cbWidth.SelectedIndex)];
        cfg.Corner = CornerOf[Math.Max(0, cbCorner.SelectedIndex)];
        cfg.AutoHide = HideMin[Math.Max(0, cbHide.SelectedIndex)];
        cfg.Bold = tBold.On ? 1 : 0; cfg.Outline = tOutline.On ? 1 : 0; cfg.ShowTraits = tTraits.On ? 1 : 0; cfg.ShowUpg = tUpg.On ? 1 : 0;
        cfg.AutoF4 = tF4.On ? 1 : 0; cfg.AutoF11 = tF11.On ? 1 : 0;
        cfg.CTitle = sw[0].Color; cfg.CTrait = sw[1].Color; cfg.CHead = sw[2].Color; cfg.CUnit = sw[3].Color; cfg.CText = sw[4].Color;
        cfg.OnlyAge = tOnlyAge.On ? 1 : 0; cfg.Clock = tClock.On ? 1 : 0; cfg.HideDone = tHideDone.On ? 1 : 0;
        cfg.EnemyInfo = tEnemy.On ? 1 : 0; cfg.MapTips = tMap.On ? 1 : 0;
        cfg.Age2 = AgeMins[Math.Max(0, cbA2.SelectedIndex)]; cfg.Age3 = AgeMins[Math.Max(0, cbA3.SelectedIndex)]; cfg.Age4 = AgeMins[Math.Max(0, cbA4.SelectedIndex)];
        cfg.Lang = Math.Max(0, cbLang.SelectedIndex);
        cfg.KeyHome = Cfg.KeyOpts[Math.Max(0, cbKey[0].SelectedIndex)]; cfg.KeyToggle = Cfg.KeyOpts[Math.Max(0, cbKey[1].SelectedIndex)];
        cfg.KeyCiv = Cfg.KeyOpts[Math.Max(0, cbKey[2].SelectedIndex)]; cfg.KeyCorner = Cfg.KeyOpts[Math.Max(0, cbKey[3].SelectedIndex)];
        foreach (var c in new Control[] { cbA2, cbA3, cbA4 }) c.Enabled = tClock.On;
        Sync();
    }

    void Sync()
    {
        for (int i = 0; i < 3; i++) { levels[i].Selected = cfg.Level == i; levels[i].Invalidate(); }
        UpdatePreview();
    }

    void UpdatePreview()
    {
        var doc = Doc(Cfg.LevelFile(cfg.Lang, cfg.Level));
        var basic = Doc(Cfg.LevelFile(cfg.Lang, 1));
        TipsCiv civ = null;
        if (cbCiv.SelectedIndex >= 0 && cbCiv.SelectedIndex < basic.Count) {
            int id = basic[cbCiv.SelectedIndex].Id;
            foreach (var c in doc) if (c.Id == id) civ = c;
        }
        if (civ == null && doc.Count > 0) civ = doc[0];
        preview.Civ = civ; preview.Foes = Doc(Cfg.FoeFile(cfg.Lang)); preview.Cfg = cfg; preview.Invalidate();
    }

    void Save()
    {
        string d = gameDir();
        try {
            if (!Mod.IsGameDir(d)) throw new Exception(UI.S("Chưa có thư mục game.", "No game folder."));
            Read();
            var ks = new HashSet<int> { cfg.KeyHome, cfg.KeyToggle, cfg.KeyCiv, cfg.KeyCorner };
            if (ks.Count < 4) throw new Exception(UI.S("Mỗi phím tắt phải là một phím khác nhau (tab TÍNH NĂNG).", "Each hotkey must be a different key (FEATURES tab)."));
            cfg.Save(d);
            msg.ForeColor = Theme.Green;
            msg.Text = Mod.GameRunning()
                ? UI.S("Đã lưu. Game đang mở: mod sẽ tự áp dụng trong khoảng 1 giây.", "Saved. The game is running: the mod applies it within about 1 second.")
                : (Mod.IsInstalled(d) ? UI.S("Đã lưu. Áp dụng khi bạn mở game.", "Saved. Applies when you start the game.")
                                      : UI.S("Đã lưu. Hãy cài mod ở tab CÀI MOD để dùng.", "Saved. Install the mod on the INSTALL tab to use it."));
        } catch (Exception ex) {
            msg.ForeColor = Theme.Red; msg.Text = UI.S("Lỗi: ", "Error: ") + ex.Message;
        }
    }
}
