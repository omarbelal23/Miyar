using Miyar.Application.Abstractions;
using Miyar.Application.Printables;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

using Miyar.Infrastructure.Formatting;

namespace Miyar.Infrastructure.Printables;

/// <summary>
/// The two lab forms, laid out from the lab's own workbooks: 19 devices to a page, one device on
/// two rows, the header block repeated at the top of every page and the signature block at the
/// foot of every page. Nothing is invented: the columns, their order and their wording are the
/// form's, because a lab recognises the form by its columns.
/// </summary>
public class LabFormPdfService : ILabFormPdf
{
    private const int DevicesPerPage = 19;
    private const string Font = "Amiri";
    private const string Rule = "#3a4a56";
    private const string Ink = "#101820";

    private static readonly object FontLock = new();
    private static bool _fontsLoaded;

    static LabFormPdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Register(IReadOnlyList<PrintableDevice> devices, PrintableFormContext context) =>
        Build(devices, context, annualPlan: false);

    public byte[] AnnualPlan(IReadOnlyList<PrintableDevice> devices, PrintableFormContext context) =>
        Build(devices, context, annualPlan: true);

    private static byte[] Build(IReadOnlyList<PrintableDevice> devices, PrintableFormContext context, bool annualPlan)
    {
        EnsureFonts();

        var pages = Chunk(devices, DevicesPerPage);
        var total = Math.Max(1, pages.Count);

        return Document.Create(document =>
        {
            for (var index = 0; index < pages.Count; index++)
            {
                var pageDevices = pages[index];
                var pageNumber = index + 1;

                document.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    // Printer-safe margins. 12 pt was 4 mm, inside what most laser printers can
                    // physically reach, so the outer columns and the signature block were at risk
                    // of being cut off by the printer itself.
                    page.MarginHorizontal(12, Unit.Millimetre);
                    page.MarginVertical(9, Unit.Millimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(style => style.FontFamily(Font).FontSize(5.6f));

                    page.Header().Element(container => Header(container, context, annualPlan));
                    if (annualPlan)
                    {
                        page.Content().Element(container => PlanTable(container, pageDevices, context.Year));
                    }
                    else
                    {
                        page.Content().Element(container => RegisterTable(container, pageDevices));
                    }
                    page.Footer().Element(container => Footer(container, context, pageNumber, total, annualPlan));
                });
            }
        }).GeneratePdf();
    }

    private static List<List<PrintableDevice>> Chunk(IReadOnlyList<PrintableDevice> devices, int size)
    {
        var pages = new List<List<PrintableDevice>>();
        for (var i = 0; i < devices.Count; i += size)
        {
            pages.Add(devices.Skip(i).Take(size).ToList());
        }

        if (pages.Count == 0)
        {
            pages.Add(new List<PrintableDevice>());
        }

        return pages;
    }

    // ---------- header ----------

    private static void Header(IContainer container, PrintableFormContext context, bool annualPlan)
    {
        container.PaddingBottom(4).Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Text("ACFQP-52-01     إجراء رقم").FontSize(6.5f);
                row.RelativeItem().AlignCenter().Text(annualPlan ? "Appendix 3-1" : "Appendix 3-3").FontSize(6.5f);
            });

            column.Item().AlignCenter().PaddingTop(1).Text(annualPlan
                    ? "خطة المعايرة والصيانه السنوية  نموذج رقم  ( ن /200/52 )"
                    : "سجل حصر معدات  نموذج رقم  ( ن /202/52 )")
                .FontSize(11).Bold();

            if (annualPlan)
            {
                column.Item().AlignCenter().Text($"CALIBRATION & MAINTAINANCE PLAN FOR YEAR (  {context.Year}  )")
                    .FontSize(8).Bold();
                column.Item().Row(row =>
                {
                    row.RelativeItem().Text("Calibration area :  all labs").FontSize(6.5f);
                    row.RelativeItem().AlignRight().Text($"التاريخ : {PrintedDate.Day(context.IssueDate)}").FontSize(6.5f);
                });
            }
            else
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Text($"التاريخ : {PrintedDate.Day(context.IssueDate)}").FontSize(6.5f);
                    row.RelativeItem().AlignCenter().Text(context.LabName).FontSize(6.5f);
                    row.RelativeItem().AlignRight().Text(" ").FontSize(6.5f);
                });
            }
        });
    }

    // ---------- register (ن/202/52) ----------

    private static void RegisterTable(IContainer container, IReadOnlyList<PrintableDevice> devices)
    {
        // Widths follow the workbook's own column widths, so the printed page has the same shape.
        var widths = new[] { 4.7f, 25.7f, 9.7f, 7.1f, 6.9f, 8.7f, 15.7f, 8.6f, 14.7f, 5.7f, 5.6f, 7.6f, 10.0f };

        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                foreach (var width in widths)
                {
                    columns.RelativeColumn(width);
                }
            });

            table.Header(header =>
            {
                var lines = new (string One, string Two, string Three)[]
                {
                    ("NO", "", ""),
                    ("Item Description", "", "أسم الجهاز"),
                    ("Code", "كود", "الجهاز"),
                    ("P.N", "", "الموديل"),
                    ("S.N", "رقم", "المسلسل"),
                    ("Range", "", "المدى"),
                    ("User", "المسئول", "الإدارة"),
                    ("Cal", "Interval", "مدة المعايرة"),
                    ("Due date", "تاريخ انتهاء", "المعايرة"),
                    ("المركز", "الإدارة", ""),
                    ("الأسبوع", "الشهر", ""),
                    ("Acceptance", "Criteria", "معايير القبول"),
                    ("Remarks", "ملاحظات", "resolution")
                };

                foreach (var (one, two, three) in lines)
                {
                    header.Cell().Element(HeadCell).Column(column =>
                    {
                        column.Item().AlignCenter().Text(one).FontSize(4.9f).Bold();
                        if (two.Length > 0) column.Item().AlignCenter().Text(two).FontSize(4.9f);
                        if (three.Length > 0) column.Item().AlignCenter().Text(three).FontSize(4.9f);
                    });
                }
            });

            foreach (var device in devices)
            {
                Row(table, Cell, device.No.ToString(), 5.6f, center: true);
                Row(table, Cell, device.Description, 5.4f);
                Row(table, Cell, device.Code ?? "ــــــ", 5.6f, center: true);
                Row(table, Cell, device.PartNumber ?? "ــــــ", 5.4f, center: true);
                Row(table, Cell, device.SerialNumber ?? "ــــــ", 5.4f, center: true);
                Row(table, Cell, device.Range, 5.4f, center: true);
                Row(table, Cell, string.IsNullOrWhiteSpace(device.RegisterNumber)
                    ? device.User ?? ""
                    : $"{device.User}  ·  سجل : {device.RegisterNumber}", 5.4f);
                Row(table, Cell, device.IntervalMonths is null ? "" : $"{device.IntervalMonths} month", 5.6f, center: true);
                Row(table, Cell, device.DueDate?.ToString("dd/MM/yyyy") ?? "", 5.4f, center: true);
                Row(table, Cell, device.Centre ?? "", 5.4f, center: true);
                Row(table, Cell, device.Month?.ToString() ?? "", 5.6f, center: true);
                Row(table, Cell, device.Acceptance ?? "", 5.2f, center: true);
                Row(table, Cell, device.Resolution ?? "", 5.2f);

                // One row per device on this form. The workbook carried a second line per device
                // for its unit and register number, but on a printed sheet it read as a stray row
                // holding the word "month", so those facts now ride in the cells they belong to.
                Row(table, Cell, "", 5.2f);
                Row(table, Cell, "", 5.2f);
                Row(table, Cell, "", 5.2f);
                Row(table, Cell, "", 5.2f);
                Row(table, Cell, "", 5.2f);
            }
        });
    }

    // ---------- annual plan (ن/200/52) ----------

    private static void PlanTable(IContainer container, IReadOnlyList<PrintableDevice> devices, int planYear)
    {
        // One number column, not two: the workbook carried a serial column and a sequence column
        // that always hold the same number, and printing it twice reads as a mistake.
        var widths = new List<float> { 5.2f, 29.4f, 9.7f, 4.7f, 6.9f, 8.7f, 15.7f, 7.7f, 4.7f };
        widths.AddRange(Enumerable.Repeat(2.9f, 12));

        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                foreach (var width in widths)
                {
                    columns.RelativeColumn(width);
                }
            });

            table.Header(header =>
            {
                var fixedHeaders = new[] { "NO", "Item Description", "Code", "P.N", "S.N", "Range", "User", "Cal", "Date" };
                foreach (var label in fixedHeaders)
                {
                    header.Cell().Element(HeadCell).AlignCenter().Text(label).FontSize(5.2f).Bold();
                }

                for (var month = 1; month <= 12; month++)
                {
                    header.Cell().Element(HeadCell).AlignCenter().Text(month.ToString()).FontSize(5.2f).Bold();
                }
            });

            foreach (var device in devices)
            {
                Row(table, Cell, device.No.ToString(), 5.6f, center: true);
                Row(table, Cell, device.Description, 5.4f);
                Row(table, Cell, device.Code ?? "ــــــ", 5.6f, center: true);
                Row(table, Cell, device.PartNumber ?? "ــــــ", 5.4f, center: true);
                Row(table, Cell, device.SerialNumber ?? "ــــــ", 5.4f, center: true);
                Row(table, Cell, device.Range, 5.4f, center: true);
                Row(table, Cell, string.IsNullOrWhiteSpace(device.RegisterNumber)
                    ? device.User ?? ""
                    : $"{device.User}  ·  سجل : {device.RegisterNumber}", 5.4f);
                Row(table, Cell, device.IntervalMonths is null ? "" : $"{device.IntervalMonths} month", 5.6f, center: true);
                Row(table, Cell, "Plan", 5.4f, center: true);

                foreach (var mark in PlannedMonths(device, planYear))
                {
                    Row(table, Cell, mark, 5.4f, center: true);
                }

                // The second line of the device block: what the device is, its unit, the interval
                // unit, and the Exe. row left empty on purpose, to be filled in by hand when the
                // calibration is actually carried out. Exactly nine cells, one per fixed column.
                Row(table, Cell, "", 5.4f);
                Row(table, Cell, device.DeviceType == device.Description ? "" : device.DeviceType ?? "", 5.4f);
                Row(table, Cell, "", 5.4f);
                Row(table, Cell, "", 5.4f);
                Row(table, Cell, "", 5.4f);
                Row(table, Cell, device.Unit ?? "", 5.4f, center: true);
                Row(table, Cell, "", 5.4f);
                Row(table, Cell, device.IntervalMonths is null ? "" : "month", 5.4f, center: true);
                Row(table, Cell, "Exe.", 5.4f, center: true);

                for (var month = 1; month <= 12; month++)
                {
                    Row(table, Cell, "", 5.4f);
                }
            }
        });
    }

    /// <summary>
    /// The months of the plan year in which a device falls due. The marks are worked out from the
    /// device's own due date and its interval, walked forward and back into the plan year, so the
    /// row matches the date printed next to it. A device whose next due date is in another year
    /// gets no mark here, which is the truth: nothing of it falls due this year.
    /// </summary>
    private static IEnumerable<string> PlannedMonths(PrintableDevice device, int planYear)
    {
        var interval = Math.Clamp(device.IntervalMonths ?? 12, 1, 12);
        var marks = new bool[12];

        if (device.DueDate is { } due)
        {
            var cursor = due;
            var guard = 0;

            while (cursor.Year > planYear && guard++ < 240)
            {
                cursor = cursor.AddMonths(-interval);
            }

            while (cursor.Year < planYear && guard++ < 240)
            {
                cursor = cursor.AddMonths(interval);
            }

            while (cursor.Year == planYear && guard++ < 240)
            {
                marks[cursor.Month - 1] = true;
                cursor = cursor.AddMonths(interval);
            }
        }

        for (var month = 0; month < 12; month++)
        {
            yield return marks[month] ? "X" : "";
        }
    }

    // ---------- footer ----------

    private static void Footer(IContainer container, PrintableFormContext context, int pageNumber, int totalPages, bool annualPlan)
    {
        var blocks = annualPlan
            ? new[]
            {
                ("الأعتماد : مدير عام المعامل", "الأسم : مهندس / سامح صلاح ثابت"),
                ("المر اجعه : مدير إدارة المعايره", "الأسم : مهندسة / سماح عبد الرازق يوسف"),
                ("الإعداد : مهندس", "الأسم : مهندسة / ولاء محمد محمد")
            }
            : new[]
            {
                ("الإعداد : مهندس", "الأسم : مهندسة / ولاء محمد محمد"),
                ("المر اجعه : مدير إدارة المعايره", "الأسم : مهندسة / سماح عبد الرازق يوسف"),
                ("الأعتماد : مدير عام المعامل", "الأسم : مهندس / سامح صلاح ثابت")
            };

        container.PaddingTop(4).Column(column =>
        {
            column.Item().Row(row =>
            {
                foreach (var (title, name) in blocks)
                {
                    row.RelativeItem().Column(block =>
                    {
                        block.Item().AlignCenter().Text(title).FontSize(5.8f);
                        block.Item().AlignCenter().Text(name).FontSize(5.8f);
                        block.Item().AlignCenter().Text("التوقيع : /").FontSize(5.8f);
                    });
                }
            });

            column.Item().PaddingTop(6).Row(row =>
            {
                row.RelativeItem().Text($"Page ( {pageNumber} / {totalPages} )").FontSize(6);
                row.RelativeItem().AlignCenter().Text(context.IssueDate.ToString("dd/MM/yyyy")).FontSize(6);
                row.RelativeItem().AlignCenter().Text("Rev# (  0  )").FontSize(6);
                row.RelativeItem().AlignCenter().Text("Issue (  5  )").FontSize(6);
                row.RelativeItem().AlignRight().Text(annualPlan ? "N/52/200" : "N/52/202").FontSize(6);
            });
        });
    }

    // ---------- cell helpers ----------

    private static void Row(TableDescriptor table, Func<IContainer, IContainer> style, string text, float size, bool center = false)
    {
        var cell = table.Cell().Element(style);
        var target = center ? cell.AlignCenter() : cell;
        target.Text(text).FontSize(size);
    }

    private static IContainer Cell(IContainer container) =>
        container.BorderBottom(0.4f).BorderColor(Rule).PaddingVertical(1).PaddingHorizontal(1.5f);

    private static IContainer HeadCell(IContainer container) =>
        container.Border(0.5f).BorderColor(Rule).Background("#eef2f4").PaddingVertical(1.5f).PaddingHorizontal(1.5f);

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
                    FontManager.RegisterFontFromStream(stream);
                }
            }

            _fontsLoaded = true;
        }
    }
}
