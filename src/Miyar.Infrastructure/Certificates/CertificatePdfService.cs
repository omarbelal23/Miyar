using Miyar.Application.Abstractions;
using Miyar.Application.Inspections;
using Miyar.Infrastructure.Formatting;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Miyar.Infrastructure.Certificates;

/// <summary>
/// The printed certificate: one A4 page that a lab can sign, file and hand to an auditor.
/// Arabic is the primary language and the layout is built for it: every line is a row whose
/// label sits on the right and whose value sits on the left, so the page reads correctly in
/// Arabic without depending on the renderer's bidi flow.
/// The Amiri face is embedded, because a server rarely has an Arabic font installed and a
/// certificate that falls back to boxes is worse than no certificate.
/// </summary>
public class CertificatePdfService : ICertificatePdf
{
    private static readonly object FontLock = new();
    private static bool _fontsLoaded;

    private const string Deep = "#07211d";
    private const string Accent = "#0e7c66";
    private const string Mint = "#37d3a6";
    private const string Ink = "#0c1a17";
    private const string Muted = "#6b7b75";
    private const string Line = "#dfe6e2";
    private const string Ok = "#167a4c";
    private const string Danger = "#9a2723";

    public byte[] Render(InspectionCertificateDto certificate)
    {
        EnsureFonts();

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(style => style.FontFamily("Amiri").FontSize(11).FontColor(Ink).LineHeight(1.5f));

                page.Header().Element(header => Header(header, certificate));
                page.Content().Element(content => Body(content, certificate));
                page.Footer().Element(footer => Footer(footer, certificate));
            });
        }).GeneratePdf();
    }

    private static void EnsureFonts()
    {
        lock (FontLock)
        {
            if (_fontsLoaded)
            {
                return;
            }

            var directory = Path.Combine(AppContext.BaseDirectory, "Certificates", "Fonts");
            foreach (var file in new[] { "Amiri-Regular.ttf", "Amiri-Bold.ttf" })
            {
                var path = Path.Combine(directory, file);
                if (File.Exists(path))
                {
                    using var stream = File.OpenRead(path);
                    FontManager.RegisterFont(stream);
                }
            }

            _fontsLoaded = true;
        }
    }

    private static void Header(IContainer container, InspectionCertificateDto certificate)
    {
        container
            .Background(Deep)
            .Padding(22)
            .Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(left =>
                    {
                        left.Item().Text("شهادة معايرة").FontSize(19).Bold().FontColor("#f4faf7");
                        left.Item().Text("Calibration Certificate").FontSize(9).FontColor("#a9c6bd");
                    });

                    row.RelativeItem().AlignRight().Column(right =>
                    {
                        right.Item().AlignRight().Text("معيار").FontSize(24).Bold().FontColor("#f4faf7");
                        right.Item().AlignRight().Text("MIYAR").FontSize(9).LetterSpacing(0.3f).FontColor(Mint);
                    });
                });

                column.Item().PaddingTop(14).Row(row =>
                {
                    row.RelativeItem().Text(text =>
                    {
                        text.Span("رقم الشهادة  ").FontColor("#a9c6bd").FontSize(10);
                        text.Span(certificate.CertificateNumber).FontColor("#f4faf7").FontSize(13).Bold();
                    });

                    row.RelativeItem().AlignLeft().Text(text =>
                    {
                        text.Span("تاريخ الإصدار  ").FontColor("#a9c6bd").FontSize(10);
                        text.Span(PrintedDate.Day(certificate.GeneratedAtUtc)).FontColor("#f4faf7").FontSize(10);
                    });
                });
            });
    }

    private static void Body(IContainer container, InspectionCertificateDto certificate)
    {
        container.PaddingVertical(8).Column(column =>
        {
            // One page is the whole point of a certificate: a sheet that spills its signature onto
            // a second page looks like a mistake. The spacing here is tuned to keep it on one sheet
            // even with long notes.
            column.Spacing(8);

            column.Item().Element(c => Section(c, "بيانات الجهاز", "Device"));
            column.Item().Element(c => Field(c, "الرقم التعريفي", "Label", certificate.DeviceLabel));
            column.Item().Element(c => Field(c, "الرقم التسلسلي", "Serial number", certificate.DeviceSerial));
            column.Item().Element(c => Field(c, "رقم القطعة", "Part number", certificate.DevicePartNumber));
            column.Item().Element(c => Field(c, "المدى", "Range", certificate.DeviceRange));
            column.Item().Element(c => Field(c, "الدقة", "Accuracy", certificate.DeviceAccuracy));
            column.Item().Element(c => Field(c, "القسم", "Department", certificate.DepartmentNameAr, certificate.DepartmentNameEn));

            column.Item().PaddingTop(4).Element(c => Section(c, "نتيجة الفحص", "Inspection result"));

            var tone = certificate.Passed ? Ok : Danger;
            var resultAr = certificate.Passed ? "ناجح" : "راسب";
            var resultEn = certificate.Passed ? "PASSED" : "FAILED";

            column.Item()
                .Background(certificate.Passed ? "#e7f6ee" : "#fbeaea")
                .Border(1).BorderColor(tone)
                .Padding(14)
                .Row(row =>
                {
                    row.RelativeItem().Text(text =>
                    {
                        text.Span(resultAr).FontSize(18).Bold().FontColor(tone);
                        text.Span($"   {resultEn}").FontSize(10).FontColor(tone);
                    });

                    row.RelativeItem().AlignLeft().Text(text =>
                    {
                        text.Span("الفاحص  ").FontColor(Muted).FontSize(10);
                        text.Span(certificate.InspectorName).FontSize(11).Bold();
                    });
                });

            column.Item().Element(c => Field(c, "تاريخ الفحص", "Inspected", PrintedDate.Day(certificate.InspectedAtUtc)));
            column.Item().Element(c => Field(c, "مدة الصلاحية", "Validity", $"{certificate.ValidityDays} يوم / days"));

            // A failed inspection has no next due date: nothing is due, the device is out of service
            // until it passes. Printing a date there would be a promise the lab is not making.
            var nextDue = certificate.Passed
                ? PrintedDate.Day(certificate.NextDueAtUtc)
                : "لا تاريخ - يُعاير من جديد / No date - recalibrate first";
            column.Item().Element(c => Field(c, "الاستحقاق القادم", "Next due", nextDue));

            if (!string.IsNullOrWhiteSpace(certificate.Notes))
            {
                column.Item().PaddingTop(4).Element(c => Section(c, "ملاحظات", "Notes"));
                column.Item()
                    .Border(1).BorderColor(Line).Padding(10)
                    .Text(certificate.Notes).FontSize(9.5f).LineHeight(1.35f);
            }

            if (!certificate.Passed)
            {
                column.Item().PaddingTop(2).Text("الجهاز خارج الخدمة حتى يجتاز فحصاً جديداً. The device is out of service until it passes a new inspection.")
                    .FontSize(10).FontColor(Danger);
            }

            column.Item().PaddingTop(10).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn();
                    columns.ConstantColumn(20);
                    columns.ConstantColumn(160);
                });

                table.Cell().Column(signature =>
                {
                    signature.Item().Text("توقيع الفاحص / Inspector signature").FontSize(9).FontColor(Muted);
                    signature.Item().PaddingTop(16).LineHorizontal(1).LineColor("#9aaba4");
                    signature.Item().PaddingTop(6).Text(certificate.InspectorName).FontSize(10).Bold();
                });

                table.Cell().Text(string.Empty);

                table.Cell()
                    .Border(1).BorderColor("#cfd7d2").Padding(14)
                    .AlignCenter().AlignMiddle()
                    .Text(text =>
                    {
                        text.AlignCenter();
                        text.Span("ختم المعمل\n").FontSize(9).FontColor(Muted);
                        text.Span(certificate.DepartmentNameAr).FontSize(10);
                    });
            });
        });
    }

    /// <summary>The same link as the footer, as a code a phone can scan off the paper.</summary>
    private static byte[] VerificationQr(string url)
    {
        using var generator = new QRCoder.QRCodeGenerator();
        using var data = generator.CreateQrCode(url, QRCoder.QRCodeGenerator.ECCLevel.Q);
        var png = new QRCoder.PngByteQRCode(data);
        return png.GetGraphic(6);
    }

    private static void Section(IContainer container, string arabic, string english)
    {
        container.Row(row =>
        {
            row.AutoItem().Text(arabic).FontSize(12).Bold().FontColor(Accent);
            row.AutoItem().PaddingLeft(8).Text(english).FontSize(8.5f).FontColor(Muted);
        });
    }

    private static void Field(IContainer container, string labelAr, string labelEn, string value, string? valueSecondary = null)
    {
        container
            .BorderBottom(1).BorderColor(Line)
            .PaddingBottom(6)
            .Row(row =>
            {
                row.RelativeItem().Column(right =>
                {
                    right.Item().Text(text =>
                    {
                        text.Span(labelAr).FontSize(10).FontColor(Muted);
                        text.Span($"  {labelEn}").FontSize(8).FontColor("#9aaba4");
                    });
                });

                row.RelativeItem().AlignLeft().Text(text =>
                {
                    text.Span(value).FontSize(11.5f).Bold();
                    if (!string.IsNullOrWhiteSpace(valueSecondary))
                    {
                        text.Span($"   {valueSecondary}").FontSize(9).FontColor(Muted);
                    }
                });
            });
    }

    private static void Footer(IContainer container, InspectionCertificateDto certificate)
    {
        container
            .BorderTop(1).BorderColor(Line)
            .PaddingTop(10)
            .Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text("للتحقق من صحة الشهادة / Verify this certificate").FontSize(8.5f).FontColor(Muted);
                    column.Item().Text(certificate.VerificationUrl).FontSize(8).FontColor(Accent);
                    column.Item()
                        .Text($"رمز التحقق / Code : {certificate.VerificationCode}")
                        .FontSize(8).FontColor(Muted);
                });

                row.AutoItem().AlignBottom().Text("معيار · Miyar").FontSize(9).FontColor(Muted);
            });
    }
}
