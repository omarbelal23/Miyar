using System.Net;
using Miyar.Application.Inspections;
using Miyar.Application.Localization;
using Miyar.Infrastructure.Formatting;

namespace Miyar.Api.Pages;

/// <summary>
/// The page the printed certificate points at. A government office, an auditor or a customer
/// holds the paper, types or scans the link, and reads whether the certificate stands - with no
/// account and no app. It is plain server-rendered HTML: it opens on any phone, needs no build
/// and no JavaScript, and it says out loud when a certificate is expired or a device is out of
/// service rather than leaving the reader to work it out from dates.
/// </summary>
public static class CertificateVerifyPage
{
    public static string Render(PublicCertificateDto certificate, Language language, DateTime nowUtc)
    {
        var isArabic = language == Language.Ar;
        var dir = isArabic ? "rtl" : "ltr";

        string T(string ar, string en) => isArabic ? ar : en;

        var expired = certificate.Passed && certificate.NextDueAtUtc is not null && certificate.NextDueAtUtc <= nowUtc;
        var (stateClass, stateText) = !certificate.Passed
            ? ("out", T("الجهاز خارج الخدمة حتى يُعاير من جديد", "Out of service until recalibrated"))
            : expired
                ? ("expired", T("الشهادة منتهية", "This certificate has expired"))
                : ("ok", T("الشهادة سارية", "This certificate is valid"));

        var rows = new (string Label, string Value)[]
        {
            (T("رقم الشهادة", "Certificate number"), certificate.CertificateNumber),
            (T("الجهاز", "Device"), certificate.DeviceLabel),
            (T("الرقم التسلسلي", "Serial number"), certificate.SerialNumber),
            (T("رقم القطعة", "Part number"), certificate.PartNumber),
            (T("القسم", "Department"), isArabic ? certificate.DepartmentNameAr : certificate.DepartmentNameEn),
            (T("الفاحص", "Inspector"), certificate.InspectorName),
            (T("تاريخ الفحص", "Inspected"), PrintedDate.Day(certificate.InspectedAtUtc)),
            (T("مدة الصلاحية", "Validity"), $"{certificate.ValidityDays} {T("يوم", "days")}"),
            (
                T("الاستحقاق القادم", "Next due"),
                certificate.Passed
                    ? certificate.NextDueAtUtc is null
                        ? T("غير محدد", "Not set")
                        : PrintedDate.Day(certificate.NextDueAtUtc.Value)
                    : T("لا تاريخ - يُعاير من جديد أولًا", "No date - recalibrate first")
            )
        };

        var body = string.Join(
            Environment.NewLine,
            rows.Select(r => $"""
                    <div class="row">
                      <dt>{WebUtility.HtmlEncode(r.Label)}</dt>
                      <dd dir="auto">{WebUtility.HtmlEncode(r.Value)}</dd>
                    </div>
                """));

        var otherLanguage = isArabic ? "en" : "ar";
        var otherLabel = isArabic ? "English" : "العربية";

        return $$"""
<!DOCTYPE html>
<html lang="{{(isArabic ? "ar" : "en")}}" dir="{{dir}}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{{WebUtility.HtmlEncode(certificate.CertificateNumber)}} · معيار · Miyar</title>
<style>
  :root { color-scheme: light; }
  * { box-sizing: border-box; }
  body {
    margin: 0; padding: 24px 16px 40px;
    font-family: "Segoe UI", "Noto Naskh Arabic", Tahoma, system-ui, sans-serif;
    background: #f4f6f8; color: #16232e; line-height: 1.5;
  }
  .card {
    max-width: 560px; margin: 0 auto; background: #fff; border-radius: 16px;
    box-shadow: 0 1px 2px rgba(16,32,48,.08), 0 8px 24px rgba(16,32,48,.08); overflow: hidden;
  }
  header { padding: 20px 22px 16px; border-bottom: 1px solid #e6ebf0; }
  .brand { display: flex; justify-content: space-between; align-items: baseline; gap: 12px; }
  .brand span:first-child { font-weight: 700; letter-spacing: .02em; color: #0b6b5b; }
  .brand a { font-size: 13px; color: #5b6b7a; text-decoration: none; }
  h1 { margin: 12px 0 4px; font-size: 22px; letter-spacing: .01em; }
  .sub { color: #5b6b7a; font-size: 14px; }
  .state { display: inline-block; margin-top: 12px; padding: 6px 12px; border-radius: 999px; font-size: 14px; font-weight: 700; }
  .state.ok { background: #e3f5ec; color: #0b6b5b; }
  .state.expired { background: #fff4dc; color: #8a5a00; }
  .state.out { background: #fde7e7; color: #a5231f; }
  dl { margin: 0; padding: 8px 22px 18px; }
  .row { display: flex; justify-content: space-between; gap: 16px; padding: 10px 0; border-bottom: 1px solid #f0f3f6; }
  .row:last-child { border-bottom: 0; }
  dt { color: #5b6b7a; font-size: 14px; }
  dd { margin: 0; font-weight: 600; text-align: end; }
  footer { padding: 14px 22px 20px; background: #f8fafb; border-top: 1px solid #e6ebf0; font-size: 13px; color: #5b6b7a; }
</style>
</head>
<body>
  <div class="card">
    <header>
      <div class="brand">
        <span>معيار · Miyar</span>
        <a href="?lang={{otherLanguage}}">{{otherLabel}}</a>
      </div>
      <h1 dir="auto">{{WebUtility.HtmlEncode(certificate.CertificateNumber)}}</h1>
      <div class="sub" dir="auto">{{WebUtility.HtmlEncode(certificate.DeviceLabel)}}</div>
      <div class="state {{stateClass}}">{{stateText}}</div>
    </header>
    <dl>
{{body}}
    </dl>
    <footer>{{T("هذه الصفحة تعرض ما هو مطبوع على الشهادة نفسها. للاستفسار: معمل المعايرة.", "This page shows what is printed on the certificate itself. For questions, contact the calibration lab.")}}</footer>
  </div>
</body>
</html>
""";
    }

