// Bộ điều khiển tự vẽ theo kiểu Windows 11 (Fluent): màu sáng/tối và màu nhấn lấy theo Windows.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

static class Theme
{
    public static bool Dark = true;
    public static Color Bg, NavHover, NavSel, Card, CardHover, CardBorder, Ctrl, CtrlHover, CtrlFocus, CtrlBorder, Flyout,
        Text, Text2, Text3, Accent, AccentHover, AccentPress, OnAccent, AccentOff, AccentOffText,
        Success, Error, Caution, InfoBg, SuccessBg, ErrorBg, CautionBg;
    static string famText = "Segoe UI", famSemi = "Segoe UI Semibold", famDisplay = "Segoe UI Semibold", famIcon = "Segoe MDL2 Assets";
    static bool semiIsBold;
    static readonly Dictionary<string, Font> cache = new Dictionary<string, Font>();

    static Color H(int rgb) { return Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
    public static Color Mix(Color a, Color b, float t)   // t = phần của a
    {
        return Color.FromArgb((int)(a.R * t + b.R * (1 - t)), (int)(a.G * t + b.G * (1 - t)), (int)(a.B * t + b.B * (1 - t)));
    }

    // mode: null = theo Windows, "dark" hoặc "light"
    public static void Init(string mode)
    {
        if (mode == null) {
            Dark = true;
            try {
                object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", null);
                if (v is int) Dark = (int)v == 0;
            } catch { }
        } else Dark = mode == "dark";

        Color accDark = H(0x4CC2FF), accLight = H(0x005FB8);
        try {   // AccentPalette: 8 màu RGBA từ sáng nhất tới tối nhất; nền tối dùng Light2, nền sáng dùng Dark1
            var pal = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent", "AccentPalette", null) as byte[];
            if (pal != null && pal.Length >= 32) {
                accDark = Color.FromArgb(pal[4], pal[5], pal[6]);
                accLight = Color.FromArgb(pal[16], pal[17], pal[18]);
            }
        } catch { }

        if (Dark) {
            Bg = H(0x202020); NavHover = H(0x2A2A2A); NavSel = H(0x2D2D2D);
            Card = H(0x2B2B2B); CardHover = H(0x323232); CardBorder = H(0x1D1D1D);
            Ctrl = H(0x373737); CtrlHover = H(0x3C3C3C); CtrlFocus = H(0x1F1F1F); CtrlBorder = H(0x444444); Flyout = H(0x2C2C2C);
            Text = H(0xFFFFFF); Text2 = H(0xC8C8C8); Text3 = H(0x9A9A9A);
            Accent = accDark; OnAccent = H(0x000000); AccentOff = H(0x434343); AccentOffText = H(0xA0A0A0);
            Success = H(0x6CCB5F); Error = H(0xFF99A4); Caution = H(0xFCE100);
            InfoBg = H(0x2B2B2B); SuccessBg = H(0x393D1B); ErrorBg = H(0x442726); CautionBg = H(0x433519);
        } else {
            Bg = H(0xF3F3F3); NavHover = H(0xEAEAEA); NavSel = H(0xE6E6E6);
            Card = H(0xFBFBFB); CardHover = H(0xF6F6F6); CardBorder = H(0xE5E5E5);
            Ctrl = H(0xFEFEFE); CtrlHover = H(0xF9F9F9); CtrlFocus = H(0xFFFFFF); CtrlBorder = H(0xD4D4D4); Flyout = H(0xF9F9F9);
            Text = H(0x1B1B1B); Text2 = H(0x5F5F5F); Text3 = H(0x8A8A8A);
            Accent = accLight; OnAccent = H(0xFFFFFF); AccentOff = H(0xC5C5C5); AccentOffText = H(0xFFFFFF);
            Success = H(0x0F7B0F); Error = H(0xC42B1C); Caution = H(0x9D5D00);
            InfoBg = H(0xF6F6F6); SuccessBg = H(0xDFF6DD); ErrorBg = H(0xFDE7E9); CautionBg = H(0xFFF4CE);
        }
        AccentHover = Mix(Accent, Bg, 0.9f); AccentPress = Mix(Accent, Bg, 0.8f);

        var have = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try { using (var fc = new InstalledFontCollection()) foreach (var f in fc.Families) have.Add(f.Name); } catch { }
        if (have.Contains("Segoe UI Variable Text")) famText = "Segoe UI Variable Text";
        if (have.Contains("Segoe UI Variable Text Semibold")) famSemi = "Segoe UI Variable Text Semibold";
        else if (!have.Contains("Segoe UI Semibold")) { famSemi = "Segoe UI"; semiIsBold = true; }
        famDisplay = have.Contains("Segoe UI Variable Display Semib") ? "Segoe UI Variable Display Semib" : famSemi;
        if (have.Contains("Segoe Fluent Icons")) famIcon = "Segoe Fluent Icons";
    }

    static Font Get(string fam, float size, FontStyle st)
    {
        string k = fam + "|" + size + "|" + (int)st;
        Font f;
        if (!cache.TryGetValue(k, out f)) {
            try { f = new Font(fam, size, st); } catch { f = new Font("Segoe UI", size, st); }
            cache[k] = f;
        }
        return f;
    }
    public static Font F(float size, bool semi = false)
    {
        return semi ? Get(famSemi, size, semiIsBold ? FontStyle.Bold : FontStyle.Regular) : Get(famText, size, FontStyle.Regular);
    }
    public static Font Display(float size) { return Get(famDisplay, size, semiIsBold && famDisplay == famSemi ? FontStyle.Bold : FontStyle.Regular); }
    public static Font Icon(float size) { return Get(famIcon, size, FontStyle.Regular); }

    public static GraphicsPath Round(RectangleF r, float rad)
    {
        var p = new GraphicsPath(); float d = rad * 2;
        if (d > r.Height) d = r.Height;
        if (d > r.Width) d = r.Width;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }
    public static void Box(Graphics g, Rectangle r, Color fill, Color border, float rad)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1);
        using (var p = Round(rf, rad)) {
            using (var b = new SolidBrush(fill)) g.FillPath(b, p);
            if (border.A > 0) using (var pen = new Pen(border)) g.DrawPath(pen, p);
        }
    }
    public static void Pill(Graphics g, RectangleF r, Color c)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = Round(r, Math.Min(r.Width, r.Height) / 2)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
    }
    public static void Glyph(Graphics g, string glyph, float size, Rectangle r, Color c)
    {
        TextRenderer.DrawText(g, glyph, Icon(size), r, c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
    static int Ref(Color c) { return c.R | (c.G << 8) | (c.B << 16); }
    // thanh tiêu đề cùng màu nền, chế độ tối nếu cần
    public static void Window(IntPtr h)
    {
        try {
            int d = Dark ? 1 : 0; DwmSetWindowAttribute(h, 20, ref d, 4);
            int cap = Ref(Bg); DwmSetWindowAttribute(h, 35, ref cap, 4);
            int txt = Ref(Text); DwmSetWindowAttribute(h, 36, ref txt, 4);
        } catch { }
    }
    public static void RoundPopup(IntPtr h) { try { int v = 3; DwmSetWindowAttribute(h, 33, ref v, 4); } catch { } }
}

// nền chung: vẽ đôi, theo dõi chuột
class FControl : Control
{
    protected bool hover, down;
    public FControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Bg;
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
}

class Btn : FControl
{
    public bool Accent; public string Glyph;
    public Btn(string text, bool accent)
    {
        Text = text; Accent = accent; Height = 32; Cursor = Cursors.Hand; Font = Theme.F(10f);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        Color fill, fg, border;
        if (Accent) {
            fill = !Enabled ? Theme.AccentOff : down ? Theme.AccentPress : hover ? Theme.AccentHover : Theme.Accent;
            fg = Enabled ? Theme.OnAccent : Theme.AccentOffText; border = Color.Transparent;
        } else {
            fill = !Enabled ? Theme.Ctrl : down ? Theme.Card : hover ? Theme.CtrlHover : Theme.Ctrl;
            fg = Enabled ? (down ? Theme.Text2 : Theme.Text) : Theme.Text3; border = Theme.CtrlBorder;
        }
        Theme.Box(g, ClientRectangle, fill, border, 4);
        if (Glyph != null) {
            var ts = TextRenderer.MeasureText(Text, Font);
            int w = 16 + 8 + ts.Width, x = (Width - w) / 2;
            Theme.Glyph(g, Glyph, 10.5f, new Rectangle(x, 0, 16, Height), fg);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x + 22, 0, Width - x - 22, Height), fg, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        } else TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

// công tắc: "Bật ◯━"
class Switch : FControl
{
    bool on;
    public event EventHandler Changed;
    public bool On { get { return on; } set { on = value; Invalidate(); } }
    public Switch() { Size = new Size(100, 32); Cursor = Cursors.Hand; }
    protected override void OnClick(EventArgs e) { On = !On; if (Changed != null) Changed(this, e); base.OnClick(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        var sw = new RectangleF(Width - 41, (Height - 20) / 2f, 40, 20);
        TextRenderer.DrawText(g, on ? UI.S("Bật", "On") : UI.S("Tắt", "Off"), Theme.F(10f), new Rectangle(0, 0, (int)sw.X - 10, Height),
            Enabled ? Theme.Text : Theme.Text3, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float k = down ? 14 : hover ? 14 : 12;
        if (on) {
            Theme.Pill(g, sw, down ? Theme.AccentPress : hover ? Theme.AccentHover : Theme.Accent);
            float cx = sw.Right - 10;
            using (var b = new SolidBrush(Theme.OnAccent)) g.FillEllipse(b, cx - k / 2, sw.Y + 10 - k / 2, k, k);
        } else {
            using (var p = Theme.Round(sw, 10)) {
                using (var b = new SolidBrush(hover ? Theme.CtrlHover : BackColor)) g.FillPath(b, p);
                using (var pen = new Pen(Theme.Text2)) g.DrawPath(pen, p);
            }
            float cx = sw.X + 10;
            using (var b = new SolidBrush(Theme.Text2)) g.FillEllipse(b, cx - k / 2, sw.Y + 10 - k / 2, k, k);
        }
    }
}

// danh sách thả xuống
class PopupList : Control
{
    readonly List<string> items; readonly int sel; int hot = -1, scroll;
    const int RowH = 34, MaxRows = 10, Pad = 4;
    public event Action<int> Picked;
    public PopupList(List<string> items, int sel, int width)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        this.items = items; this.sel = sel; hot = sel; Font = Theme.F(10f);
        int rows = Math.Min(MaxRows, Math.Max(1, items.Count));
        Size = new Size(width, rows * RowH + Pad * 2);
        if (sel >= 0) scroll = Math.Max(0, Math.Min(MaxScroll, (sel - rows / 2) * RowH));
    }
    int MaxScroll { get { return Math.Max(0, items.Count * RowH - (Height - 2 * Pad)); } }
    int At(int y) { int i = (y - Pad + scroll) / RowH; return y < Pad || i < 0 || i >= items.Count ? -1 : i; }
    void ScrollTo(int v) { scroll = Math.Max(0, Math.Min(MaxScroll, v)); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Theme.Flyout);
        using (var pen = new Pen(Theme.CardBorder)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        bool bar = MaxScroll > 0;
        g.SetClip(new Rectangle(1, Pad, Width - 2, Height - 2 * Pad));
        for (int i = scroll / RowH; i < items.Count; i++) {
            var r = new Rectangle(Pad, Pad + i * RowH - scroll, Width - 2 * Pad - (bar ? 8 : 0), RowH);
            if (r.Y > Height) break;
            var rr = new Rectangle(r.X, r.Y + 2, r.Width, r.Height - 4);
            if (i == hot || i == sel) Theme.Box(g, rr, i == hot ? Theme.NavSel : Theme.NavHover, Color.Transparent, 4);
            if (i == sel) Theme.Pill(g, new RectangleF(r.X, r.Y + (RowH - 16) / 2f, 3, 16), Theme.Accent);
            TextRenderer.DrawText(g, items[i], Font, new Rectangle(r.X + 12, r.Y, r.Width - 16, r.Height), Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
        g.ResetClip();
        if (bar) {
            int track = Height - 2 * Pad, th = Math.Max(24, track * track / (items.Count * RowH));
            int ty = Pad + (track - th) * scroll / MaxScroll;
            Theme.Pill(g, new RectangleF(Width - 7, ty, 3, th), Theme.Text3);
        }
    }
    protected override void OnMouseMove(MouseEventArgs e) { int i = At(e.Y); if (i != hot) { hot = i; Invalidate(); } }
    protected override void OnMouseClick(MouseEventArgs e) { int i = At(e.Y); if (i >= 0 && Picked != null) Picked(i); }
    protected override void OnMouseWheel(MouseEventArgs e) { ScrollTo(scroll - e.Delta / 120 * RowH * 3); }
    protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || k == Keys.Enter || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up) {
            hot = Math.Max(0, Math.Min(items.Count - 1, hot + (e.KeyCode == Keys.Down ? 1 : -1)));
            int y = hot * RowH, vis = Height - 2 * Pad;
            if (y < scroll) ScrollTo(y); else if (y + RowH > scroll + vis) ScrollTo(y + RowH - vis); else Invalidate();
        } else if (e.KeyCode == Keys.Enter && hot >= 0 && Picked != null) Picked(hot);
    }
}

class DropDown : FControl
{
    public readonly List<string> Items = new List<string>();
    int sel = -1;
    public event EventHandler SelectedIndexChanged;
    public int SelectedIndex
    {
        get { return sel; }
        set { if (value == sel) return; sel = value; Invalidate(); if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty); }
    }
    public string SelectedItem { get { return sel >= 0 && sel < Items.Count ? Items[sel] : null; } }
    public DropDown(int w) { Size = new Size(w, 32); Cursor = Cursors.Hand; Font = Theme.F(10f); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        Theme.Box(g, ClientRectangle, !Enabled ? Theme.Ctrl : down ? Theme.Card : hover ? Theme.CtrlHover : Theme.Ctrl, Theme.CtrlBorder, 4);
        TextRenderer.DrawText(g, SelectedItem ?? "", Font, new Rectangle(11, 0, Width - 44, Height), Enabled ? Theme.Text : Theme.Text3,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        Theme.Glyph(g, "", 8f, new Rectangle(Width - 32, 0, 22, Height), Enabled ? Theme.Text2 : Theme.Text3);
    }
    protected override void OnClick(EventArgs e) { base.OnClick(e); Open(); }
    public void Open()
    {
        if (!Enabled || Items.Count == 0) return;
        int w = Width;
        foreach (var s in Items) w = Math.Max(w, TextRenderer.MeasureText(s, Font).Width + 40);
        var list = new PopupList(Items, sel, Math.Min(w, 420));
        var host = new ToolStripControlHost(list) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = list.Size };
        var pop = new ToolStripDropDown { Padding = Padding.Empty, Margin = Padding.Empty, AutoSize = false, Size = list.Size, BackColor = Theme.Flyout, DropShadowEnabled = true };
        pop.Items.Add(host);
        list.Picked += i => { pop.Close(); SelectedIndex = i; };
        pop.Closed += delegate { BeginInvoke((Action)delegate { pop.Dispose(); }); };
        Theme.RoundPopup(pop.Handle);
        pop.Show(this, new Point(0, Height + 2));
        list.Focus();
    }
}

// ô nhập chữ: viền bo, gạch dưới màu nhấn khi đang nhập
class TextField : FControl
{
    public readonly TextBox Box;
    public TextField()
    {
        Height = 34; Cursor = Cursors.IBeam;
        Box = new TextBox { BorderStyle = BorderStyle.None, BackColor = Theme.Ctrl, ForeColor = Theme.Text, Font = Theme.F(10.5f) };
        Box.GotFocus += delegate { Box.BackColor = Theme.CtrlFocus; Invalidate(); };
        Box.LostFocus += delegate { Box.BackColor = Theme.Ctrl; Invalidate(); };
        Controls.Add(Box);
    }
    protected override void OnLayout(LayoutEventArgs e)
    {
        if (Box != null) Box.Bounds = new Rectangle(11, (Height - Box.PreferredHeight) / 2, Width - 22, Box.PreferredHeight);
        base.OnLayout(e);
    }
    protected override void OnClick(EventArgs e) { Box.Focus(); base.OnClick(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        bool f = Box.Focused;
        Theme.Box(g, ClientRectangle, f ? Theme.CtrlFocus : hover ? Theme.CtrlHover : Theme.Ctrl, Theme.CtrlBorder, 4);
        using (var p = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 4)) {
            g.SetClip(p);
            using (var b = new SolidBrush(f ? Theme.Accent : Theme.Text3)) g.FillRectangle(b, 0, Height - (f ? 2 : 1), Width, 2);
            g.ResetClip();
        }
    }
}

// thẻ cài đặt: biểu tượng, tiêu đề, mô tả, điều khiển bên phải, phần mở rộng bên dưới
class Row : FControl
{
    public string Glyph, Title, Desc;
    public Color GlyphColor = Color.Empty;
    public Control Accessory, Below;
    public bool Clickable, Big;
    public string ActionGlyph = "";
    int topH, th, dh, laidW;
    const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

    protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); if (Width != laidW) Relayout(); }

    public Row(int width, string glyph, string title, string desc, Control accessory, Control below, bool big)
    {
        Width = width; Glyph = glyph; Title = title; Desc = desc; Accessory = accessory; Below = below; Big = big;
        BackColor = Theme.Bg;
        if (accessory != null) { accessory.BackColor = Theme.Card; Controls.Add(accessory); }
        if (below != null) { below.BackColor = Theme.Card; Controls.Add(below); }
        Relayout();
    }
    public Row(int width, string glyph, string title, string desc, Control accessory) : this(width, glyph, title, desc, accessory, null, false) { }
    public static Row Link(int width, string glyph, string title, string desc, EventHandler click)
    {
        var r = new Row(width, glyph, title, desc, null) { Clickable = true, Cursor = Cursors.Hand };
        r.Click += (s, e) => { if (r.Enabled) click(s, e); };
        r.Relayout();
        return r;
    }

    Font TitleFont { get { return Big ? Theme.F(13f, true) : Theme.F(10.5f); } }
    int TextLeft { get { return Glyph == null ? 18 : Big ? 76 : 56; } }
    int AccW { get { return Accessory != null ? Accessory.Width + 20 : Clickable ? 44 : 0; } }

    public void SetText(string title, string desc) { Title = title; Desc = desc; Relayout(); Invalidate(); }

    public void Relayout()
    {
        laidW = Width;
        if (Below != null) Below.Width = Math.Max(60, Width - TextLeft - 18);
        int tw = Math.Max(60, Width - TextLeft - AccW - 18);
        th = TextRenderer.MeasureText(Title ?? "", TitleFont, new Size(tw, 0), Wrap).Height;
        dh = string.IsNullOrEmpty(Desc) ? 0 : TextRenderer.MeasureText(Desc, Theme.F(9f), new Size(tw, 0), Wrap).Height;
        topH = Math.Max(Big ? 92 : dh > 0 ? 66 : 54, th + dh + 26);
        if (Accessory != null) topH = Math.Max(topH, Accessory.Height + 24);
        Height = topH + (Below != null ? Below.Height + 18 : 0);
        if (Accessory != null) Accessory.Location = new Point(Width - 18 - Accessory.Width, (topH - Accessory.Height) / 2);
        if (Below != null) Below.Location = new Point(TextLeft, topH - 4);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        bool hot = Clickable && Enabled && hover;
        Theme.Box(g, ClientRectangle, hot ? (down ? Theme.Card : Theme.CardHover) : Theme.Card, Theme.CardBorder, 6);
        Color tc = Enabled ? Theme.Text : Theme.Text3;
        if (Glyph != null)
            Theme.Glyph(g, Glyph, Big ? 24f : 13f, new Rectangle(Big ? 18 : 16, 0, Big ? 44 : 24, topH),
                Enabled ? (GlyphColor.IsEmpty ? Theme.Text : GlyphColor) : Theme.Text3);
        int tw = Math.Max(60, Width - TextLeft - AccW - 18), y = (topH - th - dh) / 2;
        TextRenderer.DrawText(g, Title ?? "", TitleFont, new Rectangle(TextLeft, y, tw, th), tc, Wrap);
        if (dh > 0) TextRenderer.DrawText(g, Desc, Theme.F(9f), new Rectangle(TextLeft, y + th, tw, dh), Enabled ? Theme.Text2 : Theme.Text3, Wrap);
        if (Clickable && Accessory == null) Theme.Glyph(g, ActionGlyph, 10f, new Rectangle(Width - 44, 0, 28, topH), Enabled ? Theme.Text2 : Theme.Text3);
    }
}

