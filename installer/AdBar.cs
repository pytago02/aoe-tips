// DẢI QUẢNG CÁO trả tiền theo lượt hiển thị (AdsJumbo) ở cạnh dưới vùng nội dung của bộ cài.
// Hiện trang quảng cáo https://adsjumbo.com/ad.php?size=320x50&app=<mã> bằng WebView2 (Edge có sẵn trong Windows),
// đúng cách AdsJumbo hướng dẫn cho ứng dụng WinForms. KHÔNG dùng SDK DLL của AdsJumbo.
// Mã ứng dụng lấy từ sponsor.txt trên GitHub (adsjumbo_app=...), nên bật / tắt / đổi mã KHÔNG cần build lại.
// Chưa có mã, máy KHÔNG có WebView2, mất mạng hoặc hết quảng cáo thì dải này ẩn, bộ cài hiển thị như cũ.
// Bấm vào quảng cáo thì mở bằng trình duyệt mặc định. KHÔNG bao giờ hiện trong game.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

// thư viện WebView2 (của Microsoft, có chữ ký số) được nhúng trong exe để bộ cài vẫn là 1 file
static class WebView2Libs
{
    static bool hooked;
    public static void Hook()
    {
        if (hooked) return; hooked = true;
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
            string n = new AssemblyName(e.Name).Name;
            if (n != "Microsoft.Web.WebView2.Core" && n != "Microsoft.Web.WebView2.WinForms") return null;
            byte[] b = Res(n + ".dll");
            return b == null ? null : Assembly.Load(b);
        };
    }

    static byte[] Res(string name)
    {
        using (var st = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) {
            if (st == null) return null;
            var b = new byte[st.Length]; int o = 0, r;
            while (o < b.Length && (r = st.Read(b, o, b.Length - o)) > 0) o += r;
            return b;
        }
    }

    public static string Data { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AoETipsMod"); } }

    // WebView2Loader.dll là DLL gốc (native), phải nằm trên đĩa: chép ra %LOCALAPPDATA%\AoETipsMod\wv2\<x86|x64>.
    // Mỗi lần chạy đều so với bản nhúng, khác thì ghi đè (KHÔNG nạp DLL lạ do người khác đặt vào).
    public static string LoaderDir()
    {
        string arch = Environment.Is64BitProcess ? "x64" : "x86";
        byte[] b = Res("WebView2Loader." + arch + ".dll");
        if (b == null) throw new FileNotFoundException("WebView2Loader");
        string dir = Path.Combine(Data, "wv2", arch), f = Path.Combine(dir, "WebView2Loader.dll");
        Directory.CreateDirectory(dir);
        bool same = false;
        try { if (File.Exists(f)) { var old = File.ReadAllBytes(f); same = old.Length == b.Length; for (int i = 0; same && i < b.Length; i++) same = old[i] == b[i]; } } catch { }
        if (!same) File.WriteAllBytes(f, b);
        return dir;
    }
}

// dải chứa banner: viền trên mảnh, banner ở giữa, chữ "Quảng cáo" nhỏ bên cạnh
class AdBar : Panel
{
    public const int H = 62;
    Size banner = new Size(320, 50);
    Control view;
    string started;
    public AdBar() { Height = H; BackColor = Theme.Bg; Visible = false; DoubleBuffered = true; }

    // bắt đầu hiện quảng cáo (gọi lại với cùng mã thì bỏ qua; mã rỗng thì ẩn)
    public void Start(string app, string size)
    {
        if (string.IsNullOrEmpty(app)) { Stop(); return; }
        if (app == started) return;
        Stop();
        started = app;
        if (size == "300x50") banner = new Size(300, 50); else banner = new Size(320, 50);
        string url = Environment.GetEnvironmentVariable("AOETIPS_AD_URL");   // để thử giao diện
        if (string.IsNullOrEmpty(url))
            url = "https://adsjumbo.com/ad.php?size=" + banner.Width + "x" + banner.Height + "&app=" + Uri.EscapeDataString(app);
        Visible = true;   // WebView2 cần cửa sổ cha đang hiện để khởi tạo
        try { AdHost.Start(this, url, banner); } catch { Fail(); }   // thiếu thư viện → ẩn
    }

