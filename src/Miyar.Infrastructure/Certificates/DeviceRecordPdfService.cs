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
                    center.Item().AlignCenter().Text("بيانات الجهاز").FontSize(9).Bold();
                    center.Item().AlignCenter().Text("Device record").FontSize(7).FontColor(Muted);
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
                    text.Span("الجهاز").FontSize(9);
                    text.Span("  Device : ").FontSize(8).FontColor(Muted);
                    text.Span(T(data.DeviceCode ?? data.Label)).FontSize(10).Bold();
                });
                row.RelativeItem().AlignRight().Text(text =>
                {
                    text.Span("طُبع في").FontSize(9).FontColor(Muted);
                    text.Span("  Printed : ").FontSize(8).FontColor(Muted);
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

            column.Item().Element(c => Section(c, "التعريف", "IDENTIFICATION"));
            column.Item().Element(c => Pairs(c,
                ("رقم الجهاز", "Device number", T(data.DeviceCode ?? data.Label)),
                ("نوع الجهاز", "Device type", T(data.DeviceType))));
            column.Item().Element(c => Pairs(c,
                ("كود تصنيف الجهاز", "Classification code", T(data.ClassificationCode)),
                ("كود النشاط", "Activity code", T(data.ActivityCode))));
            column.Item().Element(c => Pairs(c,
                ("كود الترتيبة", "Rank code", T(data.RankCode)),
                ("المركز", "Centre", T(data.CentreCode))));
            column.Item().Element(c => Pairs(c,
                ("مسجل المسئول", "Responsible registrar", T(data.ResponsibleName)),
                ("رقم السجل", "Registry number", T(data.ResponsibleRegisterNumber))));
            column.Item().Element(c => Pairs(c,
                ("الورشة / الإدارة", "Workshop / administration", T(data.Workshop)),
                ("القسم", "Department", T(data.DepartmentNameAr ?? data.DepartmentNameEn))));

            column.Item().Element(c => Section(c, "أماكن المعايرة", "CALIBRATION PLACES"));
            column.Item().Element(c => Pairs(c,
                ("مكان المعايرة الأولى", "First place", T(data.CalibrationLocation)),
                ("مكان المعايرة الثانية", "Second place", T(data.CalibrationLocation2))));
            column.Item().Element(c => Pairs(c,
                ("الأسبوع / السنة", "Week / year", $"{N(data.CalibrationWeek)} / {N(data.CalibrationYear)}"),
                ("الأسبوع / السنة", "Week / year", $"{N(data.CalibrationWeek2)} / {N(data.CalibrationYear2)}")));
            column.Item().Element(c => Pairs(c,
                ("آخر تاريخ", "Last date", D(data.LastCalibrationDate)),
                ("آخر تاريخ", "Last date", D(data.LastCalibrationDate2))));
            column.Item().Element(c => Pairs(c,
                ("تاريخ آخر تقرير", "Last report date", D(data.LastReportDate)),
                ("", "", "")));

            column.Item().Element(c => Section(c, "الجهاز", "INSTRUMENT"));
            column.Item().Element(c => Pairs(c,
                ("الصنف", "Item", T(data.ItemName)),
                ("المورد", "Supplier", T(data.SupplierName))));
            column.Item().Element(c => Pairs(c,
                ("الموديل / رقم القطعة", "Model / P.N", T(data.ModelType ?? data.PartNumber)),
                ("الرقم المسلسل", "Serial number", T(data.SerialNumber))));
            column.Item().Element(c => Pairs(c,
                ("المدى", "Range", T(data.Range)),
                ("الدقة", "Accuracy", T(data.Accuracy ?? data.AcceptanceCriteria))));
            column.Item().Element(c => Pairs(c,
                ("تاريخ الشراء", "Purchase date", D(data.PurchaseDate)),
                ("تاريخ بدء الخدمة", "Service start date", D(data.ServiceStartDate))));

            column.Item().Element(c => Section(c, "الخدمة", "SERVICE"));
            column.Item().Element(c => Pairs(c,
                ("كود التصلحية", "Repair code", T(data.RepairCode)),
                ("حالة التصليح", "Repair state", T(data.RepairState))));
            column.Item().Element(c => Pairs(c,
                ("كود القائم بالمعايرة", "Calibrating engineer", T(data.CalibratingEngineer)),
                ("ملاحظات", "Notes", T(data.Notes))));
        });
    }

    /// <summary>
    /// A section band: the Arabic name the laboratory uses, with the English beneath it in small
    /// type, so the sheet reads in the language of the screen it came from and still files as the
    /// same document as the certificate.
    /// </summary>
    private static void Section(IContainer container, string arabic, string english) =>
        container.Background("#eef4f1").PaddingVertical(2).PaddingHorizontal(4).Column(column =>
        {
            column.Item().Text(arabic).FontSize(8.5f).Bold().FontColor(Accent);
            column.Item().Text(english).FontSize(6).FontColor(Muted);
        });

    /// <summary>
    /// True when the value is written in Arabic. The register's values are Arabic words - a person's
    /// name, a workshop - and an Arabic run sharing a line with a Latin label reorders and loses its
    /// shape, so each value is set in its own direction.
    /// </summary>
    private static bool HasArabic(string value) =>
        value.Any(ch => ch is >= '\u0600' and <= '\u06FF');

    private static void Field(IContainer container, (string Ar, string En, string Value) field)
    {
        if (string.IsNullOrEmpty(field.Ar))
        {
            return;
        }

        container.Row(row =>
        {
            row.AutoItem().Width(64).Column(label =>
            {
                label.Item().Text(field.Ar).FontSize(8).FontColor(Ink);
                label.Item().Text(field.En).FontSize(6.5f).FontColor(Muted);
            });

            row.RelativeItem().PaddingLeft(10).Text(text =>
            {
                var span = text.Span(field.Value).FontSize(9.5f).FontColor(Ink);
                if (HasArabic(field.Value))
                {
                    span.DirectionFromRightToLeft();
                }
            });
        });
    }

    private static void Pairs(
        IContainer container,
        (string Ar, string En, string Value) left,
        (string Ar, string En, string Value) right) =>
        container.PaddingBottom(5).Row(row =>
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
