using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Settings;

namespace Miyar.Api.Controllers;

/// <summary>The laboratory's own identity, as it prints on every certificate.</summary>
[ApiController]
[Route("api/settings/lab")]
[Authorize]
public sealed class LabSettingsController : ControllerBase
{
    private readonly LabProfileService _service;

    public LabSettingsController(LabProfileService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<LabProfileDto>> Get(CancellationToken cancellationToken) =>
        Ok(await _service.GetAsync(cancellationToken));

    [HttpPut]
    public async Task<ActionResult<LabProfileDto>> Put(LabProfileDto request, CancellationToken cancellationToken) =>
        Ok(await _service.SetAsync(request, cancellationToken));
}
