// Trang THỐNG KÊ: đọc các trận mod đã ghi trong <thư mục game>\stats\*.txt, vẽ biểu đồ và chỉ ra điểm cần cải thiện.
// File trận do dsound.dll (mod/aoetips.c, mục 4b) ghi: phần đầu key=value, sau đó [tech], [samples], [raw].
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

// ---------------------------------------------------------------- dữ liệu 1 trận
class MatchRec
{
    public string Path;
    public DateTime Start;
    public int Civ, Map = -1, D3kt = 1, Players, Duration;
    public int PopCap = 200;                                  // giới hạn dân của trận (ô thuộc tính 32 trong [raw])
    public string Player = "", Result = "unknown";
    public int[] Age = { -1, -1, -1, -1, -1 };              // giây lên xong đời 2..4
    public List<KeyValuePair<int, string>> Enemies = new List<KeyValuePair<int, string>>();
    public List<int[]> Tech = new List<int[]>();               // t, id, trạng thái
    public int[] T = new int[0];
    public float[] Food, Wood, Stone, Gold, Room, AgeS, Pop, Units, Kills, Techs, Explored;

    public bool Won { get { return Result == "won"; } }
    public bool Lost { get { return Result == "lost"; } }

    static float[] Col(Dictionary<string, int> idx, List<float[]> rows, string name)
    {
        var r = new float[rows.Count];
        int c;
        if (idx.TryGetValue(name, out c)) for (int i = 0; i < rows.Count; i++) r[i] = c < rows[i].Length ? rows[i][c] : 0;
        return r;
    }

    public static MatchRec Load(string path)
    {
        var m = new MatchRec { Path = path };
        string sec = "";
        var idx = new Dictionary<string, int>();
        var rows = new List<float[]>();
        var ts = new List<int>();
        var inv = CultureInfo.InvariantCulture;
        foreach (var raw in File.ReadAllLines(path, Encoding.UTF8)) {
            string l = raw.Trim();
            if (l.Length == 0 || l[0] == ';') continue;
            if (l[0] == '[') { sec = l; continue; }
            if (sec == "") {
                int eq = l.IndexOf('=');
                if (eq < 0) continue;
                string k = l.Substring(0, eq), v = l.Substring(eq + 1);
                int n; int.TryParse(v, NumberStyles.Integer, inv, out n);
                switch (k) {
                    case "start": DateTime.TryParseExact(v, "yyyy-MM-dd HH:mm:ss", inv, DateTimeStyles.None, out m.Start); break;
                    case "civ": m.Civ = n; break;
                    case "player": m.Player = v; break;
                    case "map": m.Map = n; break;
                    case "d3kt": m.D3kt = n; break;
                    case "players": m.Players = n; break;
                    case "result": m.Result = v; break;
                    case "duration": m.Duration = n; break;
                    case "age2": m.Age[2] = n; break;
                    case "age3": m.Age[3] = n; break;
                    case "age4": m.Age[4] = n; break;
                    case "enemy": {
                        int c = v.IndexOf(','); int civ;
                        if (c > 0 && int.TryParse(v.Substring(0, c), out civ)) m.Enemies.Add(new KeyValuePair<int, string>(civ, v.Substring(c + 1)));
                        break;
                    }
                }
            } else if (sec == "[tech]") {
                var p = l.Split(',');
                int a, b, c;
                if (p.Length == 3 && int.TryParse(p[0], out a) && int.TryParse(p[1], out b) && int.TryParse(p[2], out c)) m.Tech.Add(new[] { a, b, c });
            } else if (sec == "[samples]") {
                var p = l.Split(',');
                if (p[0] == "t") { for (int i = 1; i < p.Length; i++) idx[p[i]] = i - 1; continue; }
                int t;
                if (!int.TryParse(p[0], out t)) continue;
                var v = new float[p.Length - 1];
                for (int i = 1; i < p.Length; i++) float.TryParse(p[i], NumberStyles.Float, inv, out v[i - 1]);
                ts.Add(t); rows.Add(v);
            } else if (sec == "[raw]") {
                var p = l.Split(',');   // t, rồi ô 0..47
                float cap;
                if (p.Length > 33 && float.TryParse(p[33], NumberStyles.Float, inv, out cap) && cap > 0) m.PopCap = (int)cap;
            }
        }
        m.T = ts.ToArray();
        m.Food = Col(idx, rows, "a0"); m.Wood = Col(idx, rows, "a1"); m.Stone = Col(idx, rows, "a2"); m.Gold = Col(idx, rows, "a3");
        m.Room = Col(idx, rows, "a4"); m.AgeS = Col(idx, rows, "a6"); m.Pop = Col(idx, rows, "a11"); m.Units = Col(idx, rows, "a19");
        m.Kills = Col(idx, rows, "a20"); m.Techs = Col(idx, rows, "a21"); m.Explored = Col(idx, rows, "a22");
        if (m.Start == default(DateTime)) m.Start = File.GetLastWriteTime(path);
        if (m.Duration == 0 && m.T.Length > 0) m.Duration = m.T[m.T.Length - 1];
        return m;
    }

    // thời điểm công nghệ xong (trạng thái 3), -1 nếu chưa
    public int TechDone(int id)
    {
        foreach (var e in Tech) if (e[1] == id && e[2] == 3) return e[0];
        return -1;
    }
    public int MaxPop { get { return Pop.Length == 0 ? 0 : (int)Pop.Max(); } }
    public int KillCount { get { return Kills.Length == 0 ? 0 : (int)Kills[Kills.Length - 1]; } }
    public bool Housed(int i) { return Room[i] <= 0 && Pop[i] > 0 && Pop[i] < PopCap; }
}

// một nhận xét: tốt / cần cải thiện
class Finding
{
    public bool Good; public string Title, Detail; public int Weight;
}

static class Stats
{
    // mục tiêu lên đời (giây), theo luật: [luật D3KT? 1 : 0][đời]
    public static readonly int[][] Target = {
        new[] { 0, 0, 9 * 60 + 30, 17 * 60, 28 * 60 },   // luật tự do
        new[] { 0, 0, 9 * 60, 15 * 60, 30 * 60 },        // D3KT
    };
    // tên dân tộc giữ nguyên tiếng Anh như trong game, KHÔNG dịch
    static readonly string[] CivNames = { "?", "Egyptian", "Greek", "Babylonian", "Assyrian", "Minoan", "Hittite", "Phoenician", "Sumerian",
        "Persian", "Shang", "Yamato", "Choson", "Roman", "Carthaginian", "Palmyran", "Macedonian" };
    static readonly string[] MapNames = { "Small Islands", "Large Islands", "Coastal", "Inland", "Highland", "Continental",
        "Mediterranean", "Hill Country", "Narrows" };

    public static string Civ(int id) { return id >= 1 && id < CivNames.Length ? CivNames[id] : "?"; }
    public static int CivCount { get { return CivNames.Length - 1; } }
    public static string MapName(int id) { return id >= 0 && id < MapNames.Length ? MapNames[id] : UI.S("Bản đồ ?", "Map ?"); }
    public static string Time(int s) { return s < 0 ? "—" : (s / 60) + ":" + (s % 60).ToString("00"); }
    public static string Diff(int s) { return (s < 0 ? "-" : "+") + Time(Math.Abs(s)); }
    public static string Num(float v) { return ((int)Math.Round(v)).ToString("#,0", UI.En ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo("vi-VN")); }

