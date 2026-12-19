using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Dashboard;

namespace Miyar.Api.Controllers;

/// <summary>The overview screen: one request, one object, everything it draws.</summary>
[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly DashboardService _service;

    public DashboardController(DashboardService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get(CancellationToken cancellationToken) =>
        Ok(await _service.GetAsync(cancellationToken));
}
