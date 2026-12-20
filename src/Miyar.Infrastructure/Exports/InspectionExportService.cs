using System.Globalization;
using ClosedXML.Excel;
using Miyar.Application.Abstractions;
using Miyar.Application.Inspections;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Miyar.Infrastructure.Exports;

/// <summary>
/// The two files the lab actually sends on. The workbook is for keeping and filtering; the PDF is
/// for printing and for a meeting. Both are built from the same rows the screen shows, so nobody
/// has to wonder whether the export and the screen agree.
/// </summary>
public class InspectionExportService : IInspectionExport
{
    private static readonly object FontLock = new();
    private static bool _fontsLoaded;

    private const string Deep = "#07211d";
    private const string Accent = "#0e7c66";
    private const string Ink = "#0c1a17";
    private const string Muted = "#6b7b75";
    private const string Line = "#dfe6e2";
    private const string Ok = "#167a4c";
    private const string Danger = "#9a2723";

    public byte[] ToWorkbook(IReadOnlyList<InspectionDto> rows, bool arabic, bool truncated = false, int rowLimit = 0)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(arabic ? "الفحوصات" : "Inspections");
        sheet.RightToLeft = arabic;

        var headers = arabic
            ? new[] { "رقم الشهادة", "الجهاز", "الرقم التسلسلي", "القسم", "الفاحص", "تاريخ الفحص", "النتيجة", "الصلاحية (يوم)", "الاستحقاق التالي", "ملاحظات" }
            : new[] { "Certificate", "Device", "Serial", "Department", "Inspector", "Inspected", "Result", "Validity (days)", "Next due", "Notes" };

        var title = arabic ? "سجل الفحوصات — معيار" : "Inspection register - Miyar";
        sheet.Cell(1, 1).Value = title;
        sheet.Range(1, 1, 1, headers.Length).Merge();
        sheet.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(15).Font.SetFontColor(XLColor.FromHtml(Deep));
        sheet.Row(1).Height = 24;

        sheet.Cell(2, 1).Value = truncated
            ? (arabic
                ? $"أُنشئ في {DateTime.UtcNow:yyyy-MM-dd HH:mm} · أول {rows.Count} فحصًا فقط (الحد {rowLimit}) — ضيّق الفلاتر لتصدير الباقي"
                : $"Generated {DateTime.UtcNow:yyyy-MM-dd HH:mm} · first {rows.Count} inspections only (limit {rowLimit}) - narrow the filters to export the rest")
            : (arabic
                ? $"أُنشئ في {DateTime.UtcNow:yyyy-MM-dd HH:mm} · {rows.Count} فحصًا"
                : $"Generated {DateTime.UtcNow:yyyy-MM-dd HH:mm} · {rows.Count} inspections");
        sheet.Range(2, 1, 2, headers.Length).Merge();
        sheet.Cell(2, 1).Style.Font.SetFontColor(XLColor.FromHtml(Muted)).Font.SetFontSize(10);