    public static string Dir(string gameDir)
    {
        string o = Environment.GetEnvironmentVariable("AOETIPS_STATS_DIR");   // để chụp ảnh kiểm tra giao diện
        return !string.IsNullOrEmpty(o) ? o : Path.Combine(gameDir ?? "", "stats");
    }

    public static List<MatchRec> LoadAll(string gameDir)
    {
        var list = new List<MatchRec>();
        try {
            string d = Dir(gameDir);
            if (!Directory.Exists(d)) return list;
            foreach (var f in Directory.GetFiles(d, "*.txt"))
                try { var m = MatchRec.Load(f); if (m.T.Length > 0) list.Add(m); } catch { }
        } catch { }
        list.Sort((a, b) => a.Start.CompareTo(b.Start));
        return list;
    }

    // trung bình mốc lên đời a của các trận trước, -1 nếu ít hơn 3 trận có số liệu
    public static int AvgAge(IEnumerable<MatchRec> hist, int a)
    {
        var v = hist.Where(h => h.Age[a] > 0).Select(h => h.Age[a]).ToList();
        return v.Count >= 3 ? (int)v.Average() : -1;
    }

    // các trận trước m (cùng luật), tối đa 10
    public static List<MatchRec> History(List<MatchRec> all, MatchRec m)
    {
        return all.Where(h => h != m && h.Start < m.Start && h.D3kt == m.D3kt).OrderByDescending(h => h.Start).Take(10).ToList();
    }

    // các đoạn bị chặn nhà: [bắt đầu, kết thúc) theo giây
    public static List<int[]> HousedSpans(MatchRec m)
    {
        var r = new List<int[]>();
        int s = -1;
        for (int i = 0; i < m.T.Length; i++) {
            bool h = m.Housed(i);
            if (h && s < 0) s = m.T[i];
            if (!h && s >= 0) { r.Add(new[] { s, m.T[i] }); s = -1; }
        }
        if (s >= 0) r.Add(new[] { s, m.T[m.T.Length - 1] });
        return r;
    }

    public static List<Finding> Analyze(MatchRec m, List<MatchRec> all)
    {
        var f = new List<Finding>();
        var hist = History(all, m);
        int[] tg = Target[m.D3kt != 0 ? 1 : 0];
        string rule = m.D3kt != 0 ? "D3KT" : UI.S("luật tự do", "open rules");

        // 1. mốc lên đời
        for (int a = 2; a <= 4; a++) {
            int t = m.Age[a], avg = AvgAge(hist, a);
            string an = UI.S("Đời ", "Age ") + a;
            if (t < 0) {
                if (m.Duration > tg[a] + 300 && m.Age[a - 1] > 0 || (a == 2 && m.Duration > tg[2] + 300))
                    f.Add(new Finding { Title = UI.S("KHÔNG lên được " + an, "Never reached " + an),
                        Detail = UI.S("Trận dài " + Time(m.Duration) + ", mục tiêu " + rule + " là " + Time(tg[a]) + ".",
                                      "The match lasted " + Time(m.Duration) + "; the " + rule + " target is " + Time(tg[a]) + "."), Weight = 60 });
                continue;
            }
            string cmp = avg > 0 ? UI.S(", trung bình của bạn " + Time(avg), ", your average " + Time(avg)) : "";
            if (t > tg[a] + 60 && (avg < 0 || t > avg + 30))
                f.Add(new Finding { Title = UI.S("Lên " + an + " chậm: " + Time(t), "Slow to " + an + ": " + Time(t)),
                    Detail = UI.S("Mục tiêu " + rule + " " + Time(tg[a]) + cmp + ".", "The " + rule + " target is " + Time(tg[a]) + cmp + "."),
                    Weight = 40 + (t - tg[a]) / 15 });
            else if (t <= tg[a] || (avg > 0 && t <= avg - 30))
                f.Add(new Finding { Good = true, Title = UI.S(an + " lúc " + Time(t), an + " at " + Time(t)),
                    Detail = avg > 0 ? UI.S((t <= avg ? "Nhanh hơn trung bình " + Time(avg - t) : "Chậm hơn trung bình " + Time(t - avg)) + ", mục tiêu " + Time(tg[a]) + ".",
                                            (t <= avg ? Time(avg - t) + " faster than your average" : Time(t - avg) + " slower than your average") + "; target " + Time(tg[a]) + ".")
                                     : UI.S("Đạt mục tiêu " + rule + " (" + Time(tg[a]) + ").", "Met the " + rule + " target (" + Time(tg[a]) + ")."), Weight = 10 });
        }

        // 2. bị chặn nhà
        var spans = HousedSpans(m);
        int housed = spans.Sum(s => s[1] - s[0]);
        int housedEarly = spans.Where(s => m.Age[3] < 0 || s[0] < m.Age[3]).Sum(s => Math.Min(s[1], m.Age[3] < 0 ? s[1] : m.Age[3]) - s[0]);
        if (housed >= 30)
            f.Add(new Finding { Title = UI.S("Bị chặn nhà " + Time(housed) + " (" + spans.Count + " lần)", "Housed for " + Time(housed) + " (" + spans.Count + " times)"),
                Detail = UI.S((housedEarly > 0 ? Time(housedEarly) + " trong số đó là trước Đời 3. " : "") + "Còn 2–3 chỗ trống thì cho 1 dân xây nhà ngay.",
                              (housedEarly > 0 ? Time(housedEarly) + " of it before Age 3. " : "") + "Build a house when 2–3 slots are left."),
                Weight = 30 + housed / 10 });
        else if (m.Duration > 600)
            f.Add(new Finding { Good = true, Title = UI.S("Hầu như KHÔNG bị chặn nhà", "Almost never housed"),
                Detail = UI.S("Tổng cộng " + Time(housed) + ". Xây nhà đều tay.", "Only " + Time(housed) + " in total. Good house timing."), Weight = 5 });

        // 3. ngừng ra dân trước Đời 2 (pop KHÔNG tăng quá 30 giây dù còn chỗ)
        int end2 = m.Age[2] > 0 ? m.Age[2] : Math.Min(m.Duration, tg[2]);
        int idle = 0, lastGrow = 0; float lastPop = -1;
        for (int i = 0; i < m.T.Length && m.T[i] <= end2; i++) {
            if (m.Pop[i] > lastPop || m.Housed(i)) {
                int gap = m.T[i] - lastGrow;
                if (gap > 30 && lastPop >= 0) idle += gap - 25;
                lastGrow = m.T[i]; lastPop = m.Pop[i];
            }
        }
        if (idle >= 60)
            f.Add(new Finding { Title = UI.S("Có lúc ngừng ra dân: khoảng " + Time(idle) + " trước Đời 2", "Villager production stalled for about " + Time(idle) + " before Age 2"),
                Detail = UI.S("Nhà chính nên ra dân liên tục tới khi lên Đời 2. Xếp sẵn 2–3 dân trong hàng chờ.",
                              "Keep the Town Center making villagers until Age 2. Queue 2–3 at a time."), Weight = 25 + idle / 10 });

        // 4. tồn tài nguyên (trên 800 sau khi lên Đời 2)
        var res = new[] { new { V = m.Food, Vi = "thực", En = "food" }, new { V = m.Wood, Vi = "gỗ", En = "wood" }, new { V = m.Gold, Vi = "vàng", En = "gold" } };
        int from = m.Age[2] > 0 ? m.Age[2] : 600, worst = 0;
        var parts = new List<string>(); var peaks = new List<string>();
        foreach (var r in res) {
            int sec = 0; float peak = 0;
            for (int i = 1; i < m.T.Length; i++) {
                if (m.T[i] < from) continue;
                if (r.V[i] > 800) sec += m.T[i] - m.T[i - 1];
                peak = Math.Max(peak, r.V[i]);
            }
            if (sec < 180) continue;
            parts.Add(UI.S(r.Vi, r.En) + " " + Time(sec)); peaks.Add(UI.S(r.Vi, r.En) + " " + Num(peak));
            worst = Math.Max(worst, sec);
        }
        if (parts.Count > 0)
            f.Add(new Finding { Title = UI.S("Tồn tài nguyên (trên 800): ", "Floating resources (over 800): ") + string.Join(", ", parts.ToArray()),
                Detail = UI.S("Cao nhất: " + string.Join(", ", peaks.ToArray()) + ". Tiêu bớt: thêm nhà ra quân, nâng cấp, hoặc chuyển dân sang tài nguyên đang thiếu.",
                              "Peak: " + string.Join(", ", peaks.ToArray()) + ". Spend it: more production buildings, upgrades, or move villagers to what you lack."),
                Weight = 20 + worst / 20 });

        // 5. Bánh xe (id 28) — nên có trước khi lên Đời 3
        if (m.Age[2] > 0 && m.Duration > tg[3]) {
            int wheel = m.TechDone(28), age3 = m.Age[3] > 0 ? m.Age[3] : m.Duration;
            if (wheel < 0 || wheel > age3)
                f.Add(new Finding { Title = wheel < 0 ? UI.S("Chưa nghiên cứu Bánh xe", "Wheel not researched") : UI.S("Bánh xe muộn: " + Time(wheel), "Late Wheel: " + Time(wheel)),
                    Detail = UI.S("Bánh xe làm dân đi nhanh hơn 30%, nên xong trước Đời 3.", "Wheel makes villagers 30% faster; finish it before Age 3."), Weight = 15 });
        }

        // 6. dân tối đa
        if (m.Duration > 900) {
            int mp = m.MaxPop;
            if (mp >= m.PopCap - 2) f.Add(new Finding { Good = true, Title = UI.S("Đạt dân tối đa " + mp, "Reached max population " + mp), Detail = UI.S("Dùng hết giới hạn dân.", "You used the full population cap."), Weight = 4 });
            else if (mp > 0 && mp < 35) f.Add(new Finding { Title = UI.S("Dân tối đa chỉ " + mp, "Peak population only " + mp),
                Detail = UI.S("Trận dài " + Time(m.Duration) + " nhưng dân KHÔNG vượt " + mp + ". Ra thêm dân và quân.", "The match lasted " + Time(m.Duration) + " but you never passed " + mp + " population."), Weight = 18 });
        }

        return f.Where(x => !x.Good).OrderByDescending(x => x.Weight).Concat(f.Where(x => x.Good).OrderByDescending(x => x.Weight)).ToList();
    }
}

