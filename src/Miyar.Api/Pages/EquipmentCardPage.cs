using System.Net;
using Miyar.Application.Devices;
using Miyar.Application.Localization;

namespace Miyar.Api.Pages;

/// <summary>
/// The page a phone opens when it scans a device QR code. It is plain HTML rendered on the
/// server: no frontend build, no JavaScript, and it carries its own direction (rtl for Arabic)
/// and both department names, so one page serves an Arabic reader and an English one.
/// </summary>
public static class EquipmentCardPage
{
    public static string Render(PublicEquipmentCardDto card, Language language)
    {
        var isArabic = language == Language.Ar;
        var dir = isArabic ? "rtl" : "ltr";
        var culture = isArabic ? "ar" : "en";

        string T(string key) => Messages.Get(key, language);

        // Most values here are Latin and numeric (part numbers, ranges, accuracies, dates), and the
        // bidi algorithm reorders them inside an Arabic page: "0-1000 V AC/DC" prints backwards.
        // Each value carries dir="auto", so it takes its direction from its own first strong
        // character and is isolated from the Arabic text beside it. An Arabic department name
        // stays right-to-left, a Latin range reads left-to-right.
        var rows = new (string Label, string Value)[]
        {
            // A value the register does not hold prints the same placeholder the app prints, so a
            // stranger reads "to be completed" rather than a rendering fault.
            (T(MessageKeys.QrPartNumber), Filled(card.PartNumber, T(MessageKeys.QrToBeCompleted))),
            (T(MessageKeys.QrSerial), Filled(card.SerialNumber, T(MessageKeys.QrToBeCompleted))),
            (T(MessageKeys.QrRange), Measured(card.Range, T(MessageKeys.QrToBeCompleted))),
            (T(MessageKeys.QrAccuracy), Measured(card.Accuracy, T(MessageKeys.QrToBeCompleted))),
            (T(MessageKeys.QrDepartment), isArabic ? card.DepartmentNameAr : card.DepartmentNameEn),
            // Not the device state again - that is the badge above. This row answers the only
            // question a stranger holding the instrument is asking: is it in calibration now, and
            // until when.
            (T(MessageKeys.QrState), CalibrationState(card.NextDueAtUtc, isArabic, T)),
            (T(MessageKeys.QrLastCalibrated), FormatDate(card.LastCalibratedAtUtc, isArabic)),
            (T(MessageKeys.QrNextDue), FormatDate(card.NextDueAtUtc, isArabic)),
            (T(MessageKeys.QrCertificate), string.IsNullOrWhiteSpace(card.CertificateNumber)
                ? T(MessageKeys.QrNoCertificate)
                : card.CertificateNumber)
        };

        var stateClass = card.StateEn switch
        {
            "Overdue" => "overdue",
            "Out of service" => "out",
            "Due soon" => "due",
            _ => "ok"
        };

        var body = string.Join(
            Environment.NewLine,
            rows.Select(r => $"""
                    <div class="row">
                      <dt>{WebUtility.HtmlEncode(r.Label)}</dt>
                      <dd dir="auto">{WebUtility.HtmlEncode(r.Value)}</dd>
                    </div>
                """));

        // A device that has a certificate offers the page that proves it. The link carries the
        // short code the paper carries, so a stranger cannot walk the sequence.
        var verify = string.IsNullOrWhiteSpace(card.CertificateVerifyUrl)
            ? string.Empty
            : $"""
    <p style="margin:0;padding:0 22px 18px">
      <a class="verify" href="{WebUtility.HtmlEncode(card.CertificateVerifyUrl)}">{WebUtility.HtmlEncode(T(MessageKeys.QrVerifyCertificate))}</a>
    </p>
""";

        var otherLanguage = isArabic ? "en" : "ar";
        var otherLabel = isArabic ? "English" : "العربية";

        return $$"""
<!DOCTYPE html>
<html lang="{{culture}}" dir="{{dir}}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{{WebUtility.HtmlEncode(card.Label)}} · {{T(MessageKeys.QrPageTitle)}}</title>
<style>
  :root { color-scheme: light; }
  * { box-sizing: border-box; }
  body {
    margin: 0; padding: 24px 16px 40px;
    font-family: "Segoe UI", "Noto Naskh Arabic", Tahoma, system-ui, sans-serif;
    background: #f4f6f8; color: #16232e; line-height: 1.5;
  }
  .card {
    max-width: 520px; margin: 0 auto; background: #fff; border-radius: 16px;
    box-shadow: 0 1px 2px rgba(16,32,48,.08), 0 8px 24px rgba(16,32,48,.08); overflow: hidden;
  }
  header { padding: 20px 22px 16px; border-bottom: 1px solid #e6ebf0; }
  .brand { display: flex; justify-content: space-between; align-items: baseline; gap: 12px; }
  .brand span:first-child { font-weight: 700; letter-spacing: .02em; color: #0b6b5b; }
  .brand a { font-size: 13px; color: #5b6b7a; text-decoration: none; }
  h1 { margin: 10px 0 6px; font-size: 26px; letter-spacing: .01em; }
  .state { display: inline-block; padding: 4px 10px; border-radius: 999px; font-size: 13px; font-weight: 600; }
  .state.ok { background: #e3f5ec; color: #0b6b5b; }
  .state.due { background: #fff4dc; color: #8a5a00; }
  .state.overdue { background: #fde7e7; color: #a5231f; }
  .state.out { background: #eceff2; color: #44525f; }
  dl { margin: 0; padding: 8px 22px 18px; }
  .row { display: flex; justify-content: space-between; gap: 16px; padding: 10px 0; border-bottom: 1px solid #f0f3f6; }
  .row:last-child { border-bottom: 0; }
  dt { color: #5b6b7a; font-size: 14px; }
  dd { margin: 0; font-weight: 600; text-align: end; }
  .verify {
    display: block; text-align: center; padding: 12px 16px; border-radius: 12px;
    background: #0b6b5b; color: #fff; font-weight: 600; text-decoration: none;
  }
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
        <a href="?lang={{otherLanguage}}">{{otherLabel}}</a>
      </div>
      <h1 dir="auto">{{WebUtility.HtmlEncode(card.Label)}}</h1>
      <span class="state {{stateClass}}">{{WebUtility.HtmlEncode(isArabic ? card.StateAr : card.StateEn)}}</span>
    </header>
    <dl>
{{body}}
    </dl>
    {{verify}}
    <footer>{{T(MessageKeys.QrSignInNote)}}</footer>
  </div>
</body>
</html>
""";
    }

