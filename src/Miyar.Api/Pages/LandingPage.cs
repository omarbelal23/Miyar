using System.Net;
using Miyar.Application.Localization;

namespace Miyar.Api.Pages;

/// <summary>
/// The page at "/". It exists because an API root that returns 404 reads like a broken deployment,
/// and because the product has to introduce itself in Arabic first.
/// It is server-rendered HTML with no JavaScript and no frontend build.
/// </summary>
public static class LandingPage
{
    public static string Render(Language language, string? sampleQrToken, bool exposeDocs = false)
    {
        var isArabic = language == Language.Ar;
        var dir = isArabic ? "rtl" : "ltr";
        var culture = isArabic ? "ar" : "en";
        var otherLanguage = isArabic ? "en" : "ar";

        string T(string ar, string en) => isArabic ? ar : en;

        var docsCards = exposeDocs
            ? string.Concat(
                "      <a class=\"card\" href=\"/scalar/v1\">\n",
                "        <span class=\"card-title\">", T("توثيق الـ API", "API documentation"), "</span>\n",
                "        <span class=\"card-text\">", T("كل المسارات، مع إمكانية إرسال أي طلب من المتصفح بعد تسجيل الدخول.", "Every route, with a built-in client to send any request after signing in."), "</span>\n",
                "        <span class=\"card-go\">", T("افتح التوثيق", "Open the docs"), " →</span>\n",
                "      </a>\n",
                "      <a class=\"card\" href=\"/openapi/v1.json\">\n",
                "        <span class=\"card-title\">", T("وصف OpenAPI", "OpenAPI document"), "</span>\n",
                "        <span class=\"card-text\">", T("الملف الذي يقرأه أي عميل أو أداة لتوليد كود العميل.", "The document any client or code generator reads."), "</span>\n",
                "        <span class=\"card-go\">/openapi/v1.json →</span>\n",
                "      </a>\n")
            : string.Empty;

        var sampleLink = sampleQrToken is null
            ? string.Empty
            : $"""
                  <a class="card" href="/equipment/{WebUtility.HtmlEncode(sampleQrToken)}">
                    <span class="card-title">{T("بطاقة جهاز بالـ QR", "A device QR page")}</span>
                    <span class="card-text">{T("الصفحة التي يفتحها الموبايل عند مسح كود الجهاز، بالعربي والإنجليزي.", "What a phone opens when it scans a device code, in both languages.")}</span>
                    <span class="card-go">{T("افتح البطاقة", "Open the card")} →</span>
                  </a>
            """;

        return $$"""
<!DOCTYPE html>
<html lang="{{culture}}" dir="{{dir}}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>معيار · Miyar</title>
<style>
  :root { color-scheme: light; }
  * { box-sizing: border-box; }
  body {
    margin: 0; padding: 0;
    font-family: "Segoe UI", "Noto Naskh Arabic", Tahoma, system-ui, sans-serif;
    background: #f4f6f8; color: #16232e; line-height: 1.65;
  }
  .wrap { max-width: 880px; margin: 0 auto; padding: 32px 20px 56px; }
  header { display: flex; justify-content: space-between; align-items: center; gap: 16px; margin-bottom: 28px; }
  .brand { display: flex; align-items: baseline; gap: 10px; }
  .brand .ar { font-size: 26px; font-weight: 700; color: #0b6b5b; letter-spacing: .01em; }
  .brand .en { font-size: 14px; color: #5b6b7a; letter-spacing: .18em; text-transform: uppercase; }
  header a.lang { font-size: 13px; color: #5b6b7a; text-decoration: none; border: 1px solid #d7dee5; padding: 6px 12px; border-radius: 999px; }
  .hero { background: #fff; border-radius: 18px; padding: 34px 30px; box-shadow: 0 1px 2px rgba(16,32,48,.06), 0 10px 30px rgba(16,32,48,.07); }
  .hero h1 { margin: 0 0 10px; font-size: 30px; line-height: 1.35; letter-spacing: .01em; }
  .hero p { margin: 0; color: #46586a; font-size: 17px; max-width: 62ch; }
  .tag { display: inline-block; margin-bottom: 14px; padding: 4px 12px; border-radius: 999px; background: #e3f5ec; color: #0b6b5b; font-size: 13px; font-weight: 600; }
  h2 { font-size: 15px; letter-spacing: .04em; text-transform: uppercase; color: #5b6b7a; margin: 34px 0 12px; }
  .creds { display: flex; flex-wrap: wrap; gap: 12px; }
  .cred { flex: 1 1 240px; background: #fff; border: 1px solid #e6ebf0; border-radius: 12px; padding: 14px 16px; }
  .cred span { display: block; font-size: 12px; color: #6b7b8a; letter-spacing: .03em; }
  .cred code { font-size: 16px; font-family: ui-monospace, "Cascadia Code", Menlo, monospace; }
  .note { margin-top: 10px; font-size: 13px; color: #6b7b8a; }
  .links { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: 12px; }
  a.card { display: block; background: #fff; border: 1px solid #e6ebf0; border-radius: 12px; padding: 16px 18px; text-decoration: none; color: inherit; transition: border-color .15s ease, transform .15s ease; }
  a.card:hover { border-color: #0b6b5b; transform: translateY(-1px); }
  .card-title { display: block; font-weight: 600; margin-bottom: 4px; }
  .card-text { display: block; font-size: 14px; color: #5b6b7a; }
  .card-go { display: block; margin-top: 10px; font-size: 13px; color: #0b6b5b; }
  footer { margin-top: 36px; font-size: 13px; color: #6b7b8a; text-align: center; }
  .org-mark { width: 34px; height: 34px; object-fit: contain; }
  .org-line { display: flex; align-items: center; gap: 9px; margin-bottom: 8px; }
  .org-line .org-name { font-size: 11px; line-height: 1.35; color: #5b6b7a; }
  .org-line .org-name b { display: block; color: #0b6b5b; font-weight: 700; }
</style>
</head>
<body>
  <div class="wrap">
    <header>
      <div class="org-line"><img class="org-mark" src="/aoi-logo.png" alt="الهيئة العربية للتصنيع" /><span class="org-name"><b>الهيئة العربية للتصنيع</b>مصنع الطائرات · قطاع الجودة · الإدارة العامة للمعامل</span></div>
      <div class="brand">
        <span class="ar">معيار</span>
        <span class="en">Miyar</span>
      </div>
      <a class="lang" href="?lang={{otherLanguage}}">{{T("English", "العربية")}}</a>
    </header>

    <section class="hero">
      <span class="tag">{{T("نظام إدارة المعايرة", "Calibration management")}}</span>
      <h1>{{T("معيار: معمل لا يضيع فيه جهاز، ولا تنتهي فيه شهادة بلا تنبيه", "Miyar: no device goes missing, and no certificate lapses unnoticed")}}</h1>
      <p>
        {{T(
          "معيار يمسك دورة المعايرة كاملة: الجهاز في الحصر، ومعايرته، وشهادته، وتاريخ الاستحقاق القادم، وأثر كل تعديل باسم صاحبه. يطبع سجل الحصر وخطة المعايرة والشهادات، وينبّه قبل انتهاء الشهادة لا بعده.",
          "Miyar holds the whole calibration cycle: the device on the register, its calibration, its certificate, the next due date, and every edit with the name behind it. It prints the register, the plan and the certificates, and warns before a certificate lapses, not after.")}}
      </p>
    </section>

    <h2>{{T("الوصول", "Access")}}</h2>
    <p class="note">
      {{T(
        "النظام مغلق: الدخول بحساب شخصي يُنشأ من داخل التطبيق، ولا تُنشر بيانات الدخول على هذه الصفحة.",
        "This instance is closed: accounts are created inside the app by an administrator, and sign-in details are never published on this page.")}}
    </p>

    <h2>{{T("الروابط", "Where to go")}}</h2>
    <div class="links">
      <a class="card" href="/app/">
        <span class="card-title">{{T("افتح التطبيق", "Open the app")}}</span>
        <span class="card-text">{{T("واجهة الاستخدام الكاملة: تسجيل الدخول، الأقسام، الأجهزة، والمعايرة القادمة.", "The full interface: sign in, departments, devices and what is due for calibration.")}}</span>
        <span class="card-go">{{T("افتح التطبيق", "Open the app")}} →</span>
      </a>
      {{docsCards}}
{{sampleLink}}
    </div>

    <footer>
      <div class="org-line" style="justify-content:center">
        <img class="org-mark" src="/aoi-logo.png" alt="الهيئة العربية للتصنيع" />
        <span class="org-name"><b>الهيئة العربية للتصنيع</b>مصنع الطائرات · قطاع الجودة · الإدارة العامة للمعامل</span>
      </div>
      {{T(
        "معيار · كل رقم في هذه الشاشة وفي المطبوعات من سجل الحصر وخطة المعايرة نفسيهما.",
        "Miyar · every figure on this page and on the printed forms comes from the register and the plan themselves.")}}
    </footer>
  </div>
</body>
</html>
""";
    }
}
