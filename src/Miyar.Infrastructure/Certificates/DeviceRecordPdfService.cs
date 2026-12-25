using Miyar.Application.Certificates;
using Miyar.Infrastructure.Formatting;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Miyar.Infrastructure.Certificates;

/// <summary>
/// One device's record, printed on the same sheet as the certificate: the organisation's mark in the
/// corner, the same letterhead, the same footer. It carries the old system's البيانات الأساسية fields
/// in that screen's order, because a technician moving between the two should not have to look for
/// a field in a different place, and a field the register never held prints as a dash rather than a
/// blank that reads like a zero.
/// </summary>
public sealed class DeviceRecordPdfService
{
    private const string Ink = "#1d2a30";
    private const string Muted = "#6b7b84";
    private const string Line = "#c9d4d8";
    private const string Accent = "#0b6b5b";
    private const string Empty = "—";

    private static readonly string[] LetterheadAr =
    {
        "الهيئة العربية للتصنيع",
        "مصنع الطائرات",
        "قطاع الجودة",
        "الإدارة العامة للمعامل"
    };

    private static readonly string[] LetterheadEn = { "A.O. I", "A.C. F", "Quality Sector", "Gen Department Lab" };

    private static byte[]? _logo;
    private static bool _logoLoaded;

    public byte[] Render(DeviceRecordData data) => Build(data).GeneratePdf();

    private static byte[]? LogoBytes()
    {
        if (_logoLoaded)
        {
            return _logo;
        }

        _logoLoaded = true;
        var path = Path.Combine(AppContext.BaseDirectory, "Certificates", "aoi-logo.png");
        if (File.Exists(path))
        {
            _logo = File.ReadAllBytes(path);
        }

        return _logo;
    }

    private static string D(DateTime? value) => value is null ? Empty : PrintedDate.DayEnglish(value.Value);
    private static string T(string? value) => string.IsNullOrWhiteSpace(value) ? Empty : value!.Trim();
    private static string N(int? value) => value is null ? Empty : value.Value.ToString();

    private static Document Build(DeviceRecordData data) =>
        Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(16);
                page.DefaultTextStyle(style => style.FontFamily("Amiri").FontSize(8.5f).FontColor(Ink));

