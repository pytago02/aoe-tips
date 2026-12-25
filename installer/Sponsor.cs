// Ô TÀI TRỢ ở cột trái của bộ cài. Nội dung lấy từ file sponsor.txt trên GitHub (nhánh main),
// nên đổi quảng cáo chỉ cần sửa file đó, KHÔNG cần build lại. Lưu đệm trong %APPDATA%\AoETipsMod\sponsor.txt
// để mở bộ cài là hiện ngay; mất mạng hoặc chưa có file thì ô này ẩn.
// Chỉ TẢI file về (GET), KHÔNG gửi thông tin gì của người dùng. Bấm vào ô thì mở link bằng trình duyệt mặc định.
//
// Định dạng sponsor.txt (UTF-8, mỗi dòng key=value, dòng bắt đầu bằng # là ghi chú):
//   enabled=1
//   label_vi=Tài trợ            label_en=Sponsored        (chữ nhỏ ở góc ô)
//   title_vi=...                title_en=...              (bắt buộc ít nhất title_vi hoặc title)
//   text_vi=...                 text_en=...               (1-2 dòng ngắn)
//   link=https://...                                       (bắt buộc, chỉ nhận https)
//   image=https://...png                                   (tuỳ chọn: logo vuông nhỏ, tối đa 200 KB)
//   adsjumbo_app=...                                       (tuỳ chọn: mã ứng dụng AdsJumbo → dải quảng cáo trả tiền theo lượt hiển thị, xem AdBar.cs)
//   adsjumbo_size=320x50                                   (tuỳ chọn: 320x50 hoặc 300x50)
// Ô tài trợ và dải AdsJumbo độc lập: có thể chỉ dùng một trong hai. enabled=0 chỉ tắt ô tài trợ.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Text;
using System.Windows.Forms;

class SponsorAd
{
    public string Label, Title, Text, Link, ImageUrl;
    public Image Logo;
}

class SponsorInfo
{
    public SponsorAd Card;          // ô tài trợ ở cột trái (null = ẩn)
    public string AdApp, AdSize;    // mã AdsJumbo (rỗng = KHÔNG hiện dải quảng cáo)
}

static class Sponsor
{
    public static string Url { get { return "https://raw.githubusercontent.com/" + Mod.Repo + "/main/sponsor.txt"; } }
    static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AoETipsMod"); } }
    static string CacheText { get { return Path.Combine(Dir, "sponsor.txt"); } }
    static string CacheImage { get { return Path.Combine(Dir, "sponsor_logo.bin"); } }
    // để chụp ảnh kiểm tra giao diện: đọc file sponsor từ đĩa thay cho GitHub
    static string TestFile { get { return Environment.GetEnvironmentVariable("AOETIPS_SPONSOR_FILE"); } }

    public static SponsorInfo Parse(string text)
    {
        var info = new SponsorInfo { AdApp = "", AdSize = "" };
        if (string.IsNullOrEmpty(text)) return info;
        var kv = new Dictionary<string, string>();
        foreach (var raw in text.Split('\n')) {
            string l = raw.Trim();
            if (l.Length == 0 || l[0] == '#') continue;
            int eq = l.IndexOf('=');
            if (eq > 0) kv[l.Substring(0, eq).Trim().ToLowerInvariant()] = l.Substring(eq + 1).Trim();
        }
        Func<string, string> G = k => {
            string v;
            if (kv.TryGetValue(k + (UI.En ? "_en" : "_vi"), out v) && v.Length > 0) return v;
            if (kv.TryGetValue(k + "_vi", out v) && v.Length > 0) return v;
            return kv.TryGetValue(k, out v) ? v : "";
        };
        string aj;
        if (kv.TryGetValue("adsjumbo_app", out aj) && System.Text.RegularExpressions.Regex.IsMatch(aj, "^[A-Za-z0-9_-]{1,64}$")) info.AdApp = aj;
        if (kv.TryGetValue("adsjumbo_size", out aj)) info.AdSize = aj;
        info.Card = ParseCard(kv, G);
        return info;
    }

    static SponsorAd ParseCard(Dictionary<string, string> kv, Func<string, string> G)
    {
        string en; if (kv.TryGetValue("enabled", out en) && en == "0") return null;
        var ad = new SponsorAd { Label = G("label"), Title = G("title"), Text = G("text"), Link = G("link"), ImageUrl = G("image") };
        if (ad.Label.Length == 0) ad.Label = UI.S("Tài trợ", "Sponsored");
        if (ad.Title.Length == 0 || !IsHttps(ad.Link)) return null;
        if (!IsHttps(ad.ImageUrl)) ad.ImageUrl = "";
        return ad;
    }

