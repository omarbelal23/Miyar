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
    private const int DevicesPerPage = LabFormTemplate.DevicesPerPage;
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
                row.RelativeItem().Text(LabFormTemplate.ProcedureLine).FontSize(6.5f);
                row.RelativeItem().AlignCenter().Text(annualPlan ? LabFormTemplate.PlanAppendix : LabFormTemplate.RegisterAppendix).FontSize(6.5f);
            });

            column.Item().AlignCenter().PaddingTop(1).Text(annualPlan
                    ? LabFormTemplate.PlanTitle
                    : LabFormTemplate.RegisterTitle)
                .FontSize(11).Bold();

            if (annualPlan)
            {
                // The marks have to explain themselves on the paper: a grid of X and تم with no key
                // is a sheet the client has to ask about.
                column.Item().AlignLeft().PaddingTop(1)
                    .Text("X = مخطط · تم = تم تنفيذه في هذا الشهر")
                    .FontSize(5.4f);
            }

            if (annualPlan)
            {
                column.Item().AlignCenter().Text($"{LabFormTemplate.PlanEnglishTitle} (  {context.Year}  )")
                    .FontSize(8).Bold();

                // The period is on the paper, so two exports of this form cannot be mistaken for
                // one another: one says "year 2027", another says "March 2027".
                if (!string.IsNullOrWhiteSpace(context.PeriodLabel))
                {
                    column.Item().AlignCenter().Text($"الفترة : {context.PeriodLabel}")
                        .FontSize(7).Bold();
                }
                column.Item().Row(row =>
                {
                    row.RelativeItem().Text(LabFormTemplate.CalAreaLine).FontSize(6.5f);
                    row.RelativeItem().AlignRight().Text($"التاريخ : {PrintedDate.Day(context.IssueDate)}").FontSize(6.5f);
                });
            }
            else
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Text($"التاريخ : {PrintedDate.Day(context.IssueDate)}").FontSize(6.5f);
                    row.RelativeItem().AlignCenter().Text(context.LabName).FontSize(6.5f);
                    row.RelativeItem().AlignRight()
                        .Text(string.IsNullOrWhiteSpace(context.PeriodLabel) ? " " : $"الفترة : {context.PeriodLabel}")
                        .FontSize(6.5f);
                });
            }
        });
    }

    // ---------- register (ن/202/52) ----------

    private static void RegisterTable(IContainer container, IReadOnlyList<PrintableDevice> devices)
    {
        // Widths follow the workbook's own column widths, so the printed page has the same shape.
        var widths = LabFormTemplate.RegisterWidths;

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
                var lines = LabFormTemplate.RegisterColumns;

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

                // One row per device on this form: thirteen cells, one under each of the thirteen
                // headers. The workbook carried a second line per device for its unit and register
                // number; on paper it read as a stray row holding the word "month", so those facts
                // now ride in the cells they belong to. The count matters: a cell too few shifts
                // every later row sideways, which is exactly what a printed sheet cannot survive.
            }
        });
    }

    // ---------- annual plan (ن/200/52) ----------

    private static void PlanTable(IContainer container, IReadOnlyList<PrintableDevice> devices, int planYear)
    {
        // One number column, not two: the workbook carried a serial column and a sequence column
        // that always hold the same number, and printing it twice reads as a mistake.
        var widths = new List<float>(LabFormTemplate.PlanWidths);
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
                var fixedHeaders = LabFormTemplate.PlanColumns;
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
                // The workbook's Date column holds the word "Plan" on the device's first line and
                // "Exe." on the second: they label the two lines of the block, not a date. With one
                // line per device there is nothing left for the pair to tell apart, so the cell stays
                // empty rather than repeating a heading down every row.
                Row(table, Cell, "", 5.4f, center: true);

                var executed = device.ExecutedMonths ?? Array.Empty<int>();

                for (var month = 1; month <= 12; month++)
                {
                    var planned = PlannedMonths(device, planYear).ElementAt(month - 1) == "X";
                    var done = executed.Contains(month);

                    if (done)
                    {
                        // The executed mark is the Arabic word, not a tick: Amiri carries no tick
                        // glyph and a missing glyph prints as an empty cell, which on this sheet
                        // would read as "nothing happened" - the opposite of the truth.
                        Row(table, Cell, "تم", 5.2f, center: true, bold: true);
                    }
                    else
                    {
                        Row(table, Cell, planned ? "X" : "", 5.4f, center: true);
                    }
                }

                // One line per device. The workbook's block carried a second line under each device
                // for its unit, its interval unit and an empty "Exe." row; on paper that second line
                // read as a stray row holding "MPa", "month" and "Exe." with no device beside them.
                // The unit and the interval ride in the cells above, and the execution column is
                // signed on the sheet itself.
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
        var blocks = annualPlan ? LabFormTemplate.PlanFooter : LabFormTemplate.RegisterFooter;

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
                        block.Item().AlignCenter().Text(LabFormTemplate.SignatureLine).FontSize(5.8f);
                    });
                }
            });

            column.Item().PaddingTop(6).Row(row =>
            {
                row.RelativeItem().Text($"Page ( {pageNumber} / {totalPages} )").FontSize(6);
                row.RelativeItem().AlignCenter().Text(context.IssueDate.ToString("dd/MM/yyyy")).FontSize(6);
                row.RelativeItem().AlignCenter().Text(LabFormTemplate.Revision).FontFamily("DejaVu Sans").FontSize(6);
                row.RelativeItem().AlignCenter().Text(LabFormTemplate.Issue).FontSize(6);
                row.RelativeItem().AlignRight().Text(annualPlan ? LabFormTemplate.PlanCode : LabFormTemplate.RegisterCode).FontSize(6);
            });
        });
    }

    // ---------- cell helpers ----------

    private static void Row(
        TableDescriptor table,
        Func<IContainer, IContainer> style,
        string text,
        float size,
        bool center = false,
        string? font = null,
        bool bold = false)
    {
        var cell = table.Cell().Element(style);
        var target = center ? cell.AlignCenter() : cell;
        var textBlock = target.Text(text).FontSize(size);

        // Only where a glyph does not exist in Amiri: the tick that marks an executed month is in
        // DejaVu, so it is named explicitly rather than printed as an empty cell.
        if (font is not null)
        {
            textBlock.FontFamily(font);
        }

        if (bold)
        {
            textBlock.Bold();
        }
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
            // DejaVu carries the Latin punctuation Amiri has no glyph for - the "#" in the sheet's
            // "Rev# ( 0 )" among them, which printed as nothing and left the line reading "Rev".
            foreach (var file in new[] { "Amiri-Regular.ttf", "Amiri-Bold.ttf", "DejaVuSans.ttf" })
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
