// Tab TÙY CHỈNH của bộ cài: đọc/ghi aoe_tips.ini, xem trước tips trực tiếp.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Text;
using System.Windows.Forms;

// ---------------------------------------------------------------- cấu hình (aoe_tips.ini)
class Cfg
{
    public int Corner = 1, Font = 0, Bold = 0, Outline = 1, Level = 1, Visible = 1, Width = 36,
               MarginX = 8, MarginY = 0, AutoHide = 0, ShowTraits = 1, ShowUpg = 1, AutoF4 = 1, AutoF11 = 1;
    public string FontName = "Arial";
    public Color CTitle = Color.FromArgb(255, 220, 80), CTrait = Color.FromArgb(120, 210, 255),
                 CHead = Color.FromArgb(255, 220, 80), CUnit = Color.FromArgb(120, 255, 120), CText = Color.White;

    public static readonly string[] LevelName = { "Người mới", "Cơ bản", "Nâng cao" };
    public static readonly string[] LevelFile = { "aoe_tips_nguoimoi.txt", "aoe_tips.txt", "aoe_tips_nangcao.txt" };

    static Color Hex(string v, Color def)
    {
        v = v.Trim().TrimStart('#');
        int x;
        if (v.Length != 6 || !int.TryParse(v, System.Globalization.NumberStyles.HexNumber, null, out x)) return def;
        return Color.FromArgb((x >> 16) & 255, (x >> 8) & 255, x & 255);
    }
    static string Hex(Color c) { return c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }
    static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }

    public static Cfg Load(string gameDir)
    {
        var c = new Cfg();
        string p = Path.Combine(gameDir ?? "", "aoe_tips.ini");
        if (string.IsNullOrEmpty(gameDir) || !File.Exists(p)) return c;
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
            }
        }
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
        File.WriteAllText(Path.Combine(gameDir, "aoe_tips.ini"), sb.ToString(), new UTF8Encoding(false));
    }

    public Cfg Clone() { return (Cfg)MemberwiseClone(); }

    // bảng màu dựng sẵn: tiêu đề, đặc điểm, mục, quân, chữ thường
    public static readonly string[] PaletteName = { "Mặc định", "Trắng gọn", "Vàng cổ điển", "Tương phản cao", "Dịu mắt" };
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

// ---------------------------------------------------------------- xem trước
class PreviewBox : Control
{
    public Cfg Cfg; public TipsCiv Civ;
    public PreviewBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    struct Ln { public string T; public Color C; public bool B; }