// ---------------------------------------------------------------- vẽ chung
static class Draw
{
    public static readonly TextFormatFlags L = TextFormatFlags.NoPrefix | TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
    public static readonly TextFormatFlags C = TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
    public static readonly TextFormatFlags R = TextFormatFlags.NoPrefix | TextFormatFlags.Right | TextFormatFlags.VerticalCenter;
    public static readonly TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;
    public static void Text(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags fl) { TextRenderer.DrawText(g, s, f, r, c, fl); }
    public static Color Good { get { return Theme.Success; } }
    public static Color Bad { get { return Theme.Dark ? Color.FromArgb(255, 180, 90) : Color.FromArgb(188, 82, 0); } }
    public static Color Near { get { return Theme.Dark ? Color.FromArgb(150, 150, 160) : Color.FromArgb(130, 130, 140); } }
    public static Color Grid { get { return Theme.Dark ? Color.FromArgb(58, 58, 58) : Color.FromArgb(226, 226, 226); } }
    // màu tài nguyên: thực, gỗ, vàng, đá
    public static Color[] Res { get {
        return Theme.Dark ? new[] { Color.FromArgb(240, 128, 110), Color.FromArgb(120, 200, 120), Color.FromArgb(240, 200, 80), Color.FromArgb(160, 160, 170) }
                          : new[] { Color.FromArgb(200, 70, 50), Color.FromArgb(40, 140, 60), Color.FromArgb(170, 120, 0), Color.FromArgb(110, 110, 120) };
    } }
    // trục thời gian: bước vạch chia theo độ dài trận
    public static int Step(int dur) { return dur <= 900 ? 120 : dur <= 2400 ? 300 : dur <= 4800 ? 600 : 1200; }
}

// thẻ nền bo góc cho các khối tự vẽ
class CardView : FControl
{
    protected const int Pad = 18;
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        Theme.Box(g, ClientRectangle, Theme.Card, Theme.CardBorder, 6);
        Paint2(g);
    }
    protected virtual void Paint2(Graphics g) { }
}

// 4 ô số liệu
class KpiStrip : FControl
{
    public string[] Titles = new string[4], Values = new string[4], Subs = new string[4];
    public Color[] SubColors = new Color[4];
    public KpiStrip(int w) { Size = new Size(w, 96); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        int gap = 12, cw = (Width - gap * 3) / 4;
        for (int i = 0; i < 4; i++) {
            var r = new Rectangle(i * (cw + gap), 0, cw, Height);
            Theme.Box(g, r, Theme.Card, Theme.CardBorder, 6);
            Draw.Text(g, Titles[i] ?? "", Theme.F(9f), new Rectangle(r.X + 16, r.Y + 12, cw - 24, 18), Theme.Text2, Draw.L);
            Draw.Text(g, Values[i] ?? "—", Theme.Display(20f), new Rectangle(r.X + 14, r.Y + 32, cw - 24, 34), Theme.Text, Draw.L);
            Draw.Text(g, Subs[i] ?? "", Theme.F(8.5f), new Rectangle(r.X + 16, r.Y + 68, cw - 24, 18),
                SubColors[i].IsEmpty ? Theme.Text3 : SubColors[i], Draw.L);
        }
    }
}