    static bool IsHttps(string u)
    {
        Uri r;
        return !string.IsNullOrEmpty(u) && Uri.TryCreate(u, UriKind.Absolute, out r) && r.Scheme == Uri.UriSchemeHttps;
    }

    static Image LoadImage(byte[] b)
    {
        if (b == null || b.Length == 0 || b.Length > 200 * 1024) return null;
        try { using (var ms = new MemoryStream(b)) using (var img = Image.FromStream(ms)) return new Bitmap(img); } catch { return null; }
    }

    // nội dung lần trước (KHÔNG cần mạng)
    public static SponsorInfo LoadCached()
    {
        try {
            string tf = TestFile;
            if (!string.IsNullOrEmpty(tf)) return Parse(File.Exists(tf) ? File.ReadAllText(tf, Encoding.UTF8) : "");
            if (!File.Exists(CacheText)) return Parse("");
            var info = Parse(File.ReadAllText(CacheText, Encoding.UTF8));
            var ad = info.Card;
            if (ad != null && ad.ImageUrl.Length > 0 && File.Exists(CacheImage)) ad.Logo = LoadImage(File.ReadAllBytes(CacheImage));
            return info;
        } catch { return Parse(""); }
    }

    // tải bản mới nhất từ GitHub (chạy nền). Trả về null nếu tắt / KHÔNG có / lỗi mạng (khi lỗi mạng thì giữ bản đệm)
    public static SponsorInfo Fetch(out bool ok)
    {
        ok = false;
        if (!string.IsNullOrEmpty(TestFile)) { ok = true; return LoadCached(); }
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2
        string text;
        using (var wc = new WebClient()) {
            wc.Headers[HttpRequestHeader.UserAgent] = "AoE-Tips-Installer";
            wc.Encoding = Encoding.UTF8;
            try { text = wc.DownloadString(Url + "?t=" + DateTime.UtcNow.Ticks / TimeSpan.TicksPerHour); }   // tránh bản đệm cũ quá 1 giờ
            catch (WebException ex) {
                var hr = ex.Response as HttpWebResponse;
                if (hr != null && hr.StatusCode == HttpStatusCode.NotFound) { ok = true; text = ""; }   // chưa có file: ẩn ô
                else return null;
            }
            if (text.Length > 8192) text = text.Substring(0, 8192);
            ok = true;
            try { Directory.CreateDirectory(Dir); File.WriteAllText(CacheText, text, Encoding.UTF8); } catch { }
            var info = Parse(text);
            var ad = info.Card;
            if (ad != null && ad.ImageUrl.Length > 0) {
                try {
                    byte[] b = wc.DownloadData(ad.ImageUrl);
                    ad.Logo = LoadImage(b);
                    if (ad.Logo != null) File.WriteAllBytes(CacheImage, b);
                } catch { }
            }
            return info;
        }
    }

    public static void Open(SponsorAd ad)
    {
        if (ad != null && IsHttps(ad.Link)) try { Process.Start(ad.Link); } catch { }
    }
}

// thẻ tài trợ nhỏ: logo (nếu có), tiêu đề, 1-2 dòng mô tả, chữ "Tài trợ" ở góc
class SponsorCard : FControl
{
    SponsorAd ad;
    readonly ToolTip tip = new ToolTip();
    public SponsorCard(int w) { Size = new Size(w, 78); Cursor = Cursors.Hand; Visible = false; }
    public SponsorAd Ad
    {
        get { return ad; }
        set { ad = value; Visible = ad != null; if (ad != null) tip.SetToolTip(this, ad.Link); Invalidate(); }
    }
    protected override void OnClick(EventArgs e) { base.OnClick(e); Sponsor.Open(ad); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        if (ad == null) return;
        Theme.Box(g, ClientRectangle, down ? Theme.NavSel : hover ? Theme.CardHover : Theme.Card, Theme.CardBorder, 6);
        int x = 10;
        if (ad.Logo != null) {
            var r = new Rectangle(10, (Height - 36) / 2, 36, 36);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            using (var p = Theme.Round(new RectangleF(r.X, r.Y, r.Width, r.Height), 6)) { g.SetClip(p); g.DrawImage(ad.Logo, r); g.ResetClip(); }
            x = 54;
        }
        int w = Width - x - 8;
        var lab = TextRenderer.MeasureText(ad.Label, Theme.F(7.5f));
        TextRenderer.DrawText(g, ad.Label, Theme.F(7.5f), new Point(Width - lab.Width - 4, 4), Theme.Text3, TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, ad.Title, Theme.F(9.5f, true), new Rectangle(x, 16, w, 20), Theme.Text,
            TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.Left);
        if (!string.IsNullOrEmpty(ad.Text))
            TextRenderer.DrawText(g, ad.Text, Theme.F(8.5f), new Rectangle(x, 36, w, 34), Theme.Text2,
                TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.TextBoxControl);
    }
}
