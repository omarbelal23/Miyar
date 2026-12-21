using Miyar.Application.Reports;

namespace Miyar.Application.Abstractions;

/// <summary>The two files a period can be handed over as: a printed sheet and a workbook.</summary>
public interface IPeriodExport
{
    byte[] Pdf(PeriodReportDto period, string labName);

    byte[] Excel(PeriodReportDto period, string labName);
}