// bảng các trận gần đây (bấm để xem chi tiết)
class MatchTable : CardView
{
    public List<MatchRec> Items = new List<MatchRec>();
    public MatchRec Selected;
    public event Action<MatchRec> Picked;
    int hot = -1;
    const int HeadH = 40, RowH = 34;
    static readonly float[] ColW = { 0.15f, 0.31f, 0.16f, 0.09f, 0.09f, 0.09f, 0.11f };
    public MatchTable(int w) { Width = w; Cursor = Cursors.Hand; SetItems(Items); }
    public void SetItems(List<MatchRec> items) { Items = items; Height = HeadH + Math.Max(1, items.Count) * RowH + 10; Invalidate(); }
    int At(int y) { int i = (y - HeadH) / RowH; return y < HeadH || i >= Items.Count ? -1 : i; }
    protected override void OnMouseMove(MouseEventArgs e) { int i = At(e.Y); if (i != hot) { hot = i; Invalidate(); } base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { hot = -1; base.OnMouseLeave(e); }
    protected override void OnMouseClick(MouseEventArgs e)
    {
        int i = At(e.Y);
        if (i >= 0) { Selected = Items[i]; Invalidate(); if (Picked != null) Picked(Selected); }
        base.OnMouseClick(e);
    }
    protected override void Paint2(Graphics g)
    {
        string[] head = { UI.S("Ngày", "Date"), UI.S("Dân · đối thủ", "Civ · enemies"), UI.S("Bản đồ", "Map"),
            UI.S("Đời 2", "Age 2"), UI.S("Đời 3", "Age 3"), UI.S("Đời 4", "Age 4"), UI.S("Kết quả", "Result") };
        int w = Width - Pad * 2;
        Func<int, int> X = c => { float s = 0; for (int k = 0; k < c; k++) s += ColW[k]; return Pad + (int)(s * w); };
        for (int c = 0; c < head.Length; c++)
            Draw.Text(g, head[c], Theme.F(9f, true), new Rectangle(X(c), 8, (int)(ColW[c] * w) - 6, HeadH - 12), Theme.Text2, Draw.L);
        using (var p = new Pen(Draw.Grid)) g.DrawLine(p, Pad, HeadH - 2, Width - Pad, HeadH - 2);
        if (Items.Count == 0) {
            Draw.Text(g, UI.S("Chưa có trận nào phù hợp bộ lọc.", "No matches fit the filter."), Theme.F(9.5f), new Rectangle(Pad, HeadH, w, RowH), Theme.Text3, Draw.L);
            return;
        }
        for (int i = 0; i < Items.Count; i++) {
            var m = Items[i];
            int y = HeadH + i * RowH;
            if (m == Selected || i == hot)
                Theme.Box(g, new Rectangle(6, y + 1, Width - 12, RowH - 2), m == Selected ? Theme.NavSel : Theme.CardHover, Color.Transparent, 4);
            if (m == Selected) Theme.Pill(g, new RectangleF(6, y + 9, 3, RowH - 18), Theme.Accent);
            string foes = string.Join(", ", m.Enemies.Select(e => Stats.Civ(e.Key)).ToArray());
            string[] cells = { m.Start.ToString("dd/MM HH:mm"), Stats.Civ(m.Civ) + (foes.Length > 0 ? " · " + foes : ""), Stats.MapName(m.Map),
                Stats.Time(m.Age[2]), Stats.Time(m.Age[3]), Stats.Time(m.Age[4]), "" };
            for (int c = 0; c < 6; c++) {
                var r = new Rectangle(X(c), y, (int)(ColW[c] * w) - 6, RowH);
                Color col = Theme.Text;
                if (c >= 3) {
                    int a = c - 1, t = m.Age[a], tg = Stats.Target[m.D3kt != 0 ? 1 : 0][a];
                    col = t < 0 ? Theme.Text3 : t <= tg ? Draw.Good : t > tg + 60 ? Draw.Bad : Theme.Text;
                }
                Draw.Text(g, cells[c], Theme.F(9.5f, c >= 3 && m.Age[c - 1] >= 0), r, col, Draw.L);
            }
            string res = m.Won ? UI.S("Thắng", "Won") : m.Lost ? UI.S("Thua", "Lost") : UI.S("Bỏ dở", "Unfinished");
            Color rc = m.Won ? Draw.Good : m.Lost ? Theme.Error : Theme.Text3;
            var rr = new Rectangle(X(6), y + 7, Math.Min((int)(ColW[6] * w) - 6, TextRenderer.MeasureText(res, Theme.F(9f, true)).Width + 16), RowH - 14);
            Theme.Box(g, rr, Theme.Mix(rc, Theme.Card, 0.18f), Color.Transparent, 9);
            Draw.Text(g, res, Theme.F(9f, true), rr, rc, Draw.C);
        }
    }
}

// biểu đồ đường: mỗi đời một đường (Đời 2, 3, 4) qua các trận, có vạch mục tiêu cùng màu
class AgeChart : CardView
{
    public List<MatchRec> Items = new List<MatchRec>();
    public MatchRec Selected;
    public AgeChart(int w) { Size = new Size(w, 330); }

    // di chuột: trận đang trỏ (-1 = KHÔNG có); vùng vẽ lưu lại từ lần vẽ trước để tính trận theo toạ độ chuột
    int hot = -1; Rectangle lastPlot; float lastSlot;
    protected override void OnMouseMove(MouseEventArgs e)
    {
        int h = -1;
        if (lastSlot > 0 && e.X >= lastPlot.X && e.X < lastPlot.Right && e.Y >= lastPlot.Y && e.Y <= lastPlot.Bottom + 24) {
            h = (int)((e.X - lastPlot.X) / lastSlot);
            if (h >= Items.Count) h = -1;
        }
        if (h != hot) { hot = h; Invalidate(); }
        base.OnMouseMove(e);
    }
    protected override void OnMouseLeave(EventArgs e) { hot = -1; base.OnMouseLeave(e); }

    // màu từng đời (KHÔNG mang nghĩa tốt/xấu)
    static Color AgeColor(int a)
    {
        if (Theme.Dark) return a == 2 ? Color.FromArgb(96, 170, 255) : a == 3 ? Color.FromArgb(70, 200, 170) : Color.FromArgb(190, 140, 255);
        return a == 2 ? Color.FromArgb(0, 102, 204) : a == 3 ? Color.FromArgb(0, 140, 110) : Color.FromArgb(120, 70, 200);
    }

    protected override void Paint2(Graphics g)
    {
        Draw.Text(g, UI.S("Mốc lên đời qua " + Items.Count + " trận", "Age-up times over " + Items.Count + " matches"),
            Theme.F(10.5f, true), new Rectangle(Pad, 12, Width - 2 * Pad, 26), Theme.Text, Draw.L);
        // chú thích
        int lx = Width - Pad;
        string tl = UI.S("mục tiêu (nét đứt)", "target (dashed)");
        int tw = TextRenderer.MeasureText(tl, Theme.F(8.5f)).Width;
        lx -= tw; Draw.Text(g, tl, Theme.F(8.5f), new Rectangle(lx, 14, tw + 4, 22), Theme.Text2, Draw.L);
        lx -= 22; using (var p = new Pen(Theme.Text2, 1.5f) { DashStyle = DashStyle.Dash }) g.DrawLine(p, lx, 25, lx + 16, 25);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int a = 4; a >= 2; a--) {
            string t = UI.S("Đời ", "Age ") + a;
            int w = TextRenderer.MeasureText(t, Theme.F(8.5f)).Width;
            lx -= 18 + w;
            Draw.Text(g, t, Theme.F(8.5f), new Rectangle(lx, 14, w + 4, 22), Theme.Text2, Draw.L);
            lx -= 22;
            using (var p = new Pen(AgeColor(a), 2f)) g.DrawLine(p, lx, 25, lx + 16, 25);
            using (var b = new SolidBrush(AgeColor(a))) g.FillEllipse(b, lx + 5, 22, 6, 6);
        }

