using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Standards;

namespace Miyar.Api.Controllers;

/// <summary>
/// The lab's reference standards. Each is a record with its own certificate, the organisation that
/// calibrated it and its validity, because a calibration is a chain and this is its first link.
/// </summary>
[ApiController]
[Route("api/reference-standards")]
[Authorize]
public class ReferenceStandardsController : ControllerBase
{
    private readonly ReferenceStandardService _service;

    public ReferenceStandardsController(ReferenceStandardService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ReferenceStandardDto>>> List(CancellationToken cancellationToken) =>
        Ok(await _service.ListAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<ReferenceStandardDto>> Create(
        [FromBody] SaveReferenceStandardRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _service.CreateAsync(request, cancellationToken));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ReferenceStandardDto>> Update(
        int id,
        [FromBody] SaveReferenceStandardRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _service.UpdateAsync(id, request, cancellationToken));

    /// <summary>Points a department at a standard. An empty body unlinks it; the typed text stays.</summary>
    [HttpPut("/api/departments/{departmentId:int}/reference-standard")]
    public async Task<IActionResult> Link(
        int departmentId,
        [FromBody] LinkStandardRequest request,
        CancellationToken cancellationToken)
    {
        await _service.LinkDepartmentAsync(departmentId, request.ReferenceStandardId, cancellationToken);
        return NoContent();
    }
}

public sealed record LinkStandardRequest(int? ReferenceStandardId);
