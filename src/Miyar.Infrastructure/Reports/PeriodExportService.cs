using ClosedXML.Excel;
using Miyar.Application.Abstractions;
using Miyar.Application.Reports;
using Miyar.Infrastructure.Formatting;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Miyar.Infrastructure.Reports;

/// <summary>
/// A period as a file: the printed sheet and the workbook.
///
/// Both are built from the same PeriodReportDto the screen draws, so the paper cannot say
/// something the screen did not. That is why the export lives here and not in the browser:
/// a file gets emailed and quoted months later.
/// </summary>
public class PeriodExportService : IPeriodExport
{
    private const string Font = "Amiri";

    /// <summary>How many devices the printed sheet names before it says "and the rest is in the workbook".</summary>
    private const int PrintedDoneRows = 40;
    private static readonly object FontLock = new();
    private static bool _fontsLoaded;

    static PeriodExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Pdf(PeriodReportDto period, string labName) => BuildPdf(period, labName);

    public byte[] Excel(PeriodReportDto period, string labName) => BuildExcel(period, labName);

    public int PdfPageCount(PeriodReportDto period, string labName)
    {
        var bytes = BuildPdf(period, labName);
        var text = System.Text.Encoding.Latin1.GetString(bytes);
        var pages = System.Text.RegularExpressions.Regex.Matches(text, @"/Type\s*/Page[^s]").Count;

        if (pages > 0)
        {
            return pages;
        }

        var declared = System.Text.RegularExpressions.Regex.Match(text, @"/Count\s+(\d+)");

        return declared.Success && int.TryParse(declared.Groups[1].Value, out var count) ? count : 1;
    }