        const int LabW = 74;   // lề phải cho nhãn mục tiêu
        var plot = new Rectangle(Pad + 44, 56, Width - Pad * 2 - 52 - LabW, Height - 56 - 34);
        if (!Items.Any(m => m.Age[2] > 0)) {
            Draw.Text(g, UI.S("Chưa có trận nào lên Đời 2.", "No match reached Age 2 yet."), Theme.F(9.5f), plot, Theme.Text3, Draw.C);
            return;
        }
        int d3 = Items.Count(m => m.D3kt != 0) * 2 >= Items.Count ? 1 : 0;
        int[] tg = Stats.Target[d3];
        int max = tg[4];
        foreach (var m in Items) for (int a = 2; a <= 4; a++) max = Math.Max(max, m.Age[a]);
        int step = max <= 900 ? 180 : max <= 2400 ? 300 : 600;
        max = (max * 108 / 100 + step - 1) / step * step;
        Func<int, float> Y = v => plot.Bottom - (float)v / max * plot.Height;
        using (var p = new Pen(Draw.Grid))
            for (int v = 0; v <= max; v += step) {
                float y = Y(v);
                g.DrawLine(p, plot.X, y, plot.Right, y);
                Draw.Text(g, Stats.Time(v), Theme.F(8.5f), new Rectangle(plot.X - 50, (int)y - 9, 44, 18), Theme.Text3, Draw.R);
            }

        int n = Items.Count;
        float slot = (float)plot.Width / Math.Max(n, 1);
        Func<int, float> X = i => plot.X + slot * (i + 0.5f);
        lastPlot = plot; lastSlot = slot;
        if (Program.Shot && hot < 0) {   // chụp ảnh kiểm tra: giả lập trỏ chuột (AOETIPS_SHOT_HOVER=số thứ tự trận)
            string hv = Environment.GetEnvironmentVariable("AOETIPS_SHOT_HOVER");
            if (!string.IsNullOrEmpty(hv)) int.TryParse(hv, out hot);
        }
        if (hot >= n) hot = -1;
        int sel = Selected != null ? Items.IndexOf(Selected) : -1;
        if (hot >= 0 && hot != sel) using (var b = new SolidBrush(Theme.Mix(Theme.Text, Theme.Card, 0.04f)))
            g.FillRectangle(b, X(hot) - Math.Min(slot, 60) / 2, plot.Y, Math.Min(slot, 60), plot.Height);
        if (sel >= 0) using (var b = new SolidBrush(Theme.Mix(Theme.Text, Theme.Card, 0.06f)))
            g.FillRectangle(b, X(sel) - Math.Min(slot, 60) / 2, plot.Y, Math.Min(slot, 60), plot.Height);

        // vạch mục tiêu cùng màu đường + nhãn ở lề phải
        for (int a = 2; a <= 4; a++) {
            float ty = Y(tg[a]);
            using (var p = new Pen(Theme.Mix(AgeColor(a), Theme.Card, 0.7f), 1.2f) { DashStyle = DashStyle.Dash }) g.DrawLine(p, plot.X, ty, plot.Right, ty);
            Draw.Text(g, UI.S("Đời ", "Age ") + a + " " + Stats.Time(tg[a]), Theme.F(8.5f, true), new Rectangle(plot.Right + 6, (int)ty - 9, LabW, 18), AgeColor(a), Draw.L);
        }

        // đường từng đời: nối các trận có lên tới đời đó (bỏ qua trận KHÔNG lên tới)
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int a = 2; a <= 4; a++) {
            Color c = AgeColor(a);
            using (var pen = new Pen(c, 2.2f) { LineJoin = LineJoin.Round }) {
                int last = -1;
                for (int i = 0; i < n; i++) {
                    int t1 = Items[i].Age[a];
                    if (t1 <= 0) continue;
                    if (last >= 0) g.DrawLine(pen, X(last), Y(Items[last].Age[a]), X(i), Y(t1));
                    last = i;
                }
            }
            for (int i = 0; i < n; i++) {
                int t = Items[i].Age[a];
                if (t <= 0) continue;
                float r = i == sel || i == hot ? 5.5f : 3.5f;
                using (var b = new SolidBrush(i == sel ? c : Theme.Card)) g.FillEllipse(b, X(i) - r, Y(t) - r, 2 * r, 2 * r);
                using (var pen = new Pen(c, 2f)) g.DrawEllipse(pen, X(i) - r, Y(t) - r, 2 * r, 2 * r);
            }
        }
        for (int i = 0; i < n; i++)
            if (n <= 14 || i % ((n + 13) / 14) == 0 || i == sel || i == hot)
                Draw.Text(g, Items[i].Start.ToString("dd/MM"), Theme.F(8f, i == sel || i == hot), new Rectangle((int)X(i) - 30, plot.Bottom + 6, 60, 16),
                    i == sel || i == hot ? Theme.Text : Theme.Text3, Draw.C);

        // ô thông tin khi trỏ chuột vào một trận
        if (hot >= 0) Tip(g, Items[hot], X(hot), plot, slot);
    }

    // "15:22  (+6:22)": mốc và chênh lệch so với mục tiêu
    static string TipVal(int t, int target) { return Stats.Time(t) + (t > 0 ? "  (" + (t <= target ? "-" : "+") + Stats.Time(Math.Abs(t - target)) + ")" : ""); }

    void Tip(Graphics g, MatchRec m, float x, Rectangle plot, float slot)
    {
        Font fT = Theme.F(9f, true), fR = Theme.F(9f), fV = Theme.F(9f, true);
        string head = m.Start.ToString("dd/MM HH:mm") + " · " + Stats.Civ(m.Civ);
        string foes = string.Join(", ", m.Enemies.Select(e => Stats.Civ(e.Key)).ToArray());
        string sub = (foes.Length > 0 ? UI.S("đấu ", "vs ") + foes : "") + (m.Won ? UI.S(" · Thắng", " · Won") : m.Lost ? UI.S(" · Thua", " · Lost") : "");
        int[] mt = Stats.Target[m.D3kt != 0 ? 1 : 0];
        int labW = 0, valW = 0;
        for (int a = 2; a <= 4; a++) {
            labW = Math.Max(labW, TextRenderer.MeasureText(UI.S("Đời ", "Age ") + a, fR).Width);
            valW = Math.Max(valW, TextRenderer.MeasureText(TipVal(m.Age[a], mt[a]), fV).Width);
        }
        int w = Math.Max(28 + labW + 10 + valW + 14, Math.Max(TextRenderer.MeasureText(head, fT).Width, TextRenderer.MeasureText(sub, Theme.F(8.5f)).Width) + 24);
        int h = 12 + 20 + (sub.Length > 0 ? 18 : 0) + 3 * 22 + 8;
        int bx = (int)(x + Math.Min(slot, 60) / 2 + 8);
        if (bx + w > Width - 6) bx = (int)(x - Math.Min(slot, 60) / 2 - 8 - w);
        if (bx < 6) bx = 6;
        int by = plot.Y + 4;
        var box = new Rectangle(bx, by, w, h);
        using (var sh = new SolidBrush(Color.FromArgb(Theme.Dark ? 90 : 30, 0, 0, 0))) g.FillRectangle(sh, box.X + 2, box.Y + 3, box.Width, box.Height);
        Theme.Box(g, box, Theme.Flyout, Theme.CtrlBorder, 6);
        int y = by + 10;
        Draw.Text(g, head, fT, new Rectangle(bx + 12, y, w - 20, 20), Theme.Text, Draw.L); y += 20;
        if (sub.Length > 0) { Draw.Text(g, sub, Theme.F(8.5f), new Rectangle(bx + 12, y, w - 20, 18), Theme.Text2, Draw.L); y += 18; }
        y += 2;
        for (int a = 2; a <= 4; a++) {
            int t = m.Age[a];
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(AgeColor(a))) g.FillEllipse(b, bx + 13, y + 7, 8, 8);
            Draw.Text(g, UI.S("Đời ", "Age ") + a, fR, new Rectangle(bx + 28, y, labW + 6, 22), Theme.Text2, Draw.L);
            Color vc = t <= 0 ? Theme.Text3 : t <= mt[a] ? Draw.Good : t > mt[a] + 60 ? Draw.Bad : Theme.Text;
            Draw.Text(g, TipVal(t, mt[a]), fV, new Rectangle(bx + 28 + labW + 10, y, valW + 8, 22), vc, Draw.L);
            y += 22;
        }
    }
}

