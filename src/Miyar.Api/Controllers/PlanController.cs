using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Planning;

namespace Miyar.Api.Controllers;

/// <summary>The annual calibration plan, generated from the inventory.</summary>
[ApiController]
[Route("api/plan")]
[Authorize]
public class PlanController : ControllerBase
{
    private readonly AnnualPlanService _service;

    public PlanController(AnnualPlanService service)
    {
        _service = service;
    }

    [HttpGet("{year:int}")]
    public async Task<ActionResult<AnnualPlan>> Get(int year, CancellationToken cancellationToken) =>
        Ok(await _service.BuildAsync(year, cancellationToken));
}
