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
                page.Margin(18);
                page.DefaultTextStyle(style => style.FontFamily("Amiri").FontSize(10).FontColor(Ink).LineHeight(1.3f));

                // A cancelled certificate must never read as a valid one: the band sits at the top
                // of every page and the word runs across the sheet, so a copy in a drawer cannot be
                // mistaken for a certificate that still stands.
                if (certificate.Voided)
                {
                    page.Background().Element(background => CancelledWatermark(background, certificate));
                }

                page.Header().Element(header => Header(header, certificate));
                page.Content().Element(content =>
                {
                    // One child per container: the band and the certificate share a column.
                    content.Column(column =>
                    {
                        if (certificate.Voided)
                        {
                            column.Item().Element(band => CancelledBand(band, certificate));
                        }

                        column.Item().Element(body => Body(body, certificate));
                    });
                });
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

    /// <summary>The word across the sheet, faint enough to read the certificate through.</summary>
    private static void CancelledWatermark(IContainer container, InspectionCertificateDto certificate)
    {
        container
            .AlignCenter()
            .AlignMiddle()
            .Rotate(-30)
            .Text("ملغاة / CANCELLED")
            .FontSize(90)
            .Bold()
            .FontColor("#9a2723")
            .FontColor(Colors.Red.Medium.WithAlpha(0.12f));
    }

    /// <summary>
    /// The band that says it in words a reader cannot miss. It is laid out as labelled fields, not
    /// as a sentence, so the reason, the name and the date read the same way the rest of the sheet
    /// does, and neither language is left out.
    /// </summary>
    private static void CancelledBand(IContainer container, InspectionCertificateDto certificate)
    {
        var when = certificate.VoidedAtUtc?.ToString("yyyy-MM-dd") ?? "—";

        container
            .PaddingBottom(6)
            .Background("#fbeceb")
            .Border(1.2f)
            .BorderColor(Danger)
            .Padding(8)
            .Column(column =>
            {
                column.Spacing(3);

                column.Item()
                    .Text("شهادة ملغاة / CANCELLED CERTIFICATE")
                    .FontSize(12)
                    .Bold()
                    .FontColor(Danger);

                column.Item().Element(c => Field(c, "سبب الإلغاء", "Reason", string.IsNullOrWhiteSpace(certificate.VoidReason) ? "—" : certificate.VoidReason));
                column.Item().Element(c => Field(c, "ألغاها", "Cancelled by", string.IsNullOrWhiteSpace(certificate.VoidedByName) ? "—" : certificate.VoidedByName));
                column.Item().Element(c => Field(c, "تاريخ الإلغاء", "Cancelled on", when));

                column.Item()
                    .PaddingTop(2)
                    .Text("رقم الشهادة لا يعاد استخدامه أبداً، وهذه الورقة ما بقتش دليل على معايرة. / This number is never reissued, and this sheet is no longer evidence of a calibration.")
                    .FontSize(8.5f)
                    .FontColor(Ink);
            });
    }

    private static void Header(IContainer container, InspectionCertificateDto certificate)
    {
        container
            .Background(Deep)
            .Padding(16)
            .Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(left =>
                    {
                        left.Item().Text("شهادة معايرة").FontSize(17).Bold().FontColor("#f4faf7");
                        left.Item().Text("Calibration Certificate").FontSize(9).FontColor("#a9c6bd");
                    });

                    row.RelativeItem().AlignRight().Column(right =>
                    {
                        right.Item().AlignRight().Text("معيار").FontSize(21).Bold().FontColor("#f4faf7");
                        right.Item().AlignRight().Text("MIYAR").FontSize(9).LetterSpacing(0.3f).FontColor(Mint);
                    });
                });

                column.Item().PaddingTop(8).Row(row =>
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
        container.PaddingVertical(4).Column(column =>
        {
            // One page is the whole point of a certificate: a sheet that spills its signature onto
            // a second page looks like a mistake. The spacing here is tuned to keep it on one sheet
            // even with long notes.
            column.Spacing(3);

            column.Item().Element(c => Section(c, "بيانات الجهاز", "Device"));
            column.Item().Element(c => Field(c, "الرقم التعريفي", "Label", certificate.DeviceLabel));
            // A row that names a unit and no number reads as a broken form, so a field with nothing
            // real in it is left off the paper instead of printed hollow.
            if (!string.IsNullOrWhiteSpace(certificate.DeviceSerial))
            {
                column.Item().Element(c => Field(c, "الرقم التسلسلي", "Serial number", certificate.DeviceSerial));
            }

            if (!string.IsNullOrWhiteSpace(certificate.DevicePartNumber))
            {
                column.Item().Element(c => Field(c, "رقم القطعة", "Part number", certificate.DevicePartNumber));
            }

            column.Item().Element(c => Field(c, "المدى", "Range", certificate.DeviceRange));

            if (HasNumber(certificate.DeviceAccuracy))
            {
                column.Item().Element(c => Field(c, "الدقة", "Accuracy", certificate.DeviceAccuracy));
            }
            column.Item().Element(c => Field(c, "القسم", "Department", certificate.DepartmentNameAr, certificate.DepartmentNameEn));

            column.Item().PaddingTop(4).Element(c => Section(c, "نتيجة الفحص", "Inspection result"));

            var tone = certificate.DecisionPossible && certificate.Passed ? Ok : Danger;
            var resultAr = !certificate.DecisionPossible ? "لا يمكن الحكم" : certificate.Passed ? "ناجح" : "راسب";
            var resultEn = !certificate.DecisionPossible ? "NO DECISION" : certificate.Passed ? "PASSED" : "FAILED";

            column.Item()
                .Background(certificate.DecisionPossible && certificate.Passed ? "#e7f6ee" : "#fbeaea")
                .Border(1).BorderColor(tone)
                .Padding(9)
                .Row(row =>
                {
                    row.RelativeItem().Text(text =>
                    {
                        text.Span(resultAr).FontSize(15).Bold().FontColor(tone);
                        text.Span($"   {resultEn}").FontSize(10).FontColor(tone);
                    });

                    row.RelativeItem().AlignLeft().Column(column =>
                    {
                        column.Item().Text(text =>
                        {
                            text.Span("الفاحص  ").FontColor(Muted).FontSize(10);
                            text.Span(certificate.InspectorName).FontSize(11).Bold();
                        });

                        if (!string.IsNullOrWhiteSpace(certificate.ApprovedByName))
                        {
                            column.Item().Text(text =>
                            {
                                text.Span("الاعتماد  ").FontColor(Muted).FontSize(10);
                                text.Span(certificate.ApprovedByName).FontSize(11).Bold();
                            });
                        }
                    });
                });

            // No acceptance limit means no verdict: the sheet says the decision cannot be made
            // rather than judging against a number nobody chose.
            if (!certificate.DecisionPossible)
            {
                column.Item()
                    .Border(1).BorderColor(Danger).Padding(6)
                    .Text(text =>
                    {
                        text.Span("لا يمكن الحكم / No decision: ").FontSize(9).Bold().FontColor(Danger);
                        text.Span("حد القبول غير مضبوط لهذا الجهاز — تُضبط نسبة القبول من بيانات الجهاز ثم تُعاد المعايرة").FontSize(9).FontColor(Danger);
                    });
            }

            // A certificate with no reference standard behind it says so on its own face: a sheet
            // that states its weakness is worth more than one that looks complete and is not.
            if (certificate.TraceabilityIncomplete)
            {
                column.Item()
                    .Border(1).BorderColor(Danger).Padding(6)
                    .Text(text =>
                    {
                        text.Span("تتبع ناقص / Traceability incomplete: ").FontSize(9).Bold().FontColor(Danger);
                        text.Span("لم يُسجل معيار مرجعي لهذا المعمل").FontSize(9).FontColor(Danger);
                    });
            }

            if (!string.IsNullOrWhiteSpace(certificate.OverrideReason))
            {
                column.Item()
                    .Border(1).BorderColor(Danger).Padding(6)
                    .Text(text =>
                    {
                        text.Span("تجاوز بقرار / Override: ").FontSize(9).Bold().FontColor(Danger);
                        text.Span(certificate.OverrideReason).FontSize(9);
                    });
            }

            column.Item().Element(c => Field(c, "تاريخ الفحص", "Inspected", PrintedDate.Day(certificate.InspectedAtUtc)));
            column.Item().Element(c => Field(c, "مدة الصلاحية", "Validity", $"{certificate.ValidityDays} يوم / days"));

            // A failed inspection has no next due date: nothing is due, the device is out of service
            // until it passes. Printing a date there would be a promise the lab is not making.
            var nextDue = !certificate.DecisionPossible
                ? "لا تاريخ — لا يُحسب استحقاق قبل صدور حكم / No date - no due date until a decision"
                : certificate.Passed
                    ? PrintedDate.Day(certificate.NextDueAtUtc)
                    : "لا تاريخ — يُعاد الحساب بعد معايرة ناجحة / No date - recalculated after a passing calibration";
            column.Item().Element(c => Field(c, "الاستحقاق القادم", "Next due", nextDue));


            // ---- traceability, procedure and conditions: what an auditor checks before reading a result
            column.Item().PaddingTop(4).Element(c => Section(c, "المرجع والإجراء", "Reference & procedure"));

            column.Item().Element(c => Field(c, "المعيار المرجعي", "Reference standard",
                string.IsNullOrWhiteSpace(certificate.ReferenceStandardName) ? "—  (يُستكمل) / to be completed" : certificate.ReferenceStandardName!));

            if (!string.IsNullOrWhiteSpace(certificate.ReferenceStandardCertificate))
            {
                column.Item().Element(c => Field(c, "شهادة المعيار", "Standard certificate", certificate.ReferenceStandardCertificate!));
            }

            if (certificate.ReferenceStandardDueAtUtc is not null)
            {
                column.Item().Element(c => Field(c, "صلاحية المعيار", "Standard due", PrintedDate.Day(certificate.ReferenceStandardDueAtUtc!.Value)));
            }

            if (!string.IsNullOrWhiteSpace(certificate.ProcedureRef))
            {
                column.Item().Element(c => Field(c, "إجراء المعايرة", "Procedure", certificate.ProcedureRef!));
            }

            var conditions = new List<string>();
            if (certificate.TemperatureC is not null)
            {
                conditions.Add($"{certificate.TemperatureC.Value:0.#} °C");
            }
            if (certificate.HumidityPercent is not null)
            {
                conditions.Add($"{certificate.HumidityPercent.Value:0.#} % RH");
            }

            column.Item().Element(c => Field(c, "ظروف المعايرة", "Conditions",
                conditions.Count == 0 ? "—  (يُستكمل) / to be completed" : string.Join("  ·  ", conditions)));

            // ---- the measurement points
            var readings = certificate.Readings ?? Array.Empty<CertificateReadingDto>();
            if (readings.Count > 0)
            {
                column.Item().PaddingTop(4).Element(c => Section(c, "نقاط القياس", "Measurement points"));

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(1.4f);
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.ConstantColumn(52);
                    });

                    foreach (var header in new[] { "النقطة / Point", "المرجع / Reference", "القراءة / Reading", "الخطأ / Error", "الحد / Limit", "النتيجة" })
                    {
                        table.Cell().Background("#eef4f1").PaddingVertical(3).PaddingHorizontal(4)
                            .Text(header).FontSize(8).Bold().FontColor(Accent);
                    }

                    foreach (var reading in readings)
                    {
                        var tone = reading.Passed == false ? Danger : Ink;

                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(3).PaddingHorizontal(4).Text(reading.Point).FontSize(8.5f);
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(3).PaddingHorizontal(4).Text(Number(reading.ReferenceValue)).FontSize(8.5f);
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(3).PaddingHorizontal(4).Text(Number(reading.MeasuredValue)).FontSize(8.5f);
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(3).PaddingHorizontal(4).Text(Number(reading.ErrorValue)).FontSize(8.5f).FontColor(tone);
                        // A limit that came from the device's acceptance percentage prints the
                        // percentage and the figure it produced, the way a real certificate does.
                        // A typed limit prints the typed figure. Nothing known prints a blank.
                        var limitText = reading.Tolerance is null
                            ? "—  (يُستكمل)"
                            : reading.AcceptancePercent is not null
                                ? $"{reading.AcceptancePercent.Value:0.##}% FS = {Number(reading.Tolerance)}{(string.IsNullOrWhiteSpace(reading.Unit ?? certificate.DeviceUnit) ? string.Empty : " " + (reading.Unit ?? certificate.DeviceUnit))}"
                                : $"{Number(reading.Tolerance)}{(string.IsNullOrWhiteSpace(reading.Unit ?? certificate.DeviceUnit) ? string.Empty : " " + (reading.Unit ?? certificate.DeviceUnit))}";

                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(3).PaddingHorizontal(4)
                            .Text(limitText).FontSize(8f);
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(3).PaddingHorizontal(4)
                            .Text(reading.Passed is null ? "—" : reading.Passed.Value ? "مطابق" : "غير مطابق")
                            .FontSize(8).FontColor(tone);
                    }
                });

                if (!string.IsNullOrWhiteSpace(certificate.DeviceUnit))
                {
                    column.Item().Text($"القيم بوحدة {certificate.DeviceUnit} / values in {certificate.DeviceUnit}").FontSize(8).FontColor(Muted);
                }
            }

            // ---- uncertainty and the rule the decision was made by
            if (certificate.UncertaintyValue is not null || !string.IsNullOrWhiteSpace(certificate.DecisionRule))
            {
                column.Item().PaddingTop(4).Element(c => Section(c, "عدم اليقين والحكم", "Uncertainty & decision"));

                if (certificate.UncertaintyValue is not null)
                {
                    var unit = string.IsNullOrWhiteSpace(certificate.UncertaintyUnit) ? certificate.DeviceUnit : certificate.UncertaintyUnit!;
                    var coverage = certificate.CoverageFactor is null ? string.Empty : $"  (k = {certificate.CoverageFactor.Value:0.#})";
                    column.Item().Element(c => Field(c, "عدم اليقين الموسع", "Expanded uncertainty",
                        Isolate($"± {certificate.UncertaintyValue.Value:0.###} {unit}{coverage}")));
                }

                if (!string.IsNullOrWhiteSpace(certificate.DecisionRule))
                {
                    column.Item().Element(c => Field(c, "قاعدة القبول", "Decision rule", certificate.DecisionRule!));
                }
            }

            if (!string.IsNullOrWhiteSpace(certificate.Notes))
            {
                column.Item().PaddingTop(4).Element(c => Section(c, "ملاحظات", "Notes"));
                column.Item()
                    .Border(1).BorderColor(Line).Padding(8)
                    .Text(certificate.Notes).FontSize(9).LineHeight(1.3f);
            }

            if (!certificate.Passed)
            {
                column.Item().PaddingTop(2).Text("الجهاز خارج الخدمة حتى يجتاز فحصاً جديداً. The device is out of service until it passes a new inspection.")
                    .FontSize(10).FontColor(Danger);
            }

            // The signatures sit at the foot of the content area. The bottom padding keeps the stamp
            // box clear of the footer rule instead of printing over the reproduction line.
            // The signature block takes the space that is left and sits at its foot, so the paper
            // ends where the page ends instead of leaving a blank band above the footer.
            column.Item().Extend().AlignBottom().PaddingTop(4).PaddingBottom(18).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn();
                    columns.ConstantColumn(16);
                    columns.RelativeColumn();
                    columns.ConstantColumn(150);
                });

                table.Cell().Column(signature =>
                {
                    signature.Item().Text("توقيع الفاحص / Inspector signature").FontSize(9).FontColor(Muted);
                    signature.Item().PaddingTop(7).LineHorizontal(1).LineColor("#9aaba4");
                    signature.Item().PaddingTop(6).Text(certificate.InspectorName).FontSize(10).Bold();
                });

                table.Cell().Text(string.Empty);

                table.Cell().Column(signature =>
                {
                    // The approver signs the numbers they approved, on the page the numbers are on.
                    signature.Item().Text("توقيع المعتمد / Approved by").FontSize(9).FontColor(Muted);
                    signature.Item().PaddingTop(7).LineHorizontal(1).LineColor("#9aaba4");
                    signature.Item().PaddingTop(6)
                        .Text(string.IsNullOrWhiteSpace(certificate.ApprovedByName)
                            ? "—  (يُستكمل)"
                            : certificate.ApprovedByName!)
                        .FontSize(10).Bold();
                });

                table.Cell()
                    .Border(1).BorderColor("#cfd7d2").Padding(6)
                    .AlignCenter().AlignMiddle()
                    .Text(text =>
                    {
                        text.AlignCenter();
                        text.Span("ختم المعمل\n").FontSize(8).FontColor(Muted);
                        text.Span(certificate.DepartmentNameAr).FontSize(9);
                    });
            });
        });
    }

    /// <summary>
    /// Keeps a numeric run in reading order inside Arabic text: without it the ± lands after the
    /// number and a certificate prints "0.4± MPa".
    /// </summary>
    private static string Isolate(string value) => "\u2066" + value + "\u2069";

    /// <summary>True when a field holds a real figure, not just a unit such as "% FS".</summary>
    private static bool HasNumber(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Any(char.IsDigit);

    /// <summary>A measured value as the paper prints it: nothing invented, no trailing zeros.</summary>
    private static string Number(decimal? value) => value is null ? "—" : value.Value.ToString("0.###");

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
            .PaddingBottom(3)
            .Row(row =>
            {
                row.RelativeItem().Column(right =>
                {
                    right.Item().Text(text =>
                    {
                        text.Span(labelAr).FontSize(9).FontColor(Muted);
                        text.Span($"  {labelEn}").FontSize(8).FontColor("#9aaba4");
                    });
                });

                row.RelativeItem().AlignLeft().Text(text =>
                {
                    text.Span(value).FontSize(10.5f).Bold();
                    if (!string.IsNullOrWhiteSpace(valueSecondary))
                    {
                        text.Span($"   {valueSecondary}").FontSize(9).FontColor(Muted);
                    }
                });
            });
    }

    private static void Footer(IContainer container, InspectionCertificateDto certificate)
    {
        container.Column(footer =>
        {
        footer.Item()
            .PaddingBottom(6)
            .Text("لا يجوز إعادة إنتاج هذه الشهادة إلا كاملة. / This certificate shall not be reproduced except in full.")
            .FontSize(7.5f).FontColor(Muted);

        footer.Item()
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

                row.AutoItem().AlignBottom().Column(column =>
                {
                    column.Item().AlignLeft().Text("معيار · Miyar").FontSize(9).FontColor(Muted);
                    column.Item().AlignLeft().Text(text =>
                    {
                        text.Span("صفحة ").FontSize(8).FontColor(Muted);
                        text.CurrentPageNumber().FontSize(8).FontColor(Muted);
                        text.Span(" من ").FontSize(8).FontColor(Muted);
                        text.TotalPages().FontSize(8).FontColor(Muted);
                    });
                });
            });
        });
    }
}