    public static string RenderNotFound(string certificateNumber, Language language)
    {
        var isArabic = language == Language.Ar;

        return $$"""
<!DOCTYPE html>
<html lang="{{(isArabic ? "ar" : "en")}}" dir="{{(isArabic ? "rtl" : "ltr")}}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>معيار · Miyar</title>
<style>
  body { font-family: "Segoe UI", "Noto Naskh Arabic", Tahoma, system-ui, sans-serif; background: #f4f6f8; color: #16232e; margin: 0; padding: 40px 20px; }
  .card { max-width: 480px; margin: 0 auto; background: #fff; border-radius: 16px; padding: 24px; box-shadow: 0 8px 24px rgba(16,32,48,.08); }
  h1 { font-size: 20px; margin: 0 0 8px; }
  p { margin: 0 0 6px; color: #5b6b7a; }
  code { direction: ltr; unicode-bidi: isolate; font-size: 13px; }
</style>
</head>
<body>
  <div class="card">
    <h1>{{(isArabic ? "لا توجد شهادة بهذا الرقم" : "No certificate with that number")}}</h1>
    <p><code>{{WebUtility.HtmlEncode(certificateNumber)}}</code></p>
    <p>{{(isArabic ? "راجع الرقم المطبوع على الشهادة. إن كان صحيحًا، فالشهادة لم تُسجَّل في معيار." : "Check the number printed on the certificate. If it is right, the certificate was never recorded in Miyar.")}}</p>
  </div>
</body>
</html>
""";
    }

    /// <summary>Shown when one address asks for the verify page far more often than a person reads paper.</summary>
    public static string RenderTooMany(Language language)
    {
        var isArabic = language == Language.Ar;

        return $$"""
<!DOCTYPE html>
<html lang="{{(isArabic ? "ar" : "en")}}" dir="{{(isArabic ? "rtl" : "ltr")}}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>معيار · Miyar</title>
<style>
  body { font-family: "Segoe UI", "Noto Naskh Arabic", Tahoma, system-ui, sans-serif; background: #f4f6f8; color: #16232e; margin: 0; padding: 40px 20px; }
  .card { max-width: 480px; margin: 0 auto; background: #fff; border-radius: 16px; padding: 24px; box-shadow: 0 8px 24px rgba(16,32,48,.08); }
  h1 { font-size: 20px; margin: 0 0 8px; }
  p { margin: 0 0 6px; color: #5b6b7a; }
</style>
</head>
<body>
  <div class="card">
    <h1>{{(isArabic ? "طلبات كثيرة في وقت قصير" : "Too many checks in a short time")}}</h1>
    <p>{{(isArabic ? "انتظر دقيقة ثم أعد المحاولة. التحقق من شهادة واحدة يحتاج محاولة واحدة." : "Wait a minute and try again. Checking one certificate needs one attempt.")}}</p>
  </div>
</body>
</html>
""";
    }
}
