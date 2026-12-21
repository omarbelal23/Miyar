using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    public ReportsController(ReportsService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<ReportDto>> Get([FromQuery] int? year, CancellationToken cancellationToken) =>
        Ok(await _service.GetAsync(year, cancellationToken));

    /// <summary>One period, both ways: what was done in it and what was due in it.</summary>
    [HttpGet("period")]
    public async Task<ActionResult<PeriodReportDto>> Period(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken) =>
        Ok(await _service.GetPeriodAsync(from, to, cancellationToken));
}
