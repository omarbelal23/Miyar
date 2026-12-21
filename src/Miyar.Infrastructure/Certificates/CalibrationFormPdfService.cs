using Miyar.Application.Certificates;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Drawing;
using Miyar.Infrastructure.Formatting;

namespace Miyar.Infrastructure.Certificates;

/// <summary>
/// One renderer for every calibration form the lab uses. The template row decides which blocks
/// exist: the internal sheet is one page with a single signature and no tolerance line; the
/// unaccredited sheet adds a results page and a second signature; the accredited sheet adds the
/// record sheet, the drift block and the uncertainty budget. Three hand-written layouts would drift
/// apart the first time a header changed, so there is one.
/// </summary>
public sealed class CalibrationFormPdfService
{
    private const string Ink = "#1d2a30";
    private const string Muted = "#6b7b84";
    private const string Line = "#c9d4d8";
    private const string Deep = "#0d3b34";
    private const string Accent = "#0b6b5b";
    private const string Danger = "#9a2723";
    private const string Empty = "—  (يُستكمل)";

    private static readonly object FontLock = new();
    private static bool _fontsLoaded;

    // The letterhead every form carries. It is the lab's identity, identical on all three sheets,
    // and it is not a job value: no name, date or number from a sample appears here.
    private static readonly string[] LetterheadAr =
    {
        "الهيئة العربية للتصنيع",
        "مصنع الطائرات",
        "قطاع الجودة",
        "الإدارة العامة للمعامل"
    };

    private static readonly string[] LetterheadEn = { "A.O. I", "A.C. F", "Quality Sector", "Gen Department Lab" };