// nhóm nút chọn một (radio) có mô tả
class RadioList : FControl
{
    readonly string[] titles, descs; int sel, hot = -1;
    const int RowH = 46;
    public event EventHandler Changed;
    public int Selected { get { return sel; } set { sel = value; Invalidate(); } }
    public RadioList(int width, string[] titles, string[] descs)
    {
        this.titles = titles; this.descs = descs; Size = new Size(width, titles.Length * RowH); Cursor = Cursors.Hand;
    }
    protected override void OnMouseMove(MouseEventArgs e) { int i = e.Y / RowH; if (i != hot) { hot = i; Invalidate(); } base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { hot = -1; base.OnMouseLeave(e); }
    protected override void OnMouseClick(MouseEventArgs e)
    {
        int i = e.Y / RowH;
        if (i >= 0 && i < titles.Length && i != sel) { sel = i; Invalidate(); if (Changed != null) Changed(this, e); }
        base.OnMouseClick(e);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int i = 0; i < titles.Length; i++) {
            int y = i * RowH;
            var c = new RectangleF(0.5f, y + 4.5f, 20, 20);
            if (i == sel) {
                using (var b = new SolidBrush(hot == i ? Theme.AccentHover : Theme.Accent)) g.FillEllipse(b, c);
                float d = hot == i ? 10 : 8;
                using (var b = new SolidBrush(Theme.OnAccent)) g.FillEllipse(b, c.X + 10 - d / 2, c.Y + 10 - d / 2, d, d);
            } else {
                using (var b = new SolidBrush(hot == i ? Theme.CtrlHover : Theme.Ctrl)) g.FillEllipse(b, c);
                using (var p = new Pen(Theme.Text2)) g.DrawEllipse(p, c);
            }
            TextRenderer.DrawText(g, titles[i], Theme.F(10f), new Point(30, y + 3), Theme.Text, TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, descs[i], Theme.F(9f), new Rectangle(30, y + 23, Width - 30, 20), Theme.Text2, TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }
}

// ô màu
class Swatch : FControl
{
    Color c;
    public event EventHandler Changed;
    public Color Color { get { return c; } set { c = value; Invalidate(); } }
    public Swatch(string label) { Text = label; Cursor = Cursors.Hand; Size = new Size(70, 54); }
    protected override void OnClick(EventArgs e)
    {
        using (var d = new ColorDialog { Color = c, FullOpen = true, AnyColor = true }) {
            if (d.ShowDialog(FindForm()) == DialogResult.OK) { Color = d.Color; if (Changed != null) Changed(this, e); }
        }
        base.OnClick(e);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        Theme.Box(g, new Rectangle((Width - 44) / 2, 2, 44, 28), c, hover ? Theme.Text2 : Theme.CtrlBorder, 4);
        TextRenderer.DrawText(g, Text, Theme.F(8.5f), new Rectangle(0, 34, Width, 18), Theme.Text2, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
    }
}

// thanh thông báo: 0 thông tin, 1 thành công, 2 lưu ý, 3 lỗi
class InfoBar : FControl
{
    int sev, laidW;
    public bool HasText { get { return !string.IsNullOrEmpty(Text); } }
    protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); if (Width != laidW && HasText) Show(sev, Text); }
    public InfoBar(int width) { Width = width; Height = 48; Visible = false; }
    const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;
    public void Show(int severity, string text)
    {
        sev = severity; Text = text ?? ""; laidW = Width;
        int h = TextRenderer.MeasureText(Text, Theme.F(9.5f), new Size(Width - 64, 0), Wrap).Height;
        Height = Math.Max(48, h + 26);
        Visible = HasText; Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        Color bg = sev == 1 ? Theme.SuccessBg : sev == 2 ? Theme.CautionBg : sev == 3 ? Theme.ErrorBg : Theme.InfoBg;
        Color ic = sev == 1 ? Theme.Success : sev == 2 ? Theme.Caution : sev == 3 ? Theme.Error : Theme.Accent;
        string gl = sev == 1 ? "" : sev == 2 ? "" : sev == 3 ? "" : "";
        Theme.Box(g, ClientRectangle, bg, Theme.CardBorder, 6);
        Theme.Glyph(g, gl, 12f, new Rectangle(14, 13, 22, 22), ic);
        TextRenderer.DrawText(g, Text, Theme.F(9.5f), new Rectangle(46, 13, Width - 60, Height - 20), Theme.Text, Wrap);
    }
}

// mục trên thanh điều hướng bên trái
class NavItem : FControl
{
    public string Glyph; public bool Selected;
    public NavItem(string glyph, string text) { Glyph = glyph; Text = text; Height = 40; Cursor = Cursors.Hand; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        if (Selected || hover) Theme.Box(g, new Rectangle(0, 2, Width, Height - 4), Selected ? Theme.NavSel : Theme.NavHover, Color.Transparent, 5);
        if (Selected) Theme.Pill(g, new RectangleF(0, (Height - 16) / 2f, 3, 16), Theme.Accent);
        Theme.Glyph(g, Glyph, 12f, new Rectangle(12, 0, 24, Height), Theme.Text);
        TextRenderer.DrawText(g, Text, Theme.F(10.5f), new Rectangle(48, 0, Width - 52, Height), Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }
}

// chọn một trong vài lựa chọn ngắn (VI | EN)
class Segmented : FControl
{
    readonly string[] opts; public int Selected;
    public event Action<int> Picked;
    public Segmented(string[] opts, int sel, int width) { this.opts = opts; Selected = sel; Size = new Size(width, 32); Cursor = Cursors.Hand; }
    protected override void OnMouseClick(MouseEventArgs e)
    {
        int i = e.X * opts.Length / Width;
        if (i != Selected && Picked != null) Picked(i);
        base.OnMouseClick(e);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        Theme.Box(g, ClientRectangle, Theme.Ctrl, Theme.CtrlBorder, 5);
        int w = Width / opts.Length;
        for (int i = 0; i < opts.Length; i++) {
            var r = new Rectangle(i * w, 0, w, Height);
            if (i == Selected) {
                Theme.Box(g, Rectangle.Inflate(r, -3, -3), Theme.Card, Theme.CtrlBorder, 4);
                Theme.Pill(g, new RectangleF(r.X + r.Width / 2f - 8, Height - 6, 16, 3), Theme.Accent);
            }
            TextRenderer.DrawText(g, opts[i], Theme.F(9.5f, i == Selected), r, i == Selected ? Theme.Text : Theme.Text2,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}

// vùng cuộn: xếp các thẻ theo chiều dọc, thanh cuộn mảnh
class ScrollHost : FControl
{
    public readonly Panel Content = new Panel();
    readonly List<KeyValuePair<Control, int>> stack = new List<KeyValuePair<Control, int>>();
    int scroll, dragY = -1, dragStart;
    public const int Gutter = 14;
    public int Inner { get { return Width - Gutter; } }
    public ScrollHost() { Content.BackColor = Theme.Bg; Controls.Add(Content); }
    public T Add<T>(T c, int gap) where T : Control
    {
        stack.Add(new KeyValuePair<Control, int>(c, gap)); Content.Controls.Add(c); Reflow(); return c;
    }
    public void Reflow()
    {
        int y = 0;
        foreach (var kv in stack) {
            var ib = kv.Key as InfoBar;
            if (ib != null && !ib.HasText) continue;
            y += kv.Value; kv.Key.Location = new Point(kv.Key.Left, y); y += kv.Key.Height;
        }
        Content.Size = new Size(Inner, Math.Max(Height, y + 24));
        ScrollTo(scroll);
    }
    int MaxScroll { get { return Math.Max(0, Content.Height - Height); } }
    public void ScrollTo(int v) { scroll = Math.Max(0, Math.Min(MaxScroll, v)); Content.Top = -scroll; Invalidate(); }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        foreach (var kv in stack) if (kv.Key.Width != Inner) kv.Key.Width = Inner;
        Reflow();
    }
    protected override void OnMouseWheel(MouseEventArgs e) { ScrollTo(scroll - e.Delta / 2); }
    Rectangle Thumb()
    {
        if (MaxScroll <= 0) return Rectangle.Empty;
        int th = Math.Max(30, Height * Height / Content.Height);
        return new Rectangle(Width - Gutter / 2 - 3, (Height - th) * scroll / MaxScroll, 6, th);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        var t = Thumb();
        if (!t.IsEmpty) {
            float w = hover || dragY >= 0 ? 6 : 3;
            Theme.Pill(g, new RectangleF(Width - Gutter / 2f - w / 2, t.Y, w, t.Height), Theme.Text3);
        }
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        var t = Thumb();
        if (t.IsEmpty) return;
        if (!t.Contains(e.Location)) ScrollTo(MaxScroll * e.Y / Math.Max(1, Height));
        dragY = e.Y; dragStart = scroll;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (dragY < 0) return;
        int range = Height - Thumb().Height;
        if (range > 0) ScrollTo(dragStart + (e.Y - dragY) * MaxScroll / range);
    }
    protected override void OnMouseUp(MouseEventArgs e) { dragY = -1; base.OnMouseUp(e); }
}

// nhãn mục (tiêu đề nhóm)
class Section : Label
{
    public Section(string text, int width)
    {
        Text = text; AutoSize = false; Size = new Size(width, 26); Font = Theme.F(10.5f, true);
        ForeColor = Theme.Text; BackColor = Theme.Bg; TextAlign = ContentAlignment.BottomLeft;
    }
}