    public static string RenderNotFound(string qrToken, Language language)
    {
        var isArabic = language == Language.Ar;

        return $$"""
<!DOCTYPE html>
<html lang="{{(isArabic ? "ar" : "en")}}" dir="{{(isArabic ? "rtl" : "ltr")}}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{{Messages.Get(MessageKeys.QrPageTitle, language)}}</title>
<style>
  body { font-family: "Segoe UI", "Noto Naskh Arabic", Tahoma, system-ui, sans-serif; background: #f4f6f8; color: #16232e; margin: 0; padding: 40px 20px; }
  .card { max-width: 480px; margin: 0 auto; background: #fff; border-radius: 16px; padding: 24px; box-shadow: 0 8px 24px rgba(16,32,48,.08); }
  h1 { font-size: 20px; margin: 0 0 8px; }
  p { margin: 0; color: #5b6b7a; }
</style>
</head>
<body>
  <div class="card">
    <h1>{{Messages.Get(MessageKeys.QrPageTitle, language)}}</h1>
    <p>{{Messages.Get(MessageKeys.QrUnknownDevice, language)}}</p>
  </div>
</body>
</html>
""";
    }

    private static string Filled(string? value, string placeholder) =>
        string.IsNullOrWhiteSpace(value) ? placeholder : value;

    /// <summary>
    /// A measurement, not a unit. The register's accuracy cell holds the bare unit with no figure
    /// behind it on every device, and printing it answers a question nobody answered: a stranger
    /// reads "% FS" as the instrument's accuracy. Same rule the certificates use - no digit, no
    /// value - so the row says "to be completed" instead.
    /// </summary>
    private static string Measured(string? value, string placeholder) =>
        !string.IsNullOrWhiteSpace(value) && value.Any(char.IsDigit) ? value : placeholder;

    /// <summary>In calibration or not, with the date that decides it.</summary>
    private static string CalibrationState(DateTime? nextDueUtc, bool isArabic, Func<string, string> t)
    {
        if (nextDueUtc is null)
        {
            return Messages.Get(MessageKeys.QrNeverCalibrated, isArabic ? Language.Ar : Language.En);
        }

        var label = nextDueUtc.Value.Date >= DateTime.UtcNow.Date
            ? t(MessageKeys.QrCalValid)
            : t(MessageKeys.QrCalExpired);

        return $"{label} · {FormatDate(nextDueUtc, isArabic)}";
    }

    private static string FormatDate(DateTime? value, bool isArabic)
    {
        if (value is null)
        {
            return Messages.Get(MessageKeys.QrNeverCalibrated, isArabic ? Language.Ar : Language.En);
        }

        return Miyar.Infrastructure.Formatting.PrintedDate.Day(value.Value);
    }
}
