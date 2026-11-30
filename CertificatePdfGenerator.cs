#pragma warning disable CS0618, CA1416, CA1422

using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Pdf;
using Android.OS;
using Android.Print;
using Android.Views;
using Android.Webkit;
using System;
using System.IO;
using System.Linq;
using System.Net;

namespace HalaqaAttendance;

public sealed class CertificateData
{
    public string StudentName { get; set; } = "";
    public string HalaqaName { get; set; } = "";
    public string SheikhName { get; set; } = "";
    public string RankTitle { get; set; } = "🥇 المركز الأول";
    public string BodyText { get; set; } = "";
    public string PeriodText { get; set; } = "";
    public string VersesText { get; set; } = "";
    public string AttendanceText { get; set; } = "";
    public string HijriDate { get; set; } = "";
    public string GregorianDate { get; set; } = "";
    public string CompletedSurah { get; set; } = "";
    public bool WhiteBackground { get; set; } = false;
}

public static class CertificatePdfGenerator
{
    public const string DefaultTemplateName = "القالب الافتراضي (الأخضر والذهبي)";

    public const string DefaultHtmlTemplate = @"<!DOCTYPE html>
<html lang=""ar"" dir=""rtl"">
<head>
<meta charset=""UTF-8"">
<style>
  @page { size: A4 landscape; margin: 0; }
  * { box-sizing: border-box; }
  html, body {
    margin: 0;
    padding: 0;
    width: 842px;
    height: 595px;
    overflow: hidden;
    font-family: ""Amiri"", ""Traditional Arabic"", ""Sakkal Majalla"", ""Segoe UI"", Tahoma, Arial, sans-serif;
    background: {لون_الخلفية};
    color: #1E293B;
  }
  .cert-page {
    width: 842px;
    height: 595px;
    background: {لون_الخلفية};
    position: relative;
    padding: 22px;
    display: flex;
    flex-direction: column;
    justify-content: space-between;
  }
  .outer-frame {
    position: absolute;
    top: 14px; left: 14px; right: 14px; bottom: 14px;
    border: 3.5px solid #1B5E20;
  }
  .inner-frame {
    position: absolute;
    top: 21px; left: 21px; right: 21px; bottom: 21px;
    border: 1.5px solid #C5A059;
  }
  .corner {
    position: absolute;
    width: 26px;
    height: 26px;
    border: 3px solid #C5A059;
  }
  .corner.tl { top: 18px; left: 18px; border-right: none; border-bottom: none; }
  .corner.tr { top: 18px; right: 18px; border-left: none; border-bottom: none; }
  .corner.bl { bottom: 18px; left: 18px; border-right: none; border-top: none; }
  .corner.br { bottom: 18px; right: 18px; border-left: none; border-top: none; }
  .watermark {
    position: absolute;
    top: 50%;
    left: 50%;
    width: 250px;
    height: 250px;
    transform: translate(-50%, -50%) rotate(45deg);
    border: 16px solid rgba(27, 94, 32, 0.04);
  }
  .cert-inner {
    position: relative;
    z-index: 2;
    height: 100%;
    padding: 16px 34px 14px;
    display: flex;
    flex-direction: column;
    justify-content: space-between;
    text-align: center;
  }
  .top-verse {
    font-size: 16px;
    font-weight: 700;
    color: #1B5E20;
  }
  .halaqa-pill {
    display: inline-block;
    margin-top: 6px;
    padding: 3px 18px;
    border-radius: 99px;
    background: rgba(27, 94, 32, 0.08);
    border: 1px solid rgba(27, 94, 32, 0.25);
    color: #1B5E20;
    font-size: 15px;
    font-weight: 700;
  }
  .main-title {
    font-size: 35px;
    font-weight: 800;
    color: #1B5E20;
    margin: 4px 0 0 0;
    line-height: 1.2;
  }
  .gold-divider {
    display: flex;
    align-items: center;
    justify-content: center;
    gap: 10px;
    margin-top: 4px;
    color: #B68B3A;
    font-size: 13px;
  }
  .gold-divider span.line {
    width: 130px;
    height: 1.5px;
    background: #C5A059;
  }
  .intro-line {
    font-size: 16.5px;
    color: #334155;
    margin: 4px 0 2px;
  }
  .student-name {
    font-size: 30px;
    font-weight: 800;
    color: #0F172A;
    margin: 2px 0 6px;
    padding: 2px 24px;
    display: inline-block;
    border-bottom: 2px solid #C5A059;
  }
  .rank-badge {
    display: inline-block;
    background: #1B5E20;
    color: #FFFDF7;
    padding: 4px 20px;
    border-radius: 99px;
    font-size: 14.5px;
    font-weight: 700;
    border: 1px solid #C5A059;
    margin-bottom: 6px;
  }
  .body-text {
    font-size: 16px;
    line-height: 1.65;
    color: #334155;
    max-width: 660px;
    margin: 0 auto;
  }
  .stats-strip {
    display: flex;
    justify-content: space-around;
    align-items: center;
    background: rgba(27, 94, 32, 0.05);
    border: 1px solid rgba(197, 160, 89, 0.55);
    border-radius: 10px;
    padding: 9px 14px;
    margin: 6px 12px;
  }
  .stat-cell {
    flex: 1;
    text-align: center;
    border-left: 1px solid rgba(197, 160, 89, 0.4);
    padding: 0 8px;
  }
  .stat-cell:last-child { border-left: none; }
  .stat-k { font-size: 11.5px; color: #64748B; display: block; }
  .stat-v { font-size: 14px; font-weight: 700; color: #1B5E20; margin-top: 2px; display: block; }
  .cert-footer {
    display: flex;
    justify-content: space-between;
    align-items: center;
    padding: 2px 24px 0;
  }
  .sig-block { width: 220px; text-align: center; }
  .sig-label { font-size: 13px; color: #64748B; }
  .sig-val { font-size: 16px; font-weight: 700; color: #1E293B; margin-top: 3px; }
  .sig-line { width: 150px; height: 1px; background: #94A3B8; margin: 6px auto 0; }
  .seal {
    width: 74px;
    height: 74px;
    border-radius: 50%;
    border: 2px double #C5A059;
    background: rgba(197, 160, 89, 0.08);
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    color: #9E7628;
    font-size: 11px;
    font-weight: 700;
    line-height: 1.3;
  }
</style>
</head>
<body>
  <div class=""cert-page"">
    <div class=""outer-frame""></div>
    <div class=""inner-frame""></div>
    <div class=""corner tl""></div>
    <div class=""corner tr""></div>
    <div class=""corner bl""></div>
    <div class=""corner br""></div>
    <div class=""watermark""></div>
    <div class=""cert-inner"">
      <div>
        <div class=""top-verse"">«خَيْرُكُمْ مَنْ تَعَلَّمَ الْقُرْآنَ وَعَلَّمَهُ»</div>
        <div class=""halaqa-pill"">{اسم_الحلقة}</div>
        <h1 class=""main-title"">شهادة شكر وتقدير</h1>
        <div class=""gold-divider""><span class=""line""></span><span>❖</span><span class=""line""></span></div>
      </div>
      <div>
        <div class=""intro-line"">تتقدّم إدارة الحلقة بخالص الشكر والتقدير للطالب المتميّز:</div>
        <div class=""student-name"">{اسم_الطالب}</div><br>
        <div class=""rank-badge"">{اللقب}</div>
        <p class=""body-text"">{نص_التكريم}</p>
      </div>
      <div class=""stats-strip"">
        <div class=""stat-cell"">
          <span class=""stat-k"">📅 الفترة الزمنية</span>
          <span class=""stat-v"">{الفترة}</span>
        </div>
        <div class=""stat-cell"">
          <span class=""stat-k"">📖 مقدار الإنجاز</span>
          <span class=""stat-v"">{عدد_الآيات}</span>
        </div>
        <div class=""stat-cell"">
          <span class=""stat-k"">✅ المواظبة والحضور</span>
          <span class=""stat-v"">{نسبة_الحضور}</span>
        </div>
      </div>
      <div class=""cert-footer"">
        <div class=""sig-block"">
          <div class=""sig-label"">معلم / شيخ الحلقة</div>
          <div class=""sig-val"">{شيخ_الحلقة}</div>
          <div class=""sig-line""></div>
        </div>
        <div class=""seal"">
          <span>حفظ ومراجعة</span>
          <span>★ ★ ★</span>
          <span>إتقان</span>
        </div>
        <div class=""sig-block"">
          <div class=""sig-label"">تاريخ الإصدار</div>
          <div class=""sig-val"">{التاريخ_الهجري}</div>
          <div class=""sig-line""></div>
        </div>
      </div>
    </div>
  </div>
</body>
</html>";

    public static string RenderHtml(string templateHtml, CertificateData data)
    {
        string html = string.IsNullOrWhiteSpace(templateHtml) ? DefaultHtmlTemplate : templateHtml;
        string bgHex = data.WhiteBackground ? "#FFFFFF" : "#FCF9F2";
        string body = string.IsNullOrWhiteSpace(data.BodyText)
            ? "وذلك نظير اجتهاده المبارك، وتفوّقه في مقدار الحفظ والمراجعة وإتقان التلاوة خلال الفترة المحددة، سائلين الله له دوام التوفيق وأن يجعل القرآن العظيم ربيع قلبه ونور صدره."
            : data.BodyText;

        string Enc(string? v) => WebUtility.HtmlEncode(v ?? "");

        return html
            .Replace("{لون_الخلفية}", bgHex)
            .Replace("{اسم_الطالب}", Enc(data.StudentName))
            .Replace("{اسم_الحلقة}", Enc(string.IsNullOrWhiteSpace(data.HalaqaName) ? "الحلقة القرآنية" : data.HalaqaName))
            .Replace("{شيخ_الحلقة}", Enc(string.IsNullOrWhiteSpace(data.SheikhName) ? "شيخ الحلقة" : data.SheikhName))
            .Replace("{اللقب}", Enc(data.RankTitle))
            .Replace("{نص_التكريم}", Enc(body))
            .Replace("{الفترة}", Enc(data.PeriodText))
            .Replace("{عدد_الآيات}", Enc(data.VersesText))
            .Replace("{نسبة_الحضور}", Enc(data.AttendanceText))
            .Replace("{التاريخ_الهجري}", Enc(data.HijriDate))
            .Replace("{التاريخ_الميلادي}", Enc(data.GregorianDate))
            .Replace("{السورة_المتممة}", Enc(data.CompletedSurah));
    }

    public static void GeneratePdfFromHtml(
        Activity activity,
        string renderedHtml,
        string studentName,
        Action<Android.Net.Uri?, string> onSuccess,
        Action<string> onError)
    {
        try
        {
            WebView.EnableSlowWholeDocumentDraw();
        }
        catch { }

        const int renderW = 842;
        const int renderH = 595;

        var webView = new WebView(activity);
        webView.SetLayerType(LayerType.Software, null);
        webView.SetBackgroundColor(Color.White);
        webView.Settings.JavaScriptEnabled = false;
        webView.Settings.LoadWithOverviewMode = false;
        webView.Settings.UseWideViewPort = true;
        webView.SetInitialScale(100);

        var decor = activity.Window?.DecorView as ViewGroup;
        Android.Widget.FrameLayout? host = null;
        if (decor != null)
        {
            host = new Android.Widget.FrameLayout(activity)
            {
                LayoutParameters = new ViewGroup.LayoutParams(renderW, renderH)
            };
            host.TranslationX = -4000f;
            host.Alpha = 0.01f;
            host.AddView(webView, new Android.Widget.FrameLayout.LayoutParams(renderW, renderH));
            decor.AddView(host);
        }

        int wSpec = View.MeasureSpec.MakeMeasureSpec(renderW, MeasureSpecMode.Exactly);
        int hSpec = View.MeasureSpec.MakeMeasureSpec(renderH, MeasureSpecMode.Exactly);
        webView.Measure(wSpec, hSpec);
        webView.Layout(0, 0, renderW, renderH);

        void Cleanup()
        {
            try
            {
                if (host != null && decor != null) decor.RemoveView(host);
            }
            catch { }
            try { webView.Destroy(); } catch { }
        }

        bool completed = false;
        webView.SetWebViewClient(new CertRenderClient(() =>
        {
            if (completed) return;
            completed = true;
            new Handler(Looper.MainLooper!).PostDelayed(() =>
            {
                try
                {
                    webView.Measure(wSpec, hSpec);
                    webView.Layout(0, 0, renderW, renderH);

                    using var doc = new PdfDocument();
                    var pageInfo = new PdfDocument.PageInfo.Builder(renderW, renderH, 1).Create();
                    var page = doc.StartPage(pageInfo);
                    var canvas = page.Canvas!;
                    canvas.DrawColor(Color.White);
                    webView.Draw(canvas);
                    doc.FinishPage(page);

                    using var ms = new MemoryStream();
                    doc.WriteTo(ms);
                    byte[] pdfBytes = ms.ToArray();

                    string safeName = string.Concat((studentName ?? "Student").Select(ch => char.IsLetterOrDigit(ch) ? ch : '_'));
                    string fileName = $"Halaqa_Cert_{safeName}_{DateTime.Now:yyyy-MM-dd}.pdf";
                    var (uri, displayPath) = FileExportHelper.SaveToDownloads(activity, fileName, "application/pdf", pdfBytes);

                    Cleanup();
                    onSuccess(uri, displayPath);
                }
                catch (Exception ex)
                {
                    Cleanup();
                    onError(ex.Message);
                }
            }, 400);
        }));

        webView.LoadDataWithBaseURL(null, renderedHtml, "text/html", "UTF-8", null);
    }

    public static void PrintWithAndroidPrintManager(Activity activity, WebView loadedWebView, string studentName)
    {
        try
        {
            var printMgr = activity.GetSystemService(Context.PrintService) as PrintManager;
            if (printMgr == null) return;
            string jobName = $"شهادة_{studentName}";
            var adapter = loadedWebView.CreatePrintDocumentAdapter(jobName);
            var attrs = new PrintAttributes.Builder()
                .SetMediaSize(PrintAttributes.MediaSize.IsoA4!.AsLandscape()!)
                .SetMinMargins(PrintAttributes.Margins.NoMargins!)
                .Build();
            printMgr.Print(jobName, adapter, attrs);
        }
        catch { }
    }

    private sealed class CertRenderClient : WebViewClient
    {
        private readonly Action _onFinished;
        public CertRenderClient(Action onFinished) => _onFinished = onFinished;

        public override void OnPageFinished(WebView? view, string? url)
        {
            base.OnPageFinished(view, url);
            _onFinished();
        }
    }
}
