using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.DeviceTypes;

namespace Miyar.Api.Controllers;

/// <summary>
/// The kinds of device the register holds and the acceptance percentage each kind carries.
/// Eight rows on the live register, so the figure is set once per type instead of 444 times.
/// </summary>
[ApiController]
[Route("api/device-types")]
[Authorize]
public sealed class DeviceTypesController : ControllerBase
{
    private readonly DeviceTypeService _service;

    public DeviceTypesController(DeviceTypeService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DeviceTypeDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await _service.ListAsync(cancellationToken));

    [HttpPut]
    public async Task<ActionResult<DeviceTypeDto>> Set(SetDeviceTypeRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.SetAsync(request, cancellationToken));
}
