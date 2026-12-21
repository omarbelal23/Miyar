using Miyar.Application.Reports;

namespace Miyar.Application.Abstractions;

/// <summary>The two files a period can be handed over as: a printed sheet and a workbook.</summary>
public interface IPeriodExport
{
    byte[] Pdf(PeriodReportDto period, string labName);

    byte[] Excel(PeriodReportDto period, string labName);

    /// <summary>
    /// How many pages the printed sheet really is, counted from the sheet itself rather than
    /// estimated, so the number he reads before printing is the number that comes out.
    /// </summary>
    int PdfPageCount(PeriodReportDto period, string labName);
}
