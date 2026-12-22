using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Printables;

namespace Miyar.Api.Controllers;

/// <summary>
/// The two forms the lab prints and signs: the equipment register (ن/202/52) and the annual
/// calibration plan (ن/200/52). Both are generated from the live register, never from a blank
/// template. Administrator only: these carry every device in the lab.
/// </summary>
[ApiController]
[Route("api/printables")]
[Authorize]
public class PrintablesController : ControllerBase
{
    private readonly PrintablesService _printables;

    public PrintablesController(PrintablesService printables)
    {
        _printables = printables;
    }

    /// <summary>How many devices the two forms would carry for this period, so the screen can say
    /// "nothing in this period" instead of handing over a blank sheet.</summary>
    [HttpGet("count")]
    public async Task<IActionResult> Count(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken cancellationToken)
    {
        var count = await _printables.CountAsync(year, month, cancellationToken);
        return Ok(new { count });
    }

    /// <summary>سجل حصر معدات — نموذج ن/202/52.</summary>
    [HttpGet("register")]
    public async Task<IActionResult> Register(
        [FromQuery] DateTime? issueDate,
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken cancellationToken)
    {
        var document = await _printables.RegisterAsync(issueDate, year, month, cancellationToken);
        return File(document.Content, document.ContentType, document.FileName);
    }

    /// <summary>خطة المعايرة والصيانة السنوية — نموذج ن/200/52.</summary>
    [HttpGet("annual-plan")]
    public async Task<IActionResult> AnnualPlan(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] DateTime? issueDate,
        CancellationToken cancellationToken)
    {
        var document = await _printables.AnnualPlanAsync(year, month, issueDate, cancellationToken);
        return File(document.Content, document.ContentType, document.FileName);
    }
}