    List<Ln> Lines()
    {
        var L = new List<Ln>();
        if (Civ == null) { L.Add(new Ln { T = "(không đọc được nội dung tips)", C = Color.Silver }); return L; }
        bool bold = Cfg.Bold != 0;
        L.Add(new Ln { T = Civ.Title, C = Cfg.CTitle, B = true });
        if (Cfg.ShowTraits != 0) foreach (var t in Civ.General) L.Add(new Ln { T = t, C = Cfg.CTrait, B = bold });
        foreach (var s in Civ.Subs) {
            L.Add(new Ln { T = s.Key, C = Cfg.CHead, B = true });
            foreach (var t in s.Value) {
                if (Cfg.ShowUpg == 0 && t.StartsWith("Nâng cấp")) continue;
                if (t.StartsWith("!")) L.Add(new Ln { T = t.Substring(1), C = Cfg.CUnit, B = true });
                else L.Add(new Ln { T = t, C = Cfg.CText, B = bold });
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
                TextRenderer.DrawText(g, "thu nhỏ " + (int)(scale * 100) + "% để vừa khung", Theme.F(8f), new Point(8, bottom ? 6 : stripH + 4), Color.FromArgb(220, 255, 255, 255));
        }
        fN.Dispose(); fB.Dispose();
        using (var p = new Pen(Theme.Line)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
    }
}

// ---------------------------------------------------------------- trang TÙY CHỈNH
class SettingsPage : Panel
{
    readonly Func<string> gameDir;
    readonly Func<int, string> tipsText;     // nội dung tips theo cấp độ
    Cfg cfg = new Cfg();
    bool loading;
    Choice[] levels = new Choice[3];
    DarkCombo cbFont, cbSize, cbCorner, cbHide, cbWidth, cbPalette, cbCiv;
    Toggle tBold, tOutline, tTraits, tUpg, tF4, tF11;
    Swatch[] sw = new Swatch[5];
    PreviewBox preview;
    Label msg;
    FlatBtn btnSave;
    List<TipsCiv>[] docs = new List<TipsCiv>[3];

    static readonly string[] Recommended = { "Arial", "Tahoma", "Segoe UI", "Verdana", "Calibri", "Times New Roman", "Trebuchet MS", "Cambria", "Georgia", "Consolas" };
    static readonly int[] HideMin = { 0, 5, 10, 15, 20, 30 };
    static readonly int[] Widths = { 28, 36, 46 };
    static readonly int[] CornerOf = { 1, 0, 3, 2 }; // Trên phải, Trên trái, Dưới phải, Dưới trái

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

    public SettingsPage(Func<string> gameDir, Func<int, string> tipsText)
    {
        this.gameDir = gameDir; this.tipsText = tipsText;
        BackColor = Theme.Bg;
        int L = 28;

        H("CẤP ĐỘ HƯỚNG DẪN", L, 14);
        string[] subs = { "Ít chữ, ghi rõ nhà ra quân", "Quân đời 3, đời 4 và các nâng cấp chính", "Thêm đời 2 và cách khắc chế" };
        for (int i = 0; i < 3; i++) {
            int k = i;
            levels[i] = new Choice(Cfg.LevelName[i], subs[i]) { Bounds = new Rectangle(L + i * 146, 36, 138, 70) };
            levels[i].Click += delegate { cfg.Level = k; Sync(); };
            Controls.Add(levels[i]);
        }

        H("CHỮ", L, 122);
        T("Font", L, 146); cbFont = new DarkCombo(178) { Location = new Point(L + 44, 142) }; Controls.Add(cbFont);
        T("Cỡ", L + 236, 146); cbSize = new DarkCombo(98) { Location = new Point(L + 264, 142) }; Controls.Add(cbSize);
        T("Rộng", L + 228, 182); cbWidth = new DarkCombo(98) { Location = new Point(L + 264, 178) }; Controls.Add(cbWidth);
        tBold = new Toggle("Chữ đậm") { Bounds = new Rectangle(L, 180, 110, 26) }; Controls.Add(tBold);
        tOutline = new Toggle("Viền đen") { Bounds = new Rectangle(L + 112, 180, 110, 26) }; Controls.Add(tOutline);

        H("MÀU CHỮ", L, 222);
        cbPalette = new DarkCombo(150) { Location = new Point(L + 212, 216) }; Controls.Add(cbPalette);
        string[] sl = { "Tên dân", "Đặc điểm", "Tiêu đề", "Quân", "Chữ thường" };
        for (int i = 0; i < 5; i++) { sw[i] = new Swatch(sl[i]) { Location = new Point(L + i * 86, 246) }; Controls.Add(sw[i]); }

        H("HIỂN THỊ", L, 312);
        T("Vị trí", L, 336); cbCorner = new DarkCombo(130) { Location = new Point(L + 56, 332) }; Controls.Add(cbCorner);
        T("Tự ẩn", L + 200, 336); cbHide = new DarkCombo(150) { Location = new Point(L + 248, 332) }; Controls.Add(cbHide);
        tTraits = new Toggle("Đặc điểm dân") { Bounds = new Rectangle(L, 370, 140, 26) }; Controls.Add(tTraits);
        tUpg = new Toggle("Dòng nâng cấp") { Bounds = new Rectangle(L + 146, 370, 150, 26) }; Controls.Add(tUpg);
        tF4 = new Toggle("Tự bật F4") { Bounds = new Rectangle(L, 400, 140, 26) }; Controls.Add(tF4);
        tF11 = new Toggle("Tự bật F11") { Bounds = new Rectangle(L + 146, 400, 150, 26) }; Controls.Add(tF11);

        // cột phải: xem trước
        int R = 484;
        H("XEM TRƯỚC", R, 14);
        cbCiv = new DarkCombo(190) { Location = new Point(R + 198, 8) }; Controls.Add(cbCiv);
        preview = new PreviewBox { Bounds = new Rectangle(R, 40, 388, 322), Cfg = cfg };
        Controls.Add(preview);
        btnSave = new FlatBtn("LƯU CÀI ĐẶT", true) { Bounds = new Rectangle(R, 376, 240, 48) };
        btnSave.Font = Theme.F(11f, FontStyle.Bold);
        btnSave.Click += delegate { Save(); };
        Controls.Add(btnSave);
        var btnReset = new FlatBtn("Mặc định", false) { Bounds = new Rectangle(R + 252, 376, 136, 48) };
        btnReset.Click += delegate { var lv = cfg.Level; cfg = new Cfg(); cfg.Level = lv; preview.Cfg = cfg; Fill(); msg.ForeColor = Theme.Muted; msg.Text = "Đã đặt lại mặc định (chưa lưu)."; };
        Controls.Add(btnReset);
        msg = new Label { Bounds = new Rectangle(R, 430, 388, 46), Font = Theme.F(9.5f), ForeColor = Theme.Muted, BackColor = Color.Transparent };
        Controls.Add(msg);
        var note = new Label { Bounds = new Rectangle(L, 440, 430, 40), Font = Theme.F(9f), ForeColor = Theme.Muted, BackColor = Color.Transparent,
            Text = "Trong trận: Shift+F9 đổi nhanh cấp độ, F9 đổi góc.\r\nLưu khi game đang mở thì mod tự áp dụng sau khoảng 1 giây." };
        Controls.Add(note);

        // nạp danh sách
        var fams = new List<string>();
        var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in FontFamily.Families) installed.Add(f.Name);
        foreach (var f in Recommended) if (installed.Contains(f)) fams.Add(f);
        foreach (var f in FontFamily.Families) if (!fams.Contains(f.Name) && !f.Name.StartsWith("@")) fams.Add(f.Name);
        cbFont.Items.AddRange(fams.ToArray());
        cbSize.Items.Add("Tự động"); for (int s = 9; s <= 24; s++) cbSize.Items.Add(s + " px");
        cbWidth.Items.AddRange(new object[] { "Hẹp", "Vừa", "Rộng" });
        cbCorner.Items.AddRange(new object[] { "Trên phải", "Trên trái", "Dưới phải", "Dưới trái" });
        cbHide.Items.Add("Không tự ẩn"); for (int i = 1; i < HideMin.Length; i++) cbHide.Items.Add("Sau " + HideMin[i] + " phút");
        cbPalette.Items.AddRange(Cfg.PaletteName); cbPalette.Items.Add("Tùy chọn");

        EventHandler ch = delegate { if (!loading) Read(); };
        foreach (var c in new ComboBox[] { cbFont, cbSize, cbCorner, cbHide, cbWidth }) c.SelectedIndexChanged += ch;
        foreach (var t in new[] { tBold, tOutline, tTraits, tUpg, tF4, tF11 }) t.Changed += ch;
        foreach (var s in sw) s.Changed += delegate { if (!loading) { Read(); loading = true; cbPalette.SelectedIndex = PalIndex(); loading = false; } };
        cbPalette.SelectedIndexChanged += delegate {
            if (loading || cbPalette.SelectedIndex >= Cfg.PaletteName.Length) return;
            cfg.ApplyPalette(cbPalette.SelectedIndex); Fill();
        };
        cbCiv.SelectedIndexChanged += delegate { UpdatePreview(); };
    }

    int PalIndex() { int m = cfg.MatchPalette(); return m < 0 ? Cfg.PaletteName.Length : m; }

    // nạp lại từ thư mục game (gọi khi đổi thư mục / mở tab)
    public void Reload()
    {
        cfg = Cfg.Load(gameDir());
        preview.Cfg = cfg;
        for (int i = 0; i < 3; i++) { try { docs[i] = TipsDoc.Parse(tipsText(i)); } catch { docs[i] = new List<TipsCiv>(); } }
        loading = true;
        object keep = cbCiv.SelectedItem;
        cbCiv.Items.Clear();
        foreach (var c in docs[1]) cbCiv.Items.Add(c.Title);
        if (keep != null && cbCiv.Items.Contains(keep)) cbCiv.SelectedItem = keep;
        else if (cbCiv.Items.Count > 0) cbCiv.SelectedIndex = 0;
        loading = false;
        Fill();
        bool ok = Mod.IsGameDir(gameDir());
        btnSave.Enabled = ok; btnSave.Invalidate();
        msg.ForeColor = ok ? Theme.Muted : Theme.Red;
        msg.Text = ok ? "" : "Chưa có thư mục game. Hãy chọn ở tab CÀI MOD trước.";
    }

    void Fill()
    {
        loading = true;
        int fi = cbFont.Items.IndexOf(cfg.FontName);
        if (fi < 0) { cbFont.Items.Insert(0, cfg.FontName); fi = 0; }
        cbFont.SelectedIndex = fi;
        cbSize.SelectedIndex = cfg.Font >= 9 && cfg.Font <= 24 ? cfg.Font - 8 : 0;
        int wi = 1; for (int i = 0; i < Widths.Length; i++) if (Math.Abs(Widths[i] - cfg.Width) < Math.Abs(Widths[wi] - cfg.Width)) wi = i;
        cbWidth.SelectedIndex = wi;
        cbCorner.SelectedIndex = Array.IndexOf(CornerOf, cfg.Corner & 3);
        int hi = 0; for (int i = 0; i < HideMin.Length; i++) if (HideMin[i] == cfg.AutoHide) hi = i;
        cbHide.SelectedIndex = hi;
        tBold.On = cfg.Bold != 0; tOutline.On = cfg.Outline != 0; tTraits.On = cfg.ShowTraits != 0; tUpg.On = cfg.ShowUpg != 0;
        tF4.On = cfg.AutoF4 != 0; tF11.On = cfg.AutoF11 != 0;
        sw[0].Color = cfg.CTitle; sw[1].Color = cfg.CTrait; sw[2].Color = cfg.CHead; sw[3].Color = cfg.CUnit; sw[4].Color = cfg.CText;
        cbPalette.SelectedIndex = PalIndex();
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
        Sync();
    }

    void Sync()
    {
        for (int i = 0; i < 3; i++) { levels[i].Selected = cfg.Level == i; levels[i].Invalidate(); }
        UpdatePreview();
    }

    void UpdatePreview()
    {
        var doc = docs[cfg.Level] ?? new List<TipsCiv>();
        TipsCiv civ = null;
        if (cbCiv.SelectedIndex >= 0 && docs[1] != null && cbCiv.SelectedIndex < docs[1].Count) {
            int id = docs[1][cbCiv.SelectedIndex].Id;
            foreach (var c in doc) if (c.Id == id) civ = c;
        }
        if (civ == null && doc.Count > 0) civ = doc[0];
        preview.Civ = civ; preview.Cfg = cfg; preview.Invalidate();
    }

    void Save()
    {
        string d = gameDir();
        try {
            if (!Mod.IsGameDir(d)) throw new Exception("Chưa có thư mục game.");
            Read();
            cfg.Save(d);
            msg.ForeColor = Theme.Green;
            msg.Text = Mod.GameRunning()
                ? "Đã lưu. Game đang mở: mod sẽ tự áp dụng trong khoảng 1 giây."
                : (Mod.IsInstalled(d) ? "Đã lưu. Áp dụng khi bạn mở game." : "Đã lưu. Hãy cài mod ở tab CÀI MOD để dùng.");
        } catch (Exception ex) {
            msg.ForeColor = Theme.Red; msg.Text = "Lỗi: " + ex.Message;
        }
    }
}