        const int headerRow = 4;
        for (var c = 0; c < headers.Length; c++)
        {
            var cell = sheet.Cell(headerRow, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.SetBold().Font.SetFontColor(XLColor.White);
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml(Accent);
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.WrapText = true;
        }

        var r = headerRow + 1;
        foreach (var row in rows)
        {
            sheet.Cell(r, 1).Value = row.CertificateNumber;
            sheet.Cell(r, 2).Value = row.EquipmentLabel;
            sheet.Cell(r, 3).Value = row.EquipmentSerial;
            sheet.Cell(r, 4).Value = arabic ? row.DepartmentNameAr : row.DepartmentNameEn;
            sheet.Cell(r, 5).Value = row.InspectorName;
            sheet.Cell(r, 6).Value = row.InspectedAtUtc.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            sheet.Cell(r, 7).Value = row.Passed ? (arabic ? "ناجح" : "Passed") : (arabic ? "راسب" : "Failed");
            sheet.Cell(r, 8).Value = row.ValidityDays;
            sheet.Cell(r, 9).Value = row.NextDueAtUtc.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            sheet.Cell(r, 10).Value = row.Notes ?? string.Empty;

            sheet.Cell(r, 7).Style.Font.SetFontColor(XLColor.FromHtml(row.Passed ? Ok : Danger));
            sheet.Cell(r, 7).Style.Font.SetBold();

            if (r % 2 == 0)
            {
                sheet.Range(r, 1, r, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#f6faf8");
            }

            r++;
        }

        if (rows.Count == 0)
        {
            sheet.Cell(headerRow + 1, 1).Value = arabic ? "لا توجد فحوصات مطابقة." : "No inspections match these filters.";
        }

        var lastRow = Math.Max(r - 1, headerRow + 1);
        var table = sheet.Range(headerRow, 1, lastRow, headers.Length);
        table.Style.Border.SetBottomBorder(XLBorderStyleValues.Hair).Border.SetBottomBorderColor(XLColor.FromHtml(Line));
        table.Style.Alignment.WrapText = false;

        sheet.SheetView.FreezeRows(headerRow);
        sheet.Columns().AdjustToContents(headerRow + 1, lastRow);
        sheet.Column(10).Width = Math.Min(sheet.Column(10).Width, 60);
        sheet.Column(2).Width = Math.Max(sheet.Column(2).Width, 22);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public byte[] ToReport(IReadOnlyList<InspectionDto> rows, bool arabic, DateTime generatedAtUtc, bool truncated = false, int rowLimit = 0)
    {
        EnsureFonts();

        var passed = rows.Count(x => x.Passed);
        var failed = rows.Count - passed;
        var dueSoon = rows.Count(x => x.DaysUntilDue >= 0 && x.DaysUntilDue <= 30);
        var overdue = rows.Count(x => x.DaysUntilDue < 0);

        string T(string ar, string en) => arabic ? ar : en;

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(style => style.FontFamily("Amiri").FontSize(9.5f).FontColor(Ink).LineHeight(1.4f));

                page.Header().Column(header =>
                {
                    header.Item().Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text(T("معيار", "Miyar")).FontSize(18).Bold().FontColor(Deep);
                            left.Item().Text(T("إدارة المعايرة والفحص", "Calibration and inspection")).FontSize(9).FontColor(Muted);
                        });

                        row.ConstantItem(180).AlignLeft().Column(right =>
                        {
                            right.Item().AlignLeft().Text(T("تقرير الفحوصات", "Inspection report")).FontSize(13).Bold().FontColor(Accent);
                            right.Item().AlignLeft().Text(generatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).FontSize(9).FontColor(Muted);
                        });
                    });

                    header.Item().PaddingTop(10).LineHorizontal(1).LineColor(Line);
                });

                page.Content().PaddingTop(12).Column(column =>
                {
                    column.Spacing(10);

                    column.Item().Row(row =>
                    {
                        Summary(row, T("الإجمالي", "Total"), rows.Count.ToString(CultureInfo.InvariantCulture), Ink);
                        Summary(row, T("ناجح", "Passed"), passed.ToString(CultureInfo.InvariantCulture), Ok);
                        Summary(row, T("راسب", "Failed"), failed.ToString(CultureInfo.InvariantCulture), Danger);
                        Summary(row, T("خلال 30 يومًا", "Due in 30 days"), dueSoon.ToString(CultureInfo.InvariantCulture), Ink);
                        Summary(row, T("متأخر", "Overdue"), overdue.ToString(CultureInfo.InvariantCulture), Danger);
                    });

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(96);
                            columns.RelativeColumn(1.9f);
                            columns.ConstantColumn(62);
                            columns.RelativeColumn(1.4f);
                            columns.ConstantColumn(52);
                            columns.ConstantColumn(42);
                            columns.ConstantColumn(56);
                        });

                        table.Header(head =>
                        {
                            HeadCell(head, T("الشهادة", "Certificate"));
                            HeadCell(head, T("الجهاز", "Device"));
                            HeadCell(head, T("التاريخ", "Date"));
                            HeadCell(head, T("القسم", "Department"));
                            HeadCell(head, T("النتيجة", "Result"));
                            HeadCell(head, T("الصلاحية", "Days"));
                            HeadCell(head, T("الاستحقاق", "Next due"));
                        });

                        var index = 0;
                        foreach (var item in rows)
                        {
                            var background = index++ % 2 == 0 ? "#ffffff" : "#f6faf8";

                            BodyCell(table, item.CertificateNumber, background).FontFamily("Amiri");
                            BodyCell(table, item.EquipmentLabel, background);
                            BodyCell(table, item.InspectedAtUtc.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), background);
                            BodyCell(table, arabic ? item.DepartmentNameAr : item.DepartmentNameEn, background);
                            BodyCell(table, item.Passed ? T("ناجح", "Passed") : T("راسب", "Failed"), background)
                                .FontColor(item.Passed ? Ok : Danger).Bold();
                            BodyCell(table, item.ValidityDays.ToString(CultureInfo.InvariantCulture), background);
                            BodyCell(table, item.NextDueAtUtc.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), background);
                        }
                    });

                    if (rows.Count == 0)
                    {
                        column.Item().PaddingTop(20).AlignCenter()
                            .Text(T("لا توجد فحوصات مطابقة للمرشحات المختارة.", "No inspections match the chosen filters."))
                            .FontColor(Muted);
                    }
                });

                page.Footer().Row(row =>
                {
                    row.RelativeItem().Text(T("أُنشئ آليًا من نظام معيار", "Generated automatically by Miyar"))
                        .FontSize(8).FontColor(Muted);
                    row.ConstantItem(60).AlignLeft().Text(text =>
                    {
                        text.DefaultTextStyle(style => style.FontSize(8).FontColor(Muted));
                        text.Span(T("صفحة ", "Page "));
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
                });
            });
        }).GeneratePdf();
    }

    private static void Summary(RowDescriptor row, string label, string value, string color)
    {
        row.RelativeItem().Border(1).BorderColor(Line).Padding(8).Column(cell =>
        {
            cell.Item().Text(value).FontSize(16).Bold().FontColor(color);
            cell.Item().Text(label).FontSize(8).FontColor(Muted);
        });
    }

    private static void HeadCell(TableCellDescriptor head, string text) =>
        head.Cell().Background(Accent).PaddingVertical(5).PaddingHorizontal(4)
            .Text(text).FontColor(Colors.White).FontSize(8.5f).Bold();

    private static TextSpanDescriptor BodyCell(TableDescriptor table, string text, string background) =>
        table.Cell().Background(background).BorderBottom(0.5f).BorderColor(Line)
            .PaddingVertical(4).PaddingHorizontal(3).Text(text).FontSize(8f);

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
}