// chi tiết 1 trận: mốc lên đời, biểu đồ dân số + tài nguyên, nhận xét
class MatchDetail : CardView
{
    MatchRec m; List<Finding> finds = new List<Finding>(); List<MatchRec> all;
    const int TileH = 64, PopH = 190, ResH = 150, FindPad = 12;
    int findTop;
    public MatchDetail(int w) { Width = w; Height = 120; }
    int laidW;
    protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); if (Width != laidW) { laidW = Width; Height = Measure(); } }

    public void SetMatch(MatchRec match, List<MatchRec> allMatches)
    {
        m = match; all = allMatches;
        finds = m != null ? Stats.Analyze(m, all) : new List<Finding>();
        laidW = Width; Height = Measure();
        Invalidate();
    }

    int FindH(Finding f, int w)
    {
        int h1 = TextRenderer.MeasureText(f.Title, Theme.F(10f, true), new Size(w, 0), Draw.Wrap).Height;
        int h2 = TextRenderer.MeasureText(f.Detail ?? "", Theme.F(9f), new Size(w, 0), Draw.Wrap).Height;
        return h1 + h2 + 18;
    }
    int Measure()
    {
        if (m == null) return 120;
        findTop = 70 + TileH + 20 + PopH + 16 + ResH + 24;
        int h = findTop + 34, w = Width - Pad * 2 - 44;
        foreach (var f in finds) h += FindH(f, w) + 8;
        if (finds.Count == 0) h += 30;
        return h + Pad;
    }

    protected override void Paint2(Graphics g)
    {
        if (m == null) {
            Draw.Text(g, UI.S("Chọn một trận ở bảng trên để xem chi tiết.", "Pick a match in the table to see the details."), Theme.F(10f), new Rectangle(Pad, 0, Width - 2 * Pad, Height), Theme.Text3, Draw.L);
            return;
        }
        int w = Width - Pad * 2;
        // tiêu đề
        string foes = string.Join(", ", m.Enemies.Select(e => Stats.Civ(e.Key)).ToArray());
        string title = Stats.Civ(m.Civ) + (foes.Length > 0 ? UI.S(" đấu ", " vs ") + foes : "");
        Draw.Text(g, title, Theme.F(13f, true), new Rectangle(Pad, 14, w - 120, 26), Theme.Text, Draw.L);
        string sub = m.Start.ToString("dd/MM/yyyy HH:mm") + " · " + Stats.MapName(m.Map) + " · " + (m.D3kt != 0 ? "D3KT" : UI.S("Luật tự do", "Open rules"))
            + " · " + UI.S("dài ", "length ") + Stats.Time(m.Duration);
        Draw.Text(g, sub, Theme.F(9f), new Rectangle(Pad, 40, w - 120, 20), Theme.Text2, Draw.L);
        string res = m.Won ? UI.S("Thắng", "Won") : m.Lost ? UI.S("Thua", "Lost") : UI.S("Bỏ dở", "Unfinished");
        Color rc = m.Won ? Draw.Good : m.Lost ? Theme.Error : Theme.Text3;
        var rs = TextRenderer.MeasureText(res, Theme.F(10f, true));
        var rr = new Rectangle(Width - Pad - rs.Width - 22, 18, rs.Width + 22, 28);
        Theme.Box(g, rr, Theme.Mix(rc, Theme.Card, 0.18f), Color.Transparent, 14);
        Draw.Text(g, res, Theme.F(10f, true), rr, rc, Draw.C);

        // ô mốc: Đời 2, 3, 4, dân tối đa, giết được
        var hist = Stats.History(all, m);
        int[] tg = Stats.Target[m.D3kt != 0 ? 1 : 0];
        int tw = (w - 4 * 10) / 5, ty = 70;
        for (int k = 0; k < 5; k++) {
            var r = new Rectangle(Pad + k * (tw + 10), ty, tw, TileH);
            Theme.Box(g, r, Theme.Ctrl, Color.Transparent, 6);
            string cap, val, note = ""; Color nc = Theme.Text3;
            if (k < 3) {
                int a = k + 2, t = m.Age[a], avg = Stats.AvgAge(hist, a);
                cap = UI.S("Đời ", "Age ") + a; val = Stats.Time(t);
                if (t > 0 && avg > 0) { note = Stats.Diff(t - avg) + UI.S(" so với TB", " vs avg"); nc = t <= avg ? Draw.Good : Draw.Bad; }
                else if (t > 0) { note = UI.S("mục tiêu ", "target ") + Stats.Time(tg[a]); nc = t <= tg[a] ? Draw.Good : Theme.Text3; }
            } else if (k == 3) { cap = UI.S("Dân tối đa", "Peak pop"); val = m.MaxPop.ToString(); note = UI.S("giới hạn ", "cap ") + m.PopCap; }
            else { cap = UI.S("Giết được", "Kills"); val = m.KillCount.ToString(); note = UI.S("quân + nhà", "units + buildings"); }
            Draw.Text(g, cap, Theme.F(8.5f), new Rectangle(r.X + 12, r.Y + 6, tw - 16, 16), Theme.Text2, Draw.L);
            Draw.Text(g, val, Theme.F(14f, true), new Rectangle(r.X + 11, r.Y + 21, tw - 16, 24), Theme.Text, Draw.L);
            Draw.Text(g, note, Theme.F(8f), new Rectangle(r.X + 12, r.Y + 44, tw - 16, 16), nc, Draw.L);
        }

        // dân số theo thời gian
        int y0 = ty + TileH + 20;
        Draw.Text(g, UI.S("Dân số theo thời gian", "Population over time"), Theme.F(10f, true), new Rectangle(Pad, y0, 300, 22), Theme.Text, Draw.L);
        var leg = new Rectangle(Width - Pad - 260, y0, 260, 22);
        using (var b = new SolidBrush(Theme.Mix(Draw.Bad, Theme.Card, 0.3f))) g.FillRectangle(b, leg.X + 120, leg.Y + 6, 14, 10);
        Draw.Text(g, UI.S("bị chặn nhà", "housed"), Theme.F(8.5f), new Rectangle(leg.X + 140, leg.Y, 120, 22), Theme.Text2, Draw.L);
        using (var p = new Pen(Theme.Accent, 2f)) g.DrawLine(p, leg.X, leg.Y + 11, leg.X + 16, leg.Y + 11);
        Draw.Text(g, UI.S("dân", "population"), Theme.F(8.5f), new Rectangle(leg.X + 22, leg.Y, 90, 22), Theme.Text2, Draw.L);
        var pp = new Rectangle(Pad + 40, y0 + 30, w - 48, PopH - 52);
        float pmax = Math.Max(50, (float)Math.Ceiling(m.MaxPop / 25f) * 25);
        PlotFrame(g, pp, pmax, pmax <= 50 ? 10 : pmax <= 125 ? 25 : 50);
        foreach (var s in Stats.HousedSpans(m)) {
            float x1 = TX(pp, s[0]), x2 = Math.Max(TX(pp, s[1]), x1 + 2);
            using (var b = new SolidBrush(Theme.Mix(Draw.Bad, Theme.Card, 0.3f))) g.FillRectangle(b, x1, pp.Y, x2 - x1, pp.Height);
        }
        Line(g, pp, m.Pop, pmax, Theme.Accent, 2f);
        AgeMarks(g, pp);

        // tài nguyên đang có
        int y1 = y0 + PopH + 16;
        Draw.Text(g, UI.S("Tài nguyên trong kho", "Resources in stock"), Theme.F(10f, true), new Rectangle(Pad, y1, 300, 22), Theme.Text, Draw.L);
        string[] rn = { UI.S("thực", "food"), UI.S("gỗ", "wood"), UI.S("vàng", "gold"), UI.S("đá", "stone") };
        float[][] rv = { m.Food, m.Wood, m.Gold, m.Stone };
        var rcs = Draw.Res;
        int lx = Width - Pad - 4 * 72;
        for (int k = 0; k < 4; k++) {
            using (var p = new Pen(rcs[k], 2f)) g.DrawLine(p, lx + k * 72, y1 + 11, lx + k * 72 + 14, y1 + 11);
            Draw.Text(g, rn[k], Theme.F(8.5f), new Rectangle(lx + k * 72 + 18, y1, 52, 22), Theme.Text2, Draw.L);
        }
        var rp = new Rectangle(Pad + 40, y1 + 30, w - 48, ResH - 52);
        float rmax = 0; foreach (var a in rv) if (a.Length > 0) rmax = Math.Max(rmax, a.Max());
        rmax = Math.Max(500, (float)Math.Ceiling(rmax / 500) * 500);
        PlotFrame(g, rp, rmax, rmax <= 1000 ? 250 : rmax <= 2500 ? 500 : 1000);
        using (var p = new Pen(Theme.Text3) { DashStyle = DashStyle.Dot }) { float yy = rp.Bottom - 800f / rmax * rp.Height; if (rmax > 800) g.DrawLine(p, rp.X, yy, rp.Right, yy); }
        for (int k = 3; k >= 0; k--) Line(g, rp, rv[k], rmax, rcs[k], 1.6f);
        AgeMarks(g, rp);

        // nhận xét
        int fy = findTop;
        Draw.Text(g, UI.S("Cần cải thiện & làm tốt", "To improve & done well"), Theme.F(10.5f, true), new Rectangle(Pad, fy, w, 24), Theme.Text, Draw.L);
        fy += 34;
        if (finds.Count == 0)
            Draw.Text(g, UI.S("Trận quá ngắn hoặc chưa đủ số liệu để nhận xét.", "The match is too short to analyze."), Theme.F(9.5f), new Rectangle(Pad, fy, w, 22), Theme.Text3, Draw.L);
        int fw = w - 44;
        foreach (var f in finds) {
            int h = FindH(f, fw);
            var r = new Rectangle(Pad, fy, w, h);
            Theme.Box(g, r, f.Good ? Theme.Mix(Draw.Good, Theme.Card, 0.08f) : Theme.Mix(Draw.Bad, Theme.Card, 0.08f), Color.Transparent, 6);
            Theme.Pill(g, new RectangleF(r.X, r.Y + 8, 3, h - 16), f.Good ? Draw.Good : Draw.Bad);
            Theme.Glyph(g, f.Good ? "\uE73E" : "\uE7BA", 11f, new Rectangle(r.X + 10, r.Y + 8, 22, 22), f.Good ? Draw.Good : Draw.Bad);
            int h1 = TextRenderer.MeasureText(f.Title, Theme.F(10f, true), new Size(fw, 0), Draw.Wrap).Height;
            Draw.Text(g, f.Title, Theme.F(10f, true), new Rectangle(r.X + 38, r.Y + 9, fw, h1), Theme.Text, Draw.Wrap);
            Draw.Text(g, f.Detail ?? "", Theme.F(9f), new Rectangle(r.X + 38, r.Y + 9 + h1 + 1, fw, h - h1 - 10), Theme.Text2, Draw.Wrap);
            fy += h + 8;
        }
    }

    float TX(Rectangle p, int t) { return p.X + (float)t / Math.Max(1, m.Duration) * p.Width; }
    void PlotFrame(Graphics g, Rectangle p, float max, float stepY)
    {
        using (var pen = new Pen(Draw.Grid)) {
            for (float v = 0; v <= max + 0.01f; v += stepY) {
                float y = p.Bottom - v / max * p.Height;
                g.DrawLine(pen, p.X, y, p.Right, y);
                Draw.Text(g, Stats.Num(v), Theme.F(8f), new Rectangle(p.X - 46, (int)y - 8, 40, 16), Theme.Text3, Draw.R);
            }
        }
        int st = Draw.Step(m.Duration);
        for (int t = 0; t <= m.Duration; t += st) {
            float x = TX(p, t);
            Draw.Text(g, Stats.Time(t), Theme.F(8f), new Rectangle((int)x - 24, p.Bottom + 4, 48, 16), Theme.Text3, Draw.C);
        }
    }
    void Line(Graphics g, Rectangle p, float[] v, float max, Color c, float width)
    {
        if (v.Length < 2) return;
        var pts = new PointF[v.Length];
        for (int i = 0; i < v.Length; i++) pts[i] = new PointF(TX(p, m.T[i]), p.Bottom - Math.Min(v[i], max) / max * p.Height);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var pen = new Pen(c, width) { LineJoin = LineJoin.Round }) g.DrawLines(pen, pts);
    }
    void AgeMarks(Graphics g, Rectangle p)
    {
        for (int a = 2; a <= 4; a++) {
            if (m.Age[a] < 0) continue;
            float x = TX(p, m.Age[a]);
            using (var pen = new Pen(Theme.Text2) { DashStyle = DashStyle.Dash }) g.DrawLine(pen, x, p.Y, x, p.Bottom);
            string lab = UI.S("Đ", "A") + a;
            var s = TextRenderer.MeasureText(lab, Theme.F(8f, true));
            var r = new Rectangle((int)x - s.Width / 2 - 3, p.Y - 2, s.Width + 6, s.Height);
            using (var b = new SolidBrush(Theme.Card)) g.FillRectangle(b, r);
            Draw.Text(g, lab, Theme.F(8f, true), r, Theme.Text2, Draw.C);
        }
    }
}

