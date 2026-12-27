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
    public static string Render(
        PublicCertificateDto certificate,
        Language language,
        DateTime nowUtc,
        int printedPages = 1,
        string code = "")
    {
        var isArabic = language == Language.Ar;
        var dir = isArabic ? "rtl" : "ltr";

        string T(string ar, string en) => isArabic ? ar : en;

        // The same placeholder the paper carries: a field nobody filled is a dash and a note, never
        // a blank cell that reads as an omission of the reader's own.
        string OrEmpty(string? value) =>
            string.IsNullOrWhiteSpace(value) ? T("— (يُستكمل)", "— (to be completed)") : value;

        // The state is decided here, once, in this order: replaced beats expired beats valid, and a
        // device that is out of service says so on top of whichever applies.
        var expired = certificate.Passed && certificate.NextDueAtUtc is not null && certificate.NextDueAtUtc <= nowUtc;
        var replaced = !string.IsNullOrWhiteSpace(certificate.ReplacedByCertificateNumber);

        // A cancelled certificate is decided before anything else: whatever else is true of the
        // sheet, the lab has withdrawn it, and a reader holding the paper has to learn that first.
        var (stateClass, stateText, stateNote) = certificate.Voided
            ? ("out",
                T("الشهادة ملغاة", "This certificate has been cancelled"),
                T(
                    string.IsNullOrWhiteSpace(certificate.VoidReason)
                        ? "ألغى المعمل هذه الشهادة، ورقمها لا يعاد استخدامه أبداً. النسخة المطبوعة دي مش دليل على معايرة."
                        : $"ألغى المعمل هذه الشهادة: {certificate.VoidReason}. رقمها لا يعاد استخدامه أبداً، والنسخة المطبوعة دي مش دليل على معايرة.",
                    string.IsNullOrWhiteSpace(certificate.VoidReason)
                        ? "The laboratory has cancelled this certificate and its number will never be reissued. This sheet is not evidence of a calibration."
                        : $"The laboratory has cancelled this certificate: {certificate.VoidReason}. Its number will never be reissued, and this sheet is not evidence of a calibration."))
            : certificate.DeviceMissing
            ? ("out",
                T("الجهاز لم يعد في السجل", "The device is no longer in the register"),
                T("هذه الشهادة تخص جهازًا أُزيل من سجل المعمل؛ لا يمكن تأكيد صلاحيتها من هذه الصفحة.",
                  "This certificate refers to a device that has been removed from the lab register; its validity cannot be confirmed here."))
            : replaced
            ? ("expired",
                T("الشهادة مُستبدلة", "This certificate has been superseded"),
                T($"استُبدلت بشهادة {certificate.ReplacedByCertificateNumber}؛ النسخة المطبوعة دي مش دليل على المعايرة الحالية.",
                  $"Superseded by certificate {certificate.ReplacedByCertificateNumber}; this sheet is not evidence of the current calibration."))
            : !certificate.DecisionPossible
                ? ("expired",
                    T("الشهادة لا تحكم", "This certificate records no decision"),
                    T("حد القبول غير مضبوط لهذا الجهاز، فلا ناجح ولا راسب. النسخة المطبوعة دي مش دليل على قبول الجهاز.", "The acceptance limit is not set for this device, so the sheet records neither a pass nor a failure. It is not evidence that the device was accepted."))
            : !certificate.Passed
                ? ("out",
                    T("الشهادة غير ناجحة", "This certificate records a failure"),
                    T("الجهاز خارج الخدمة حتى يجتاز معايرة جديدة.", "The device is out of service until it passes a new calibration."))
                : expired
                    ? ("expired",
                        T("الشهادة منتهية", "This certificate has expired"),
                        T($"انتهت صلاحيتها في {PrintedDate.Day(certificate.NextDueAtUtc!.Value)}.", $"It lapsed on {PrintedDate.DayEnglish(certificate.NextDueAtUtc!.Value)}."))
                    : ("ok",
                        T("الشهادة سارية", "This certificate is valid"),
                        certificate.NextDueAtUtc is null
                            ? T("سارية حتى إشعار آخر.", "Valid until further notice.")
                            : T($"سارية حتى {PrintedDate.Day(certificate.NextDueAtUtc.Value)}.", $"Valid until {PrintedDate.DayEnglish(certificate.NextDueAtUtc.Value)}."));

        if (certificate.DeviceIsOutOfService && certificate.Passed && !replaced && !certificate.DeviceMissing)
        {
            stateNote = T("الجهاز خارج الخدمة الآن، وهذه الشهادة لم تعد تصفه.", "The device is out of service now; this certificate no longer describes it.");
            stateClass = "out";
        }

        var rows = new (string Label, string Value)[]
        {
            (T("رقم الشهادة", "Certificate number"), certificate.CertificateNumber),
            (T("الجهاز", "Device"), certificate.DeviceLabel),
            (T("الرقم التسلسلي", "Serial number"), OrEmpty(certificate.SerialNumber)),
            (T("رقم القطعة", "Part number"), OrEmpty(certificate.PartNumber)),
            (T("القسم", "Department"), isArabic ? certificate.DepartmentNameAr : certificate.DepartmentNameEn),
            (T("الفاحص", "Inspector"), certificate.InspectorName),
            (T("تاريخ الفحص", "Inspected"), PrintedDate.Day(certificate.InspectedAtUtc)),
            (T("مدة الصلاحية", "Validity"), $"{certificate.ValidityDays} {T("يوم", "days")}"),
            (
                T("الاستحقاق القادم", "Next due"),
                !certificate.DecisionPossible
                    ? T("لا تاريخ — لا يُحسب استحقاق قبل صدور حكم", "No date - no due date until a decision")
                    : certificate.Passed
                        ? certificate.NextDueAtUtc is null
                            ? T("غير محدد", "Not set")
                            : PrintedDate.Day(certificate.NextDueAtUtc.Value)
                        : T("لا تاريخ - يُعاد الحساب بعد معايرة ناجحة", "No date - recalculated after a passing calibration")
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

        // What is shown here is the printed sheet itself, rendered by the same document service that
        // produced the PDF. A second table built from the same fields is a second view that can drift
        // from the paper, and the reader has no way to tell which one is wrong.
        var codeQuery = string.IsNullOrWhiteSpace(code) ? string.Empty : $"?k={Uri.EscapeDataString(code)}";
        var pages = new System.Text.StringBuilder();
        pages.Append("    <section class=\"pages\">");
        pages.Append($"<h2>{WebUtility.HtmlEncode(T("الشهادة كما تُطبع", "The certificate as printed"))}</h2>");

        for (var index = 1; index <= Math.Max(printedPages, 1); index++)
        {
            var source = $"/verify/{Uri.EscapeDataString(certificate.CertificateNumber)}/page/{index}.png{codeQuery}";
            // A phone screen is narrower than A4, so the sheet is also a tap away at full size.
            pages.Append(
                $"<a href=\"{WebUtility.HtmlEncode(source)}\" target=\"_blank\" rel=\"noopener\">" +
                $"<img src=\"{WebUtility.HtmlEncode(source)}\" loading=\"{(index == 1 ? "eager" : "lazy")}\" " +
                $"alt=\"{WebUtility.HtmlEncode($"{certificate.CertificateNumber} - {index}/{Math.Max(printedPages, 1)}")}\" /></a>");
        }

        pages.Append("    </section>");

        var otherLanguage = isArabic ? "en" : "ar";
        var otherLabel = isArabic ? "English" : "العربية";
        // The language link has to carry the key. Without it the English page answered "this link is
        // incomplete" - the reader lost the certificate by asking for it in English.
        var otherHref = string.IsNullOrWhiteSpace(code)
            ? $"?lang={otherLanguage}"
            : $"?lang={otherLanguage}&k={Uri.EscapeDataString(code)}";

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
  .note { margin-top: 8px; font-size: 13px; color: #44525f; }
  .pages { margin-top: 26px; }
  .pages h2 { font-size: 15px; margin: 0 0 10px; color: #5b6472; font-weight: 600; }
  .pages a { display: block; }
  .pages img {
    display: block; width: 100%; height: auto; margin: 0 0 14px;
    border: 1px solid #d9dde3; border-radius: 6px; background: #fff;
    box-shadow: 0 1px 2px rgba(16, 24, 40, .06);
  }
  .measure { margin: 0; padding: 14px 22px 4px; border-top: 1px solid #e6ebf0; }
  .measure h2 { font-size: 14px; margin: 0 0 8px; color: #0e7c66; }
  .measure table { width: 100%; border-collapse: collapse; font-size: 13px; }
  .measure th, .measure td { text-align: start; padding: 5px 6px; border-bottom: 1px solid #eef2f4; }
  .measure th { color: #5b6b7a; font-weight: 600; }
  footer { padding: 14px 22px 20px; background: #f8fafb; border-top: 1px solid #e6ebf0; font-size: 13px; color: #5b6b7a; }
  .org-mark { width: 34px; height: 34px; object-fit: contain; }
  .org-line { display: flex; align-items: center; gap: 9px; margin-bottom: 8px; }
  .org-line .org-name { font-size: 11px; line-height: 1.35; color: #5b6b7a; }
  .org-line .org-name b { display: block; color: #0b6b5b; font-weight: 700; }
</style>
</head>
<body>
  <div class="card">
    <header>
      <div class="org-line"><img class="org-mark" src="/aoi-logo.png" alt="الهيئة العربية للتصنيع" /><span class="org-name"><b>الهيئة العربية للتصنيع</b>مصنع الطائرات · قطاع الجودة · الإدارة العامة للمعامل</span></div>
      <div class="brand">
        <span>معيار · Miyar</span>
        <a href="{{WebUtility.HtmlEncode(otherHref)}}">{{otherLabel}}</a>
      </div>
      <h1 dir="auto">{{WebUtility.HtmlEncode(certificate.CertificateNumber)}}</h1>
      <div class="sub" dir="auto">{{WebUtility.HtmlEncode(certificate.DeviceLabel)}}</div>
      <div class="state {{stateClass}}">{{stateText}}</div>
      <div class="note" dir="auto">{{stateNote}}</div>
    </header>
    <dl>
{{body}}
    </dl>
{{pages}}
    <footer>{{T("هذه الصفحة تعرض ما هو مطبوع على الشهادة نفسها. للاستفسار: معمل المعايرة.", "This page shows what is printed on the certificate itself. For questions, contact the calibration lab.")}}</footer>
  </div>
</body>
</html>
""";
    }

    /// <summary>A value as the paper prints it, so the page and the sheet agree digit for digit.</summary>
    private static string Number(decimal? value) => value is null ? "—" : value.Value.ToString("0.###");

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
    <h1>{{(isArabic ? "الرابط غير مكتمل" : "This link is incomplete")}}</h1>
    <p><code>{{WebUtility.HtmlEncode(certificateNumber)}}</code></p>
    <p>{{(isArabic ? "الشهادة تُفتح من الرابط الكامل المطبوع عليها: رقم الشهادة ومعه كود قصير. امسح الكود اللي على الشهادة، أو اكتب الرابط كامل زي ما هو مطبوع." : "A certificate opens from the full link printed on it: the number together with a short code. Scan the code on the certificate, or type the whole link as printed.")}}</p>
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