    public byte[] Render(CalibrationFormData data)
    {
        EnsureFonts();

        return Document.Create(document =>
        {
            document.Page(page => CertificatePage(page, data));

            if (data.TemplateCode == "F/AD.P/11/03")
            {
                document.Page(page => RecordSheetPage(page, data));
            }
            else if (data.TemplateCode == "F/AD.P/11/01")
            {
                document.Page(page => ResultsPage(page, data));
            }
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

    private static decimal? Div(decimal? value, decimal divisor) =>
        value is null || divisor == 0 ? null : Math.Round(value.Value / divisor, 6);

    private static string N(decimal? value) => value is null ? "—" : value.Value.ToString("0.####");

    private static string D(DateTime? value) => value is null ? Empty : PrintedDate.Day(value.Value);

    private static string OrEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? Empty : value!;

    /// <summary>
    /// A number and its unit inside an Arabic line scatter without this: the ± lands after the
    /// figure and "23 ± 5 °C" prints as "5 ± 23 °C". An LTR isolate keeps the run in reading order.
    /// </summary>
    private static string Isolate(string value) => "\u2066" + value + "\u2069";

    // ---------- page 1: the certificate ----------

    private static void CertificatePage(PageDescriptor page, CalibrationFormData data)
    {
        page.Size(PageSizes.A4);
        page.Margin(16);
        page.DefaultTextStyle(style => style.FontFamily("Amiri").FontSize(8.5f).FontColor(Ink));

        page.Header().Element(header => Letterhead(header, data));
        page.Content().PaddingTop(4).Element(content => CertificateBody(content, data));
        page.Footer().Element(footer => Footer(footer, data));
    }

    private static void Letterhead(IContainer container, CalibrationFormData data)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(left =>
                {
                    for (var i = 0; i < LetterheadEn.Length; i++)
                    {
                        left.Item().Text(LetterheadEn[i]).FontSize(8).Bold();
                    }
                });

                row.RelativeItem().AlignCenter().Column(center =>
                {
                    if (!string.IsNullOrWhiteSpace(data.AccreditationNumber))
                    {
                        center.Item().AlignCenter().Text($"CAB # {data.AccreditationNumber}").FontSize(8).Bold();
                    }
                });

                row.RelativeItem().AlignRight().Column(right =>
                {
                    for (var i = 0; i < LetterheadAr.Length; i++)
                    {
                        right.Item().AlignRight().Text(LetterheadAr[i]).FontSize(8).Bold();
                    }
                });
            });

            column.Item().PaddingTop(3).Row(row =>
            {
                row.RelativeItem().Text(text =>
                {
                    text.Span("Certificate No : ").FontSize(9);
                    text.Span(OrEmpty(data.CertificateNumber)).FontSize(10).Bold();
                });

                row.RelativeItem().AlignLeft().Text(text =>
                {
                    text.Span("Issue Date : ").FontSize(9);
                    text.Span(D(data.IssueDateUtc)).FontSize(9);
                });
            });

            column.Item().PaddingTop(3).LineHorizontal(1).LineColor(Deep);
        });
    }

    private static void CertificateBody(IContainer container, CalibrationFormData data)
    {
        var internalForm = data.TemplateCode == "N/523/4-A";

        container.Column(column =>
        {
            column.Spacing(3);

            if (internalForm)
            {
                column.Item().AlignCenter().Text("Calibration Results of Pressure Gauge").FontSize(12).Bold();
                column.Item().AlignCenter()
                    .Text($"الظروف البيئية للمعايرة ( {Isolate(OrEmpty(data.TemperatureLimits))} · {Isolate(OrEmpty(data.HumidityLimits))} )")
                    .FontSize(8);
            }

            if (!internalForm)
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Element(c => PartyBlock(c, "LABORATROY DATA", data.Lab));
                    row.ConstantItem(8);
                    row.RelativeItem().Element(c => PartyBlock(c, "CUSTOMER DATA", data.Customer));
                });

                column.Item().PaddingTop(2).Element(c => SectionTitle(c, "Calibration information"));
                column.Item().Element(c => Pairs(c,
                    ("Calibration Procedure :", OrEmpty(data.Procedure)),
                    ("Receiving date :", D(data.ReceivingDateUtc))));
                column.Item().Element(c => Pairs(c,
                    ("Environmental Conditions :", $"Temperature: {OrEmpty(data.TemperatureLimits)}"),
                    ("Calibration date :", D(data.CalibrationDateUtc))));
                column.Item().Element(c => Pairs(c,
                    ("R. Humidity :", OrEmpty(data.HumidityLimits)),
                    ("Calibration due date :", D(data.DueDateUtc))));
                column.Item().Element(c => Pairs(c,
                    ("Place of Calibration :", OrEmpty(data.Place)),
                    ("", "")));
            }

            if (internalForm)
            {
                column.Item().Element(c => Pairs(c, ("Parameter :", "Pressure"), ("", "")));
            }
            else
            {
                column.Item().PaddingTop(2).Element(c => SectionTitle(c, "UNIT UNDER TEST ( UUT ) DATA"));
            }

            column.Item().Element(c => Pairs(c,
                ("Description :", OrEmpty(data.Device.Description)),
                ("ID.Number / Cod :", OrEmpty(data.Device.Code))));
            column.Item().Element(c => Pairs(c,
                ("Serial Number :", OrEmpty(data.Device.SerialNumber)),
                ("Manufacture :", OrEmpty(data.Device.Manufacture))));
            column.Item().Element(c => Pairs(c,
                ("Range :", OrEmpty(data.Device.Range)),
                ("Type :", OrEmpty(data.Device.ModelType))));
            column.Item().Element(c => Pairs(c,
                ("Accuracy :", data.AccuracyClassPercent is null ? Empty : $"± {N(data.AccuracyClassPercent)} % FS"),
                ("resolution :", OrEmpty(data.Device.Resolution))));

            if (internalForm || data.EnvironmentMode == 1)
            {
                column.Item().Element(c => Pairs(c,
                    ("Temperature :", data.TemperatureC is null ? Empty : $"{N(data.TemperatureC)} °C"),
                    ("Humidity :", data.HumidityPercent is null ? Empty : $"{N(data.HumidityPercent)} % RH")));
            }

            if (internalForm)
            {
                column.Item().Element(c => Pairs(c,
                    ("Calibration date :", D(data.CalibrationDateUtc)),
                    ("Calibration due date :", D(data.DueDateUtc))));
            }

            column.Item().PaddingTop(2).Element(c => SectionTitle(c, internalForm ? "Stander Used Calibration" : "USED STANDARDS DATA"));
            column.Item().Element(c => Pairs(c,
                (internalForm ? "Noun :" : "Description :", OrEmpty(data.Standard.Description)),
                (internalForm ? "Model Number :" : "Type :", OrEmpty(data.Standard.Type))));
            column.Item().Element(c => Pairs(c,
                ("Serial Number :", OrEmpty(data.Standard.SerialNumber)),
                (internalForm ? "Due Date :" : "Uncertainty :",
                    internalForm
                        ? D(data.Standard.DueDateUtc)
                        : data.Standard.Uncertainty is null ? Empty : $"± {N(data.Standard.Uncertainty)} {data.Standard.UncertaintyUnit}".Trim())));

            if (!internalForm)
            {
                column.Item().Element(c => Pairs(c,
                    ("Due Date :", D(data.Standard.DueDateUtc)),
                    ("", "")));

                column.Item().PaddingTop(2).Element(c => SectionTitle(c, "TRACEABILITY STATEMENT"));

                // The chain, named: who calibrated the standard, under which certificate, on which
                // day. When the lab has not recorded that, the generic sentence prints - it is the
                // fallback, not a claim we make on its behalf.
                if (!string.IsNullOrWhiteSpace(data.StandardCalibratedBy) || data.StandardCertificateIssuedAtUtc is not null)
                {
                    var calibratedBy = OrEmpty(data.StandardCalibratedBy);
                    var certificate = OrEmpty(data.StandardCertificateNumber);
                    var issued = data.StandardCertificateIssuedAtUtc is null ? Empty : D(data.StandardCertificateIssuedAtUtc);
                    column.Item().Text(text =>
                    {
                        text.Span("Standards used to perform this Calibration are traceable to ").FontSize(7.5f).FontColor(Muted);
                        text.Span(Isolate(calibratedBy)).FontSize(7.5f);
                        text.Span($", certificate {certificate}, issued {issued}. ").FontSize(7.5f);
                        text.Span("Its own certificate carries the chain upward to the national standard.").FontSize(7.5f).FontColor(Muted);
                    });
                }
                else
                {
                    column.Item().Text("Standards used to perform this Calibration are traceable to national or international standards and SI units.")
                        .FontSize(7.5f).FontColor(Muted);
                }

                column.Item().PaddingTop(2).Element(c => SectionTitle(c, "CALIBRATION Method"));
                column.Item().Text($"The calibration takes place according to {OrEmpty(data.Procedure)}. By the direct comparison of the measured values of the object with those of the reference or working standard.")
                    .FontSize(7.5f);
            }

            // His accredited and unaccredited faces carry no readings table and no tolerance line:
            // they end at the method and the signatures. The internal form is one page in his
            // workbook, so the measurements stay on it.
            if (data.TemplateCode == "N/523/4-A")
            {
                column.Item().PaddingTop(2).Element(c => PointsTable(c, data));
            }

            if (data.TraceabilityIncomplete || !data.DecisionPossible)
            {
                column.Item().PaddingTop(2).Border(1).BorderColor(Danger).Padding(5).Text(text =>
                {
                    if (!data.DecisionPossible)
                    {
                        text.Span("لا يمكن الحكم / No decision: ").FontSize(8).Bold().FontColor(Danger);
                        text.Span("حد القبول غير مضبوط لهذا الجهاز. ").FontSize(8).FontColor(Danger);
                    }

                    if (data.TraceabilityIncomplete)
                    {
                        text.Span("تتبع ناقص / Traceability incomplete: ").FontSize(8).Bold().FontColor(Danger);
                        text.Span("لم يُسجل معيار مرجعي لهذا المعمل.").FontSize(8).FontColor(Danger);
                    }
                });
            }

            column.Item().PaddingTop(6).ShowEntire().Element(c => Signatures(c, data));
        });
    }

    private static void PartyBlock(IContainer container, string title, FormParty party)
    {
        container.Border(1).BorderColor(Line).Padding(5).Column(column =>
        {
            column.Item().Text(title).FontSize(7.5f).Bold().FontColor(Accent);
            column.Item().Text(text => { text.Span("Name : ").FontSize(7.5f).FontColor(Muted); text.Span(OrEmpty(party.Name)).FontSize(8); });
            column.Item().Text(text => { text.Span("Address : ").FontSize(7.5f).FontColor(Muted); text.Span(OrEmpty(party.Address)).FontSize(8); });
            column.Item().Text(text => { text.Span("Tel : ").FontSize(7.5f).FontColor(Muted); text.Span(OrEmpty(party.Telephones)).FontSize(8); });
            column.Item().Text(text => { text.Span("Fax : ").FontSize(7.5f).FontColor(Muted); text.Span(OrEmpty(party.Faxes)).FontSize(8); });
        });
    }

    private static void SectionTitle(IContainer container, string title)
    {
        container.Background("#eef4f1").PaddingVertical(2).PaddingHorizontal(4)
            .Text(title).FontSize(8).Bold().FontColor(Accent);
    }

    private static void Pairs(IContainer container, (string Label, string Value) left, (string Label, string Value) right)
    {
        container.Row(row =>
        {
            row.RelativeItem().Text(text =>
            {
                text.Span(left.Label + " ").FontSize(7.5f).FontColor(Muted);
                text.Span(left.Value).FontSize(8);
            });

            row.RelativeItem().Text(text =>
            {
                text.Span(right.Label + " ").FontSize(7.5f).FontColor(Muted);
                text.Span(right.Value).FontSize(8);
            });
        });
    }

    private static void PointsTable(IContainer container, CalibrationFormData data)
    {
        var internalForm = data.TemplateCode == "N/523/4-A";
        var accredited = data.TemplateCode == "F/AD.P/11/03";

        // Ten points is the lab's real sheet, not an exception. The rows tighten so the table keeps
        // its place instead of pushing the signature block onto a page of its own.
        var dense = data.Points.Count > 6;
        var rowPad = dense ? 1.0f : 2f;
        var rowFont = dense ? 6.8f : 7.5f;

        container.Column(outer =>
        {
        outer.Item().Table(table =>
        {
            var columnCount = internalForm ? 4 : accredited ? 6 : 4;
            table.ColumnsDefinition(definition =>
            {
                for (var i = 0; i < columnCount; i++)
                {
                    definition.RelativeColumn();
                }
            });

            string[] headers = internalForm
                ? new[] { "M", "Nominal Reading ( UUT )", "Stander Reading", "Error" }
                : accredited
                    ? new[] { "M", "Nominal", "M1", "M2", "Mean", "Error" }
                    : new[] { "M", "Nominal Reading ( UUT )", "Stander Reading", "Error" };

            foreach (var header in headers)
            {
                table.Cell().Background("#eef4f1").PaddingVertical(rowPad).PaddingHorizontal(3)
                    .Text(header).FontSize(dense ? 6.4f : 7).Bold().FontColor(Accent);
            }

            foreach (var point in data.Points)
            {
                table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(point.Position.ToString()).FontSize(rowFont);
                table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Nominal)).FontSize(rowFont);

                if (accredited)
                {
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Run1)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Run2)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Mean)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Error)).FontSize(rowFont);
                }
                else
                {
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.StandardReading)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Error)).FontSize(rowFont);
                }
            }
        });

        if (internalForm)
        {
            outer.Item().PaddingTop(2).Text($"Unit ( {OrEmpty(data.Unit)} )").FontSize(7).FontColor(Muted);
        }
        });
    }

    private static void Signatures(IContainer container, CalibrationFormData data)
    {
        container.Row(row =>
        {
            foreach (var signature in data.Signatures.OrderBy(s => s.Slot))
            {
                row.RelativeItem().PaddingRight(8).Column(column =>
                {
                    column.Item().Text(signature.Role).FontSize(7.5f).FontColor(Muted);
                    column.Item().PaddingTop(2).LineHorizontal(0.8f).LineColor(Line);
                    column.Item().PaddingTop(1).Text(OrEmpty(signature.Name)).FontSize(8.5f).Bold();
                    column.Item().Text(OrEmpty(signature.Position)).FontSize(7).FontColor(Muted);
                });
            }
        });
    }

    private static void Footer(IContainer container, CalibrationFormData data, bool includeText = true)
    {
        container.Column(column =>
        {
            if (includeText && !string.IsNullOrWhiteSpace(data.FooterText))
            {
                column.Item().PaddingBottom(3).Text(data.FooterText).FontSize(6.5f).FontColor(Muted);
            }

            column.Item().BorderTop(1).BorderColor(Line).PaddingTop(3).Row(row =>
            {
                row.RelativeItem().Text(data.TemplateCode).FontSize(7).FontColor(Muted);
                row.RelativeItem().AlignCenter().Text(text =>
                {
                    text.Span("Page No : ").FontSize(7).FontColor(Muted);
                    text.CurrentPageNumber().FontSize(7).FontColor(Muted);
                    text.Span(" / ").FontSize(7).FontColor(Muted);
                    text.TotalPages().FontSize(7).FontColor(Muted);
                });
                row.AutoItem().Text(text =>
                {
                    text.Span("صفحة ").FontSize(7).FontColor(Muted);
                    text.CurrentPageNumber().FontSize(7).FontColor(Muted);
                    text.Span(" / ").FontSize(7).FontColor(Muted);
                    text.TotalPages().FontSize(7).FontColor(Muted);
                });
            });
        });
    }

    // ---------- page 2: the accredited record sheet ----------

    /// <summary>
    /// His page 2, block for block: the note about the red cells, the customer and laboratory blocks,
    /// the UUT and the standard side by side, the two signatures under "Calibration responsible", the
    /// zero deviation block, Sequence C, and the Evaluation table with his own columns - including
    /// zero deviation and resolution, and one uncertainty column rather than our two. Where his sheet
    /// prints a value we do not hold, it prints the same dash his blanks carry, never a zero.
    /// </summary>
    private static void RecordSheetPage(PageDescriptor page, CalibrationFormData data)
    {
        page.Size(PageSizes.A4);
        page.Margin(16);
        page.DefaultTextStyle(style => style.FontFamily("Amiri").FontSize(8).FontColor(Ink));

        // His Record Sheet sheet carries no letterhead: it opens with the note about the red cells.
        page.Content().PaddingTop(4).Column(column =>
        {
            // His real sheet carries ten points; five leave room. The rows tighten when the sheet is
            // full so the record sheet stays the two pages his paper is.
            var dense = data.Points.Count > 6;
            var rowPad = dense ? 0.5f : 2.4f;
            var rowFont = dense ? 5.9f : 7.5f;
            var headFont = dense ? 5.6f : 6.6f;

            column.Spacing(dense ? 0.5f : 2.4f);

            column.Item().Text("ملحوظة : كل البيانات باللون الأحمر تملئ عن طريق مسؤل المعاير")
                .FontSize(dense ? 6f : 7f).FontColor(Danger);
            column.Item().AlignCenter().Text("Record Sheet").FontSize(dense ? 10.5f : 12).Bold();
            column.Item().Element(c => Pairs(c,
                ("Issue Date :", D(data.IssueDateUtc)),
                ("Certificate No :", OrEmpty(data.CertificateNumber))));

            // His page 2 puts the customer on the left and the laboratory on the right - the reverse
            // of page 1. The paper wins over what reads more naturally to us.
            column.Item().Row(row =>
            {
                row.RelativeItem().PaddingRight(5).Element(c => PartyBlock(c, "CUSTOMER DATA", data.Customer));
                row.RelativeItem().Element(c => PartyBlock(c, "LABORATROY DATA", data.Lab));
            });

            column.Item().Row(row =>
            {
                row.RelativeItem().PaddingRight(5).Element(c => DeviceBlock(c, "UNIT UNDER TEST ( UUT ) DATA", new[]
                {
                    ("Description", OrEmpty(data.Device.Description)),
                    ("ID.Number / Cod", OrEmpty(data.Device.Code)),
                    ("Serial Number", OrEmpty(data.Device.SerialNumber)),
                    ("Manufacture", OrEmpty(data.Device.Manufacture)),
                    ("Model Number / Type", OrEmpty(data.Device.ModelType)),
                    ("Range", OrEmpty(data.Device.Range)),
                    ("Accuracy", data.Device.AccuracyClassPercent is null
                        ? Empty
                        : Isolate($"± {N(data.Device.AccuracyClassPercent)} % FS")),
                    ("resolution", OrEmpty(data.Device.Resolution))
                }, dense, headFont));
                row.RelativeItem().Element(c => DeviceBlock(c, "Stander Used Calibration", new[]
                {
                    ("Noun", OrEmpty(data.Standard.Description)),
                    ("ID. Number / Cod", Empty),
                    ("Serial Number", OrEmpty(data.Standard.SerialNumber)),
                    ("Manufacture", Empty),
                    ("Model Number / Type", OrEmpty(data.Standard.Type)),
                    ("Range", OrEmpty(data.Standard.Range)),
                    ("Accuracy", data.Standard.Uncertainty is null
                        ? Empty
                        : Isolate($"± {N(data.Standard.Uncertainty)} {data.Standard.UncertaintyUnit}".Trim())),
                    ("resolution", OrEmpty(data.Standard.Resolution))
                }, dense, headFont));
            });

            column.Item().Row(row =>
            {
                row.RelativeItem().Text(text => { text.Span("Calibration date").FontSize(headFont).FontColor(Muted); text.Span("  " + D(data.CalibrationDateUtc)).FontSize(rowFont); });
                row.RelativeItem().Text(text => { text.Span("Calibration due date").FontSize(headFont).FontColor(Muted); text.Span("  " + D(data.DueDateUtc)).FontSize(rowFont); });
                row.RelativeItem().Text(text => { text.Span("Calibration due date Stander").FontSize(headFont).FontColor(Muted); text.Span("  " + D(data.Standard.DueDateUtc)).FontSize(rowFont); });
            });

            column.Item().Element(c => SectionTitle(c, "Calibration information"));
            column.Item().Element(c => Pairs(c,
                ("Calibration Procedure", OrEmpty(data.Procedure)),
                ("Environmental Conditions", $"Temperature : {OrEmpty(data.TemperatureLimits)}")));
            column.Item().Element(c => Pairs(c,
                ("R. Humidity :", OrEmpty(data.HumidityLimits)),
                ("Place of Calibration :", OrEmpty(data.Place))));

            // His blocks carry their title on the same line as the values, which is also what lets
            // ten points and the budget share this page.
            column.Item().Row(row =>
            {
                row.AutoItem().PaddingRight(6).Text("Record Temperature").FontSize(headFont).Bold().FontColor(Accent);
                foreach (var (label, value) in new[]
                {
                    ("at start", data.TemperatureStartC is null ? Empty : $"{N(data.TemperatureStartC)} °C"),
                    ("at end", data.TemperatureEndC is null ? Empty : $"{N(data.TemperatureEndC)} °C"),
                    ("T, Av.", data.TemperatureStartC is null || data.TemperatureEndC is null
                        ? Empty
                        : $"{N(Math.Round((data.TemperatureStartC.Value + data.TemperatureEndC.Value) / 2m, 2))} °C"),
                    ("ΔT", data.TemperatureStartC is null || data.TemperatureEndC is null
                        ? Empty
                        : $"{N(Math.Abs(data.TemperatureEndC.Value - data.TemperatureStartC.Value))} °C")
                })
                {
                    row.RelativeItem().Text(text => { text.Span(label + " : ").FontSize(headFont).FontColor(Muted); text.Span(value).FontSize(rowFont); });
                }
            });

            // His sheet signs twice here: the technician who ran it and the one who approved it.
            var responsible = data.Signatures
                .Where(s => s.Role.Contains("Calibrated", StringComparison.OrdinalIgnoreCase)
                            || s.Role.Contains("Approved", StringComparison.OrdinalIgnoreCase))
                .OrderBy(s => s.Slot)
                .ToList();
            if (responsible.Count > 0)
            {
                column.Item().Element(c => SectionTitle(c, "Calibration responsible"));
                column.Item().Row(row =>
                {
                    foreach (var signature in responsible)
                    {
                        row.RelativeItem().PaddingRight(8).Column(cell =>
                        {
                            cell.Item().Text(signature.Role).FontSize(headFont).FontColor(Muted);
                            cell.Item().PaddingTop(1).LineHorizontal(0.8f).LineColor(Line);
                            cell.Item().PaddingTop(1).Text(OrEmpty(signature.Name)).FontSize(rowFont + 1).Bold();
                            cell.Item().Text(OrEmpty(signature.Position)).FontSize(headFont).FontColor(Muted);
                        });
                    }
                });
            }

            column.Item().Row(row =>
            {
                row.AutoItem().PaddingRight(6).Text("zero deviation").FontSize(headFont).Bold().FontColor(Accent);
                foreach (var (label, value) in new[]
                {
                    ("Before M1", N(data.ZeroBeforeM1)),
                    ("Before M2", N(data.ZeroBeforeM2)),
                    ("after 3rd run", N(data.ZeroAfterThirdRun)),
                    ("Reference zero deviation", N(data.ReferenceZeroDeviation))
                })
                {
                    row.RelativeItem().Text(text => { text.Span(label + " : ").FontSize(headFont).FontColor(Muted); text.Span(value).FontSize(rowFont); });
                }
            });

            column.Item().Element(c => SectionTitle(c, "Sequence C"));
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(dense ? 18 : 24);
                    for (var i = 0; i < 3; i++)
                    {
                        columns.RelativeColumn();
                    }
                });

                foreach (var header in new[] { "No.", "Nominal", "M1", "M2" })
                {
                    table.Cell().Background("#eef4f1").PaddingVertical(rowPad).PaddingHorizontal(3).Text(header).FontSize(headFont).Bold().FontColor(Accent);
                }

                // His sheet repeats the unit under each column instead of a legend beside the table.
                table.Cell().Text(string.Empty);
                table.Cell().PaddingHorizontal(3).Text("Reading").FontSize(headFont - 0.5f).FontColor(Muted);
                table.Cell().PaddingHorizontal(3).Text(OrEmpty(data.Unit)).FontSize(headFont - 0.5f).FontColor(Muted);
                table.Cell().PaddingHorizontal(3).Text(OrEmpty(data.Unit)).FontSize(headFont - 0.5f).FontColor(Muted);

                foreach (var point in data.Points)
                {
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(point.Position.ToString()).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Nominal)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Run1)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Run2)).FontSize(rowFont);
                }
            });

            // His Evaluation columns, in his order. "uncertainty" is one column on his sheet; it is
            // printed from the expanded uncertainty, and Uc stays stored but unprinted until he says
            // which of the two his column means.
            column.Item().Element(c => SectionTitle(c, "Evaluation"));
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(dense ? 18 : 24);
                    for (var i = 0; i < 8; i++)
                    {
                        columns.RelativeColumn();
                    }
                });

                foreach (var header in new[] { "No.", "Nominal", "mean", "zero deviation", "Hysteresis", "Drift", "resolution", "error", "uncertainty" })
                {
                    table.Cell().Background("#eef4f1").PaddingVertical(rowPad).PaddingHorizontal(2).Text(header).FontSize(headFont).Bold().FontColor(Accent);
                }

                foreach (var point in data.Points)
                {
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(2).Text(point.Position.ToString()).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(2).Text(N(point.Nominal)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(2).Text(N(point.Mean)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(2).Text(N(data.ReferenceZeroDeviation)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(2).Text(N(point.Hysteresis)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(2).Text(N(point.Drift)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(2).Text(N(point.Resolution)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(2).Text(N(point.Error)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(2)
                        .Text(data.BudgetIncomplete ? "—" : N(point.UncertaintyExpanded)).FontSize(rowFont)
                        .FontColor(data.BudgetIncomplete ? Danger : Ink);
                }
            });

            if (data.BudgetIncomplete)
            {
                var missing = string.Join(" · ", data.UnevaluatedComponents ?? Array.Empty<string>());
                column.Item().PaddingTop(0.5f).Border(1).BorderColor(Danger).Padding(2.5f).Text(text =>
                {
                    text.Span("ميزانية عدم اليقين غير مكتملة / incomplete: ").FontSize(6.2f).Bold().FontColor(Danger);
                    text.Span($"لم تُقيَّم {missing} — لا تُطبع uncertainty / not printed until every component is evaluated.").FontSize(6.2f).FontColor(Danger);
                });
            }

            if (data.Budget)
            {
                column.Item().PaddingTop(1).ShowEntire().Column(budget =>
                {
                    budget.Item().Background("#eef4f1").PaddingVertical(dense ? 1f : 2f).PaddingHorizontal(4)
                        .Text("Uncertainty budget (Ui, divisors: normal 2, rectangular √3, K=2)")
                        .FontSize(dense ? 5.6f : 8).Bold().FontColor(Accent);
                    budget.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(dense ? 18 : 24);
                            for (var i = 0; i < 9; i++)
                            {
                                columns.RelativeColumn();
                            }
                        });

                        foreach (var header in new[] { "No.", "U st", "U st,Drift", "U temp", "U st,error", "U st,res", "U zero dev.", "U hysteresis", "U uut,res", "U head" })
                        {
                            table.Cell().Background("#eef4f1").PaddingVertical(0.15f).PaddingHorizontal(2).Text(header).FontSize(dense ? 5f : 6.4f).Bold().FontColor(Accent);
                        }

                        var root3 = (decimal)Math.Sqrt(3);
                        foreach (var point in data.Points)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.6f).PaddingHorizontal(2).Text(point.Position.ToString()).FontSize(dense ? 5f : 6.6f);
                            table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.15f).PaddingHorizontal(2).Text(N(Div(point.UStd, 2m))).FontSize(dense ? 5f : 6.6f);
                            table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.15f).PaddingHorizontal(2).Text(N(Div(point.UStdDrift, root3))).FontSize(dense ? 5f : 6.6f);
                            table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.15f).PaddingHorizontal(2).Text(N(Div(point.UTemperature, root3))).FontSize(dense ? 5f : 6.6f);
                            table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.15f).PaddingHorizontal(2).Text(N(Div(point.UStdError, 2m))).FontSize(dense ? 5f : 6.6f);
                            table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.15f).PaddingHorizontal(2).Text(N(Div(point.UStdResolution, root3))).FontSize(dense ? 5f : 6.6f);
                            table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.15f).PaddingHorizontal(2).Text(N(Div(point.UZeroDeviation, root3))).FontSize(dense ? 5f : 6.6f);
                            table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.15f).PaddingHorizontal(2).Text(N(Div(point.UHysteresis, root3))).FontSize(dense ? 5f : 6.6f);
                            table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.15f).PaddingHorizontal(2).Text(N(Div(point.UutResolution, root3))).FontSize(dense ? 5f : 6.6f);
                            table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.15f).PaddingHorizontal(2).Text(N(Div(point.UHead, root3))).FontSize(dense ? 5f : 6.6f);
                        }
                    });
                });
            }
        });
        page.Footer().Element(footer => Footer(footer, data, includeText: false));
    }

    /// <summary>One titled block of label/value rows, as his page 2 carries the UUT and the standard.</summary>
    private static void DeviceBlock(IContainer container, string title, (string Label, string Value)[] rows, bool dense, float font)
    {
        container.Border(1).BorderColor(Line).Column(column =>
        {
            column.Item().Background("#eef4f1").PaddingVertical(1.5f).PaddingHorizontal(4).Text(title).FontSize(font + 0.4f).Bold().FontColor(Accent);

            // Two label/value pairs per line, the way his sheet lays these blocks out.
            for (var i = 0; i < rows.Length; i += 2)
            {
                var left = rows[i];
                var right = i + 1 < rows.Length ? rows[i + 1] : (Label: string.Empty, Value: string.Empty);
                column.Item().PaddingHorizontal(4).PaddingVertical(dense ? 0.4f : 1.2f).Row(row =>
                {
                    row.RelativeItem().Text(text =>
                    {
                        text.Span(left.Label + "  ").FontSize(font).FontColor(Muted);
                        text.Span(left.Value).FontSize(font + 0.6f);
                    });
                    row.RelativeItem().Text(text =>
                    {
                        if (right.Label.Length == 0) return;
                        text.Span(right.Label + "  ").FontSize(font).FontColor(Muted);
                        text.Span(right.Value).FontSize(font + 0.6f);
                    });
                });
            }
        });
    }

    // ---------- page 2: the unaccredited results page ----------

    private static void ResultsPage(PageDescriptor page, CalibrationFormData data)
    {
        page.Size(PageSizes.A4);
        page.Margin(16);
        page.DefaultTextStyle(style => style.FontFamily("Amiri").FontSize(8).FontColor(Ink));

        page.Header().Element(header => Letterhead(header, data));
        page.Content().PaddingTop(4).Column(column =>
        {
            column.Spacing(3);
            column.Item().AlignCenter().Text("Calibration results").FontSize(12).Bold();

            column.Item().Element(c => Pairs(c,
                ("Description :", OrEmpty(data.Device.Description)),
                ("Certificate No :", OrEmpty(data.CertificateNumber))));
            column.Item().Element(c => Pairs(c,
                ("Range :", OrEmpty(data.Device.Range)),
                ("Accuracy :", data.AccuracyClassPercent is null ? Empty : $"± {N(data.AccuracyClassPercent)} % FS")));
            column.Item().Element(c => Pairs(c,
                ("Calibration date :", D(data.CalibrationDateUtc)),
                ("Calibration due date :", D(data.DueDateUtc))));

            column.Item().PaddingTop(2).Element(c => PointsTable(c, data));

            column.Item().PaddingTop(2).Text(text =>
            {
                // His sheet states this as a class, not as a pressure: "Tolerance = 2 % FS".
                text.Span("Tolerance = Accuracy Class % * FS  →  ").FontSize(8).Bold();
                text.Span(data.AccuracyClassPercent is null ? "— (يُستكمل)" : $"{N(data.AccuracyClassPercent)} % FS")
                    .FontSize(8).Bold().FontColor(data.AccuracyClassPercent is null ? Danger : Accent);
            });
        });
        page.Footer().Element(footer => Footer(footer, data));
    }
}