// ---------------------------------------------------------------- trang Thống kê
class StatsPage : Panel
{
    readonly Func<string> gameDir;
    readonly ScrollHost host;
    readonly DropDown ddCiv, ddRule, ddCount;
    readonly KpiStrip kpi;
    readonly MatchTable table;
    readonly AgeChart chart;
    readonly MatchDetail detail;
    readonly InfoBar info;
    List<MatchRec> all = new List<MatchRec>();
    static readonly int[] Counts = { 10, 20, 50, 0 };

    public StatsPage(Func<string> gameDir, Size size, int pad)
    {
        this.gameDir = gameDir;
        Size = size; BackColor = Theme.Bg;
        Controls.Add(new Label { Text = UI.S("Thống kê", "Statistics"), Location = new Point(pad, 16), AutoSize = true, Font = Theme.Display(20f), ForeColor = Theme.Text, BackColor = Theme.Bg });
        host = new ScrollHost { Bounds = new Rectangle(pad, 72, Width - pad - 10, Height - 72), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        Controls.Add(host);
        int W = host.Inner;

        // bộ lọc + nút
        var bar = new Panel { Size = new Size(W, 34), BackColor = Theme.Bg };
        ddCiv = new DropDown(170) { Location = new Point(0, 1), BackColor = Theme.Bg };
        ddRule = new DropDown(150) { Location = new Point(180, 1), BackColor = Theme.Bg };
        ddCount = new DropDown(160) { Location = new Point(340, 1), BackColor = Theme.Bg };
        ddCiv.Items.Add(UI.S("Mọi dân tộc", "All civilizations"));
        for (int i = 1; i <= Stats.CivCount; i++) ddCiv.Items.Add(Stats.Civ(i));
        ddRule.Items.AddRange(new[] { UI.S("Mọi luật", "All rules"), "D3KT", UI.S("Luật tự do", "Open rules") });
        ddCount.Items.AddRange(new[] { UI.S("10 trận gần nhất", "Last 10 matches"), UI.S("20 trận gần nhất", "Last 20 matches"),
            UI.S("50 trận gần nhất", "Last 50 matches"), UI.S("Mọi trận", "All matches") });
        ddCiv.SelectedIndex = 0; ddRule.SelectedIndex = 0; ddCount.SelectedIndex = 0;
        EventHandler ch = delegate { Apply(null); };
        ddCiv.SelectedIndexChanged += ch; ddRule.SelectedIndexChanged += ch; ddCount.SelectedIndexChanged += ch;
        var btnOpen = new Btn(UI.S("Mở thư mục", "Open folder"), false) { Bounds = new Rectangle(W - 250, 0, 130, 34), Glyph = "\uE838", BackColor = Theme.Bg, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        btnOpen.Click += delegate {
            string d = Stats.Dir(gameDir());
            try { Directory.CreateDirectory(d); Process.Start("explorer.exe", "\"" + d + "\""); } catch { }
        };
        var btnRef = new Btn(UI.S("Làm mới", "Refresh"), false) { Bounds = new Rectangle(W - 110, 0, 110, 34), Glyph = "\uE72C", BackColor = Theme.Bg, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        btnRef.Click += delegate { Reload(); };
        bar.Controls.AddRange(new Control[] { ddCiv, ddRule, ddCount, btnOpen, btnRef });
        host.Add(bar, 0);

        info = host.Add(new InfoBar(W), 12);
        kpi = host.Add(new KpiStrip(W), 12);
        host.Add(new Section(UI.S("Các trận gần đây", "Recent matches"), W), 18);
        table = host.Add(new MatchTable(W), 6);
        chart = host.Add(new AgeChart(W), 12);
        host.Add(new Section(UI.S("Chi tiết trận", "Match details"), W), 18);
        detail = host.Add(new MatchDetail(W), 6);
        table.Picked += m => Select(m);
    }

    public void ScrollTo(int y) { host.ScrollTo(y); }
    public void Reload()
    {
        all = Stats.LoadAll(gameDir());
        Apply(null);
    }

    List<MatchRec> Filtered()
    {
        IEnumerable<MatchRec> q = all;
        if (ddCiv.SelectedIndex > 0) q = q.Where(m => m.Civ == ddCiv.SelectedIndex);
        if (ddRule.SelectedIndex == 1) q = q.Where(m => m.D3kt != 0);
        if (ddRule.SelectedIndex == 2) q = q.Where(m => m.D3kt == 0);
        var list = q.ToList();
        int n = Counts[Math.Max(0, ddCount.SelectedIndex)];
        if (n > 0 && list.Count > n) list = list.Skip(list.Count - n).ToList();
        return list;
    }

    void Apply(MatchRec keep)
    {
        var list = Filtered();   // cũ → mới
        if (all.Count == 0) {
            string d = Stats.Dir(gameDir());
            info.Show(0, UI.S("Chưa có trận nào được ghi. Mod tự ghi số liệu mỗi trận dài hơn 1 phút vào thư mục " + d + ". Chơi xong 1 trận rồi bấm Làm mới.",
                              "No matches recorded yet. The mod records every match longer than 1 minute into " + d + ". Play a match, then click Refresh."));
        } else info.Show(0, null);

        // ô số liệu
        kpi.Titles[0] = UI.S("Trận đã ghi", "Matches recorded");
        kpi.Values[0] = list.Count.ToString();
        int won = list.Count(m => m.Won), fin = list.Count(m => m.Won || m.Lost);
        kpi.Subs[0] = fin > 0 ? UI.S("Thắng " + won + "/" + fin + " (" + (won * 100 / fin) + "%)", "Won " + won + "/" + fin + " (" + (won * 100 / fin) + "%)") : "";
        kpi.SubColors[0] = Color.Empty;
        for (int a = 2; a <= 4; a++) {
            var v = list.Where(m => m.Age[a] > 0).ToList();
            kpi.Titles[a - 1] = UI.S("Trung bình lên Đời ", "Average Age ") + a;
            kpi.Values[a - 1] = v.Count > 0 ? Stats.Time((int)v.Average(m => m.Age[a])) : "—";
            kpi.SubColors[a - 1] = Color.Empty;
            if (v.Count >= 4) {   // xu hướng: nửa mới so với nửa cũ
                int h = v.Count / 2;
                int old = (int)v.Take(h).Average(m => m.Age[a]), nw = (int)v.Skip(v.Count - h).Average(m => m.Age[a]);
                kpi.Subs[a - 1] = (nw <= old ? UI.S("Nhanh hơn ", "Faster by ") : UI.S("Chậm hơn ", "Slower by ")) + Stats.Time(Math.Abs(nw - old))
                    + UI.S(" so với trước", " than before");
                kpi.SubColors[a - 1] = nw <= old ? Draw.Good : Draw.Bad;
            } else kpi.Subs[a - 1] = v.Count > 0 ? UI.S("tốt nhất ", "best ") + Stats.Time(v.Min(m => m.Age[a])) : UI.S("chưa có số liệu", "no data yet");
        }
        kpi.Invalidate();

        var newest = list.AsEnumerable().Reverse().ToList();
        table.SetItems(newest);
        chart.Items = list;
        MatchRec sel = keep != null && list.Contains(keep) ? keep : table.Selected != null && list.Contains(table.Selected) ? table.Selected : newest.FirstOrDefault();
        Select(sel);
    }

    void Select(MatchRec m)
    {
        table.Selected = m; chart.Selected = m;
        table.Invalidate(); chart.Invalidate();
        detail.SetMatch(m, all);
        host.Reflow();
    }
}