    public void Stop()
    {
        started = null;
        if (view != null) { Controls.Remove(view); try { view.Dispose(); } catch { } view = null; }
        Visible = false;
    }

    internal void SetView(Control v) { view = v; Controls.Add(v); Place(); }
    internal void Fail() { if (IsDisposed) return; Stop(); }
    internal void NoAd() { if (IsDisposed) return; Visible = false; }      // hết quảng cáo: ẩn, giữ WebView để lần làm mới sau tự hiện lại
    internal void HasAd() { if (IsDisposed || started == null) return; Visible = true; }

    void Place() { if (view != null) view.Bounds = new Rectangle((Width - banner.Width) / 2, 7, banner.Width, banner.Height); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); Place(); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        using (var p = new Pen(Theme.CardBorder)) g.DrawLine(p, 0, 0, Width, 0);
        string lab = UI.S("Quảng cáo", "Ad");
        var f = Theme.F(7.5f);
        var sz = TextRenderer.MeasureText(lab, f);
        int x = (Width + banner.Width) / 2 + 8;
        TextRenderer.DrawText(g, lab, f, new Point(x, 7), Theme.Text3, TextFormatFlags.NoPrefix);
        if (view == null) {   // chế độ chụp ảnh: khung giữ chỗ
            var r = new Rectangle((Width - banner.Width) / 2, 7, banner.Width, banner.Height);
            using (var p = new Pen(Theme.Text3) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash }) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            TextRenderer.DrawText(g, "320 × 50", Theme.F(9f), r, Theme.Text3, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    // chế độ chụp ảnh: chỉ hiện khung giữ chỗ, KHÔNG tải gì
    public void Placeholder() { started = "shot"; Visible = true; Invalidate(); }
}

// mọi chỗ dùng kiểu của WebView2 nằm ở đây: thiếu thư viện thì lỗi xảy ra khi gọi Start và được bắt ở AdBar
static class AdHost
{
    public static async void Start(AdBar bar, string url, Size size)
    {
        try {
            CoreWebView2Environment.SetLoaderDllFolderPath(WebView2Libs.LoaderDir());
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(WebView2Libs.Data, "WebView2"), null);
            if (bar.IsDisposed) return;
            var wv = new WebView2 { Size = size, DefaultBackgroundColor = Theme.Bg };
            bar.SetView(wv);
            await wv.EnsureCoreWebView2Async(env);
            if (bar.IsDisposed) return;
            var c = wv.CoreWebView2;
            var st = c.Settings;
            st.AreDefaultContextMenusEnabled = false; st.AreDevToolsEnabled = false; st.IsZoomControlEnabled = false;
            st.IsStatusBarEnabled = false; st.AreBrowserAcceleratorKeysEnabled = false; st.IsPasswordAutosaveEnabled = false; st.IsGeneralAutofillEnabled = false;
            string home = url;
            // bấm quảng cáo: mở bằng trình duyệt mặc định, KHÔNG mở trong bộ cài
            c.NewWindowRequested += (s, e) => { e.Handled = true; Open(e.Uri); };
            c.NavigationStarting += (s, e) => { if (e.Uri != home && e.IsUserInitiated) { e.Cancel = true; Open(e.Uri); } };
            c.NavigationCompleted += (s, e) => { if (!e.IsSuccess) bar.Fail(); };
            // trang quảng cáo báo "loaded" (có quảng cáo) hoặc "noad" (hết quảng cáo)
            c.WebMessageReceived += (s, e) => {
                string m = null;
                try { m = e.TryGetWebMessageAsString(); } catch { }
                if (m == null) try { m = e.WebMessageAsJson; } catch { }
                if (m == null) return;
                if (m.Contains("noad")) bar.NoAd(); else if (m.Contains("loaded")) bar.HasAd();
            };
            c.Navigate(url);
        } catch { bar.Fail(); }
    }

    static void Open(string u)
    {
        Uri r;
        if (Uri.TryCreate(u, UriKind.Absolute, out r) && (r.Scheme == Uri.UriSchemeHttps || r.Scheme == Uri.UriSchemeHttp))
            try { Process.Start(r.AbsoluteUri); } catch { }
    }
}