                page.Header().Element(header => Letterhead(header, data));
                page.Content().PaddingTop(6).Element(content => Body(content, data));
                page.Footer().Element(Footer);
            });
        });

    private static void Letterhead(IContainer container, DeviceRecordData data)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(left =>
                {
                    foreach (var line in LetterheadEn)
                    {
                        left.Item().Text(line).FontSize(8).Bold();
                    }
                });

                row.RelativeItem().AlignCenter().Column(center =>
                {
                    center.Item().AlignCenter().Text("Device record").FontSize(8).Bold();
                    if (!string.IsNullOrWhiteSpace(data.AccreditationNumber))
                    {
                        center.Item().AlignCenter().Text($"CAB # {data.AccreditationNumber}").FontSize(8).Bold();
                    }
                });

                row.RelativeItem().AlignRight().Column(right =>
                {
                    foreach (var line in LetterheadAr)
                    {
                        right.Item().AlignRight().Text(line).FontSize(8).Bold();
                    }
                });

                if (LogoBytes() is { } logo)
                {
                    row.AutoItem().PaddingLeft(6).Height(30).Image(logo).FitArea();
                }
            });

            column.Item().PaddingTop(4).Row(row =>
            {
                row.RelativeItem().Text(text =>
                {
                    text.Span("Device : ").FontSize(9);
                    text.Span(T(data.DeviceCode ?? data.Label)).FontSize(10).Bold();
                });
                row.RelativeItem().AlignRight().Text(text =>
                {
                    text.Span("Printed : ").FontSize(9).FontColor(Muted);
                    text.Span(D(data.PrintedAtUtc)).FontSize(9);
                });
            });

            column.Item().PaddingTop(3).LineHorizontal(1).LineColor(Accent);
        });
    }

    private static void Body(IContainer container, DeviceRecordData data)
    {
        container.Column(column =>
        {
            column.Spacing(4);

            column.Item().Element(c => Section(c, "IDENTIFICATION"));
            column.Item().Element(c => Pairs(c,
                ("Device number", T(data.DeviceCode ?? data.Label)),
                ("Device type", T(data.DeviceType))));
            column.Item().Element(c => Pairs(c,
                ("Classification code", T(data.ClassificationCode)),
                ("Activity code", T(data.ActivityCode))));
            column.Item().Element(c => Pairs(c,
                ("Rank code", T(data.RankCode)),
                ("Centre", T(data.CentreCode))));
            column.Item().Element(c => Pairs(c,
                ("Responsible registrar", T(data.ResponsibleName)),
                ("Registry number", T(data.ResponsibleRegisterNumber))));
            column.Item().Element(c => Pairs(c,
                ("Workshop / administration", T(data.Workshop)),
                ("Department", T(data.DepartmentNameEn ?? data.DepartmentNameAr))));

            column.Item().Element(c => Section(c, "CALIBRATION PLACES"));
            column.Item().Element(c => Pairs(c,
                ("First place", T(data.CalibrationLocation)),
                ("Second place", T(data.CalibrationLocation2))));
            column.Item().Element(c => Pairs(c,
                ("First place week / year", $"{N(data.CalibrationWeek)} / {N(data.CalibrationYear)}"),
                ("Second place week / year", $"{N(data.CalibrationWeek2)} / {N(data.CalibrationYear2)}")));
            column.Item().Element(c => Pairs(c,
                ("First place last date", D(data.LastCalibrationDate)),
                ("Second place last date", D(data.LastCalibrationDate2))));
            column.Item().Element(c => Pairs(c,
                ("Last report date", D(data.LastReportDate)),
                ("", "")));

            column.Item().Element(c => Section(c, "INSTRUMENT"));
            column.Item().Element(c => Pairs(c,
                ("Item", T(data.ItemName)),
                ("Supplier", T(data.SupplierName))));
            column.Item().Element(c => Pairs(c,
                ("Model / P.N", T(data.ModelType ?? data.PartNumber)),
                ("Serial number", T(data.SerialNumber))));
            column.Item().Element(c => Pairs(c,
                ("Range", T(data.Range)),
                ("Accuracy", T(data.Accuracy ?? data.AcceptanceCriteria))));
            column.Item().Element(c => Pairs(c,
                ("Purchase date", D(data.PurchaseDate)),
                ("Service start date", D(data.ServiceStartDate))));

            column.Item().Element(c => Section(c, "SERVICE"));
            column.Item().Element(c => Pairs(c,
                ("Repair code", T(data.RepairCode)),
                ("Repair state", T(data.RepairState))));
            column.Item().Element(c => Pairs(c,
                ("Calibrating engineer", T(data.CalibratingEngineer)),
                ("Notes", T(data.Notes))));
        });
    }

    private static void Section(IContainer container, string title) =>
        container.Background("#eef4f1").PaddingVertical(2).PaddingHorizontal(4)
            .Text(title).FontSize(8).Bold().FontColor(Accent);

    /// <summary>
    /// True when the value is written in Arabic. The register's values are Arabic words - a person's
    /// name, a workshop - and an Arabic run sharing a line with a Latin label reorders and loses its
    /// shape, so each value sits on its own line, set in its own direction.
    /// </summary>
    private static bool HasArabic(string value) =>
        value.Any(ch => ch is >= '\u0600' and <= '\u06FF');

    private static void Field(IContainer container, (string Label, string Value) field)
    {
        if (string.IsNullOrEmpty(field.Label))
        {
            return;
        }

        container.Column(column =>
        {
            column.Item().Text(field.Label).FontSize(7).FontColor(Muted);
            column.Item().PaddingTop(1).Text(text =>
            {
                var span = text.Span(field.Value).FontSize(9.5f).FontColor(Ink);
                if (HasArabic(field.Value))
                {
                    span.DirectionFromRightToLeft();
                }
            });
        });
    }

    private static void Pairs(IContainer container, (string Label, string Value) left, (string Label, string Value) right) =>
        container.PaddingBottom(3).Row(row =>
        {
            row.RelativeItem().PaddingRight(10).Element(c => Field(c, left));
            row.RelativeItem().Element(c => Field(c, right));
        });

    private static void Footer(IContainer container)
    {
        container.BorderTop(1).BorderColor(Line).PaddingTop(3).Row(row =>
        {
            row.RelativeItem().Text("ن/202/52 · ACFQP-52-01").FontSize(7).FontColor(Muted);
            row.RelativeItem().AlignCenter().Text(text =>
            {
                text.Span("Page ").FontSize(7).FontColor(Muted);
                text.CurrentPageNumber().FontSize(7).FontColor(Muted);
                text.Span(" of ").FontSize(7).FontColor(Muted);
                text.TotalPages().FontSize(7).FontColor(Muted);
            });
        });
    }
}
