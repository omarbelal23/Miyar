using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Abstractions;
using Miyar.Application.Reports;

namespace Miyar.Api.Controllers;

/// <summary>
/// The year report: what the lab signed, how it came out, and where it stands right now. One
/// request, one object, the same rules the overview counts with.
/// </summary>
[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly ReportsService _service;
    private readonly IPeriodExport _export;

    public ReportsController(ReportsService service, IPeriodExport export)
    {
        _service = service;
        _export = export;
    }

    [HttpGet]
    public async Task<ActionResult<ReportDto>> Get([FromQuery] int? year, CancellationToken cancellationToken) =>
        Ok(await _service.GetAsync(year, cancellationToken));

    /// <summary>The years the paper can be printed for: the register's own due years, newest first.</summary>
    [HttpGet("years")]
    public async Task<ActionResult<PaperYearsDto>> Years(CancellationToken cancellationToken) =>
        Ok(await _service.PaperYearsAsync(cancellationToken));

    /// <summary>One period, both ways: what was done in it and what was due in it.</summary>
    [HttpGet("period")]
    public async Task<ActionResult<PeriodReportDto>> Period(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken)
    {
        var period = await _service.GetPeriodAsync(from, to, cancellationToken);

        // The page count the screen shows is counted from the sheet itself, so "3 pages" is the
        // number that comes out of the printer, not an estimate of it.
        return Ok(period with { PdfPages = _export.PdfPageCount(period, LabName) });
    }

    private const string LabName = "الإدارة العامة للمعامل";

    /// <summary>
    /// The same period as a file. Built from the same object the screen draws, in the same request
    /// path, so the paper cannot disagree with what he just looked at.
    /// </summary>
    [HttpGet("period/export")]
    public async Task<IActionResult> Export(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        [FromQuery] string format,
        CancellationToken cancellationToken)
    {
        var period = await _service.GetPeriodAsync(from, to, cancellationToken);
        const string lab = LabName;

        if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return File(
                _export.Excel(period, lab),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"miyar-period-{from:yyyyMMdd}-{to:yyyyMMdd}.xlsx");
        }

        return File(
            _export.Pdf(period, lab),
            "application/pdf",
            $"miyar-period-{from:yyyyMMdd}-{to:yyyyMMdd}.pdf");
    }
}
