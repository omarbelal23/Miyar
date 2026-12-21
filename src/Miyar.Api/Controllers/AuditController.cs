using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Audit;
using Miyar.Application.Common;

namespace Miyar.Api.Controllers;

/// <summary>The change trail: who touched which record, and what the value became.</summary>
[ApiController]
[Route("api/audit")]
[Authorize(Roles = "Admin")]
public class AuditController : ControllerBase
{
    private readonly AuditService _service;

    public AuditController(AuditService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<AuditDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? entity,
        [FromQuery] string? action,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 30,
        CancellationToken cancellationToken = default) =>
        Ok(await _service.ListAsync(new AuditQuery(search, entity, action, page, pageSize), cancellationToken));

    /// <summary>The rows behind one collapsed batch entry.</summary>
    [HttpGet("batch/{batchId}")]
    public async Task<ActionResult<IReadOnlyList<AuditDto>>> Batch(string batchId, CancellationToken cancellationToken) =>
        Ok(await _service.BatchAsync(batchId, cancellationToken));
}
