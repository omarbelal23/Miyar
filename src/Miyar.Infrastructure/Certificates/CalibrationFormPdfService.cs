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
                column.Item().Text("Standards used to perform this Calibration are traceable to national or international standards and SI units.")
                    .FontSize(7.5f).FontColor(Muted);

                column.Item().PaddingTop(2).Element(c => SectionTitle(c, "CALIBRATION Method"));
                column.Item().Text($"The calibration takes place according to {OrEmpty(data.Procedure)}. By the direct comparison of the measured values of the object with those of the reference or working standard.")
                    .FontSize(7.5f);
            }

            column.Item().PaddingTop(2).Element(c => PointsTable(c, data));

            if (data.ToleranceBasis == "accuracy_class_fs")
            {
                column.Item().PaddingTop(2).Text(text =>
                {
                    text.Span("Tolerance = Accuracy Class % x FS  →  ").FontSize(8).Bold();
                    text.Span(data.Tolerance is null
                        ? "— (يُستكمل): لا تُحسب قبل تسجيل فئة الدقة على الجهاز"
                        : $"{N(data.Tolerance)} {data.Unit}").FontSize(8).Bold()
                        .FontColor(data.Tolerance is null ? Danger : Accent);
                });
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

    private static void Footer(IContainer container, CalibrationFormData data)
    {
        container.Column(column =>
        {
            if (!string.IsNullOrWhiteSpace(data.FooterText))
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

    private static void RecordSheetPage(PageDescriptor page, CalibrationFormData data)
    {
        page.Size(PageSizes.A4);
        page.Margin(16);
        page.DefaultTextStyle(style => style.FontFamily("Amiri").FontSize(8).FontColor(Ink));

        page.Header().Element(header => Letterhead(header, data));
        page.Content().PaddingTop(4).Column(column =>
        {
            // His real sheet carries ten points; five leave room. The rows tighten when the sheet is
            // full so the record sheet stays one page either way.
            var dense = data.Points.Count > 6;
            var rowPad = dense ? 0.6f : 3.2f;
            var rowFont = dense ? 6f : 8f;

            column.Spacing(dense ? 0.5f : 3);
            column.Item().AlignCenter().Text("Record Sheet").FontSize(dense ? 10.5f : 12).Bold();

            column.Item().Element(c => SectionTitle(c, "Environment & zero deviation"));
            column.Item().Element(c => Pairs(c,
                ("Temperature at start :", data.TemperatureStartC is null ? Empty : $"{N(data.TemperatureStartC)} °C"),
                ("at end :", data.TemperatureEndC is null ? Empty : $"{N(data.TemperatureEndC)} °C")));
            column.Item().Element(c => Pairs(c,
                ("T, Av. :", data.TemperatureStartC is null || data.TemperatureEndC is null
                    ? Empty
                    : $"{N(Math.Round((data.TemperatureStartC.Value + data.TemperatureEndC.Value) / 2m, 2))} °C"),
                ("ΔT :", data.TemperatureStartC is null || data.TemperatureEndC is null
                    ? Empty
                    : $"{N(Math.Abs(data.TemperatureEndC.Value - data.TemperatureStartC.Value))} °C")));
            column.Item().Element(c => Pairs(c,
                ("Before M1 :", N(data.ZeroBeforeM1)),
                ("Before M2 :", N(data.ZeroBeforeM2))));
            column.Item().Element(c => Pairs(c,
                ("After 3rd run :", N(data.ZeroAfterThirdRun)),
                ("Reference zero deviation :", N(data.ReferenceZeroDeviation))));

            column.Item().PaddingTop(2).Element(c => SectionTitle(c, "Sequence C"));
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(24);
                    for (var i = 0; i < 5; i++)
                    {
                        columns.RelativeColumn();
                    }
                });

                foreach (var header in new[] { "No.", "Nominal", "M1", "M2", "Mean", "Hysteresis" })
                {
                    table.Cell().Background("#eef4f1").PaddingVertical(2).PaddingHorizontal(3).Text(header).FontSize(7).Bold().FontColor(Accent);
                }

                foreach (var point in data.Points)
                {
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(point.Position.ToString()).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Nominal)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Run1)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Run2)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Mean)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Hysteresis)).FontSize(rowFont);
                }
            });

            column.Item().PaddingTop(2).Element(c => SectionTitle(c, "Evaluation"));
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(24);
                    for (var i = 0; i < 7; i++)
                    {
                        columns.RelativeColumn();
                    }
                });

                foreach (var header in new[] { "No.", "Nominal", "mean", "Hysteresis", "Drift", "error", "Uc", "U exp" })
                {
                    table.Cell().Background("#eef4f1").PaddingVertical(2).PaddingHorizontal(3).Text(header).FontSize(7).Bold().FontColor(Accent);
                }

                foreach (var point in data.Points)
                {
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(point.Position.ToString()).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Nominal)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Mean)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Hysteresis)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Drift)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Error)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(2).PaddingHorizontal(3)
                        .Text(data.BudgetIncomplete ? "—" : N(point.UCombined)).FontSize(7.5f)
                        .FontColor(data.BudgetIncomplete ? Danger : Ink);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(2).PaddingHorizontal(3)
                        .Text(data.BudgetIncomplete ? "—" : N(point.UncertaintyExpanded)).FontSize(7.5f)
                        .FontColor(data.BudgetIncomplete ? Danger : Ink);
                }
            });

            if (data.BudgetIncomplete)
            {
                var missing = string.Join(" · ", data.UnevaluatedComponents ?? Array.Empty<string>());
                column.Item().PaddingTop(2).Border(1).BorderColor(Danger).Padding(5).Text(text =>
                {
                    text.Span("ميزانية عدم اليقين غير مكتملة / Uncertainty budget incomplete: ").FontSize(7.5f).Bold().FontColor(Danger);
                    text.Span($"لم تُقيَّم: {missing}. لا تُطبع Uc ولا U exp حتى تُقيَّم كل المكوّنات.").FontSize(7.5f).FontColor(Danger);
                });
            }

            if (data.Drift)
            {
                column.Item().PaddingTop(2).Element(c => SectionTitle(c, "Drift"));
                column.Item().Text(text =>
                {
                    text.Span("Previous certificate : ").FontSize(7.5f).FontColor(Muted);
                    text.Span(OrEmpty(data.PreviousCertificateNumber)).FontSize(8);
                    text.Span("   dated ").FontSize(7.5f).FontColor(Muted);
                    text.Span(D(data.PreviousCertificateDateUtc)).FontSize(8);
                });
                column.Item().Text("Drift is this year's mean against the same point on the previous certificate. A point with no previous mean prints — rather than a zero.")
                    .FontSize(6.5f).FontColor(Muted);
            }

            if (data.Budget)
            {

                // The heading belongs to the table: a title left at the foot of the page over a
                // table that starts on the next one reads as a page that lost its content.
                column.Item().PaddingTop(2).ShowEntire().Column(budget =>
                {
                budget.Item().Element(c => SectionTitle(c, "Uncertainty budget (Ui, divisors: normal 2, rectangular √3, K=2)"));
                budget.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(24);
                        for (var i = 0; i < 9; i++)
                        {
                            columns.RelativeColumn();
                        }
                    });

                    foreach (var header in new[] { "No.", "U st", "U st,Drift", "U temp", "U st,error", "U st,res", "U zero dev.", "U hysteresis", "U uut,res", "U head" })
                    {
                        table.Cell().Background("#eef4f1").PaddingVertical(0.6f).PaddingHorizontal(2).Text(header).FontSize(5.6f).Bold().FontColor(Accent);
                    }

                    foreach (var point in data.Points)
                    {
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.6f).PaddingHorizontal(2).Text(point.Position.ToString()).FontSize(5.9f);
                        // The Ui row: each component over its divisor, which is what the combined
                        // uncertainty is built from. Normal components divide by 2, rectangular by √3.
                        var root3 = (decimal)Math.Sqrt(3);
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.6f).PaddingHorizontal(2).Text(N(Div(point.UStd, 2m))).FontSize(5.9f);
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.6f).PaddingHorizontal(2).Text(N(Div(point.UStdDrift, root3))).FontSize(5.9f);
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.6f).PaddingHorizontal(2).Text(N(Div(point.UTemperature, root3))).FontSize(5.9f);
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.6f).PaddingHorizontal(2).Text(N(Div(point.UStdError, 2m))).FontSize(5.9f);
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.6f).PaddingHorizontal(2).Text(N(Div(point.UStdResolution, root3))).FontSize(5.9f);
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.6f).PaddingHorizontal(2).Text(N(Div(point.UZeroDeviation, root3))).FontSize(5.9f);
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.6f).PaddingHorizontal(2).Text(N(Div(point.UHysteresis, root3))).FontSize(5.9f);
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.6f).PaddingHorizontal(2).Text(N(Div(point.UutResolution, root3))).FontSize(5.9f);
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(0.6f).PaddingHorizontal(2).Text(N(Div(point.UHead, root3))).FontSize(5.9f);
                    }
                });
                });
            }
        });
        page.Footer().Element(footer => Footer(footer, data));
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
                text.Span("Tolerance = Accuracy Class % x FS  →  ").FontSize(8).Bold();
                text.Span(data.Tolerance is null
                    ? "— (يُستكمل)"
                    : data.AccuracyClassPercent is null
                        ? $"{N(data.Tolerance)} {OrEmpty(data.Unit)}"
                        : $"{N(data.Tolerance)} {OrEmpty(data.Unit)}  ({N(data.AccuracyClassPercent)} % FS)").FontSize(8).Bold();
            });
        });
        page.Footer().Element(footer => Footer(footer, data));
    }
}