    private static byte[] BuildPdf(PeriodReportDto period, string labName)
    {
        EnsureFonts();

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(14, Unit.Millimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(style => style.FontFamily(Font).FontSize(10));

                page.Header().Element(container => Header(container, period, labName));
                page.Content().Element(container => Body(container, period));
                page.Footer().AlignCenter().Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(7.5f).FontColor("#6b7b75"));
                    text.Span("Miyar - ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static void Header(IContainer container, PeriodReportDto period, string labName)
    {
        container.PaddingBottom(4).Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Text(labName).FontSize(10).FontColor("#3c4c47");
                row.RelativeItem().AlignRight()
                    .Text($"أُعدّ في {PrintedDate.Day(period.GeneratedAtUtc)}")
                    .FontSize(8).FontColor("#6b7b75");
            });

            column.Item().PaddingTop(2).Text("تقرير فترة").FontSize(21).Bold().FontColor("#0c1a17");

            column.Item()
                .Text($"{PrintedDate.Day(period.From)} — {PrintedDate.Day(period.To)}")
                .FontSize(12.5f).FontColor("#0e7c66").Bold();

            column.Item().PaddingTop(4).LineHorizontal(1).LineColor("#cfd7d2");
        });
    }

    private static void Body(IContainer container, PeriodReportDto period)
    {
        container.Column(column =>
        {
            column.Spacing(13);

            column.Item().Row(row =>
            {
                row.RelativeItem().Element(c => Half(c, "ما حدث", new (string, string)[]
                {
                    ("شهادات مسجّلة", period.Done.ToString()),
                    ("ناجحة", period.Passed.ToString()),
                    ("راسبة", period.Failed.ToString()),
                    ("أجهزة سُجّلت معايرتها", period.DevicesCalibrated.ToString())
                }));

                row.ConstantItem(10);

                row.RelativeItem().Element(c => Half(c, "ما كان يجب أن يحدث", new (string, string)[]
                {
                    ("استحقاق داخل الفترة", period.DueInPeriod.ToString()),
                    ("منها ما سُجّل", period.DueDone.ToString()),
                    ("منها بلا تسجيل", period.DueMissed.ToString()),
                    ("متأخر من قبل الفترة", period.CarriedOver.ToString())
                }));
            });

            if (period.Inspectors.Count > 0)
            {
                column.Item().PaddingTop(6).Text("من عملها").FontSize(12.5f).Bold();
                foreach (var person in period.Inspectors)
                {
                    column.Item().Row(row =>
                    {
                        row.RelativeItem().Text(person.Name).FontSize(10);
                        row.ConstantItem(90).AlignRight().Text(person.Done.ToString()).FontSize(10);
                    });
                }
            }

            if (period.Rows.Count > 0)
            {
                column.Item().PaddingTop(8).Text("الأجهزة التي سُجّلت معايرتها").FontSize(12.5f).Bold();
                foreach (var device in period.Rows.Take(PrintedDoneRows))
                {
                    column.Item().Row(row =>
                    {
                        row.ConstantItem(90).Text(device.Label).FontSize(10);
                        row.RelativeItem().Text(device.DepartmentNameAr).FontSize(10).FontColor("#3c4c47");
                        row.ConstantItem(46).AlignRight()
                            .Text(device.Passed ? "ناجح" : "راسب")
                            .FontSize(10)
                            .FontColor(device.Passed ? "#0e7c66" : "#9a2723");
                    });
                }

                if (period.Rows.Count > PrintedDoneRows)
                {
                    column.Item().PaddingTop(2)
                        .Text($"و{period.Rows.Count - PrintedDoneRows} غيرها، القائمة كاملة في ملف Excel للفترة.")
                        .FontSize(10).FontColor("#3c4c47");
                }
            }

            if (period.Missed.Count > 0)
            {
                column.Item().PaddingTop(8).Text("استحق ولم يُسجّل").FontSize(12.5f).Bold().FontColor("#9a2723");
                foreach (var device in period.Missed)
                {
                    column.Item().Row(row =>
                    {
                        row.ConstantItem(80).Text(device.Label).FontSize(10);
                        row.RelativeItem().Text(device.DepartmentNameAr).FontSize(10).FontColor("#3c4c47");
                        row.ConstantItem(90).AlignRight().Text(PrintedDate.Day(device.DueAtUtc)).FontSize(10);
                    });
                }

                if (period.DueMissed > period.Missed.Count)
                {
                    column.Item().PaddingTop(2)
                        .Text($"و{period.DueMissed - period.Missed.Count} غيرها، القائمة كاملة في ملف Excel للفترة.")
                        .FontSize(10).FontColor("#3c4c47");
                }
            }

            if (period.Carried.Count > 0)
            {
                column.Item().PaddingTop(8).Text("متأخر من قبل الفترة").FontSize(12.5f).Bold().FontColor("#8a5a00");
                foreach (var device in period.Carried)
                {
                    column.Item().Row(row =>
                    {
                        row.ConstantItem(80).Text(device.Label).FontSize(10);
                        row.RelativeItem().Text(device.DepartmentNameAr).FontSize(10).FontColor("#3c4c47");
                        row.ConstantItem(90).AlignRight().Text(PrintedDate.Day(device.DueAtUtc)).FontSize(10);
                    });
                }

                if (period.CarriedOver > period.Carried.Count)
                {
                    column.Item().PaddingTop(2)
                        .Text($"و{period.CarriedOver - period.Carried.Count} غيرها، القائمة كاملة في ملف Excel للفترة.")
                        .FontSize(10).FontColor("#3c4c47");
                }
            }

            column.Item().PaddingTop(8).Text(
                    "الاستحقاق: تاريخ استحقاق الجهاز داخل الفترة، ويُسترجع للفترات الماضية بالرجوع من تاريخه الحالي بمدة معايرته. بلا تسجيل: استحق داخل الفترة ولا معايرة له مسجّلة داخلها.")
                .FontSize(9.5f).LineHeight(1.7f).FontColor("#3c4c47");
        });
    }

    private static void Half(IContainer container, string title, (string Label, string Value)[] rows)
    {
        container
            .Border(0.8f).BorderColor("#cfd7d2")
            .Padding(10)
            .Column(column =>
            {
                column.Item().Text(title).FontSize(12.5f).Bold();
                foreach (var (label, value) in rows)
                {
                    column.Item().PaddingTop(6).Row(row =>
                    {
                        row.RelativeItem().Text(label).FontSize(10.5f).FontColor("#3c4c47");
                        row.ConstantItem(60).AlignRight().Text(value).FontSize(16).Bold();
                    });
                }
            });
    }

    private static byte[] BuildExcel(PeriodReportDto period, string labName)
    {
        using var workbook = new XLWorkbook();

        var summary = workbook.Worksheets.Add("الفترة");
        summary.RightToLeft = true;
        summary.Cell(1, 1).Value = labName;
        summary.Cell(2, 1).Value = "تقرير فترة";
        summary.Cell(3, 1).Value = "من";
        summary.Cell(3, 2).Value = PrintedDate.Day(period.From);
        summary.Cell(4, 1).Value = "إلى";
        summary.Cell(4, 2).Value = PrintedDate.Day(period.To);

        summary.Cell(6, 1).Value = "ما حدث";
        summary.Cell(7, 1).Value = "شهادات مسجّلة";
        summary.Cell(7, 2).Value = period.Done;
        summary.Cell(8, 1).Value = "ناجحة";
        summary.Cell(8, 2).Value = period.Passed;
        summary.Cell(9, 1).Value = "راسبة";
        summary.Cell(9, 2).Value = period.Failed;
        summary.Cell(10, 1).Value = "أجهزة سُجّلت معايرتها";
        summary.Cell(10, 2).Value = period.DevicesCalibrated;

        summary.Cell(12, 1).Value = "ما كان يجب أن يحدث";
        summary.Cell(13, 1).Value = "استحقاق داخل الفترة";
        summary.Cell(13, 2).Value = period.DueInPeriod;
        summary.Cell(14, 1).Value = "منها ما سُجّل";
        summary.Cell(14, 2).Value = period.DueDone;
        summary.Cell(15, 1).Value = "منها بلا تسجيل";
        summary.Cell(15, 2).Value = period.DueMissed;
        summary.Cell(16, 1).Value = "متأخر من قبل الفترة";
        summary.Cell(16, 2).Value = period.CarriedOver;
        summary.Columns().AdjustToContents();

        var done = workbook.Worksheets.Add("ما حدث");
        done.RightToLeft = true;
        var doneHeaders = new[] { "رقم الشهادة", "الجهاز", "الرقم المسلسل", "القسم", "النتيجة", "المعاير", "التاريخ" };
        for (var i = 0; i < doneHeaders.Length; i++)
        {
            done.Cell(1, i + 1).Value = doneHeaders[i];
        }

        var row = 2;
        foreach (var item in period.Rows)
        {
            done.Cell(row, 1).Value = item.CertificateNumber;
            done.Cell(row, 2).Value = item.Label;
            done.Cell(row, 3).Value = item.SerialNumber;
            done.Cell(row, 4).Value = item.DepartmentNameAr;
            done.Cell(row, 5).Value = item.Passed ? "ناجحة" : "راسبة";
            done.Cell(row, 6).Value = item.InspectorName;
            done.Cell(row, 7).Value = PrintedDate.Day(item.InspectedAtUtc);
            row++;
        }

        done.Row(1).Style.Font.Bold = true;
        done.Columns().AdjustToContents();

        var due = workbook.Worksheets.Add("ما كان يجب");
        due.RightToLeft = true;
        var dueHeaders = new[] { "الجهاز", "الرقم المسلسل", "القسم", "تاريخ الاستحقاق", "الحالة" };
        for (var i = 0; i < dueHeaders.Length; i++)
        {
            due.Cell(1, i + 1).Value = dueHeaders[i];
        }

        row = 2;
        foreach (var item in period.Missed)
        {
            due.Cell(row, 1).Value = item.Label;
            due.Cell(row, 2).Value = item.SerialNumber;
            due.Cell(row, 3).Value = item.DepartmentNameAr;
            due.Cell(row, 4).Value = PrintedDate.Day(item.DueAtUtc);
            due.Cell(row, 5).Value = "استحق ولم يُسجّل";
            row++;
        }

        foreach (var item in period.Carried)
        {
            due.Cell(row, 1).Value = item.Label;
            due.Cell(row, 2).Value = item.SerialNumber;
            due.Cell(row, 3).Value = item.DepartmentNameAr;
            due.Cell(row, 4).Value = PrintedDate.Day(item.DueAtUtc);
            due.Cell(row, 5).Value = "متأخر من قبل الفترة";
            row++;
        }

        due.Row(1).Style.Font.Bold = true;
        due.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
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
                    FontManager.RegisterFontFromStream(stream);
                }
            }

            _fontsLoaded = true;
        }
    }
}
