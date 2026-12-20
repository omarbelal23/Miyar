using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Common;
using Miyar.Application.Faults;

namespace Miyar.Api.Controllers;

/// <summary>Fault reports: what is broken, who reported it, and what was done about it.</summary>
[ApiController]
[Route("api/faults")]
[Authorize]
public class FaultsController : ControllerBase
{
    private readonly FaultService _service;

    public FaultsController(FaultService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<FaultDto>>> GetAll(
        [FromQuery] int? equipmentId,
        [FromQuery] int? departmentId,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await _service.ListAsync(new FaultQuery(equipmentId, departmentId, status, page, pageSize), cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FaultDto>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await _service.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<FaultDto>> Create(CreateFaultRequest request, CancellationToken cancellationToken)
    {
        var created = await _service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPost("{id:int}/close")]
    public async Task<ActionResult<FaultDto>> Close(int id, CloseFaultRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.CloseAsync(id, request, cancellationToken));
}
