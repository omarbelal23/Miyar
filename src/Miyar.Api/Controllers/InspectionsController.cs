using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Application.Inspections;

namespace Miyar.Api.Controllers;

/// <summary>
/// Inspections and the certificates they produce. Reading is scoped by department like every
/// other list; recording an inspection is open to any signed-in user in that department.
/// </summary>
[ApiController]
[Route("api/inspections")]
[Authorize]
public class InspectionsController : ControllerBase
{
    private readonly InspectionService _service;
    private readonly ICertificatePdf _certificatePdf;
    private readonly IAppLinkBuilder _linkBuilder;

    public InspectionsController(InspectionService service, ICertificatePdf certificatePdf, IAppLinkBuilder linkBuilder)
    {
        _service = service;
        _certificatePdf = certificatePdf;
        _linkBuilder = linkBuilder;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<InspectionDto>>> GetAll(
        [FromQuery] int? equipmentId,
        [FromQuery] int? departmentId,
        [FromQuery] string? search,
        [FromQuery] string? result,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await _service.ListAsync(new InspectionQuery(equipmentId, departmentId, search, result, page, pageSize), cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InspectionDto>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await _service.GetAsync(id, cancellationToken));

    /// <summary>Looks a certificate up by the number printed on it.</summary>
    [HttpGet("certificate/{certificateNumber}")]
    public async Task<ActionResult<InspectionDto>> GetByCertificate(string certificateNumber, CancellationToken cancellationToken) =>
        Ok(await _service.GetByCertificateAsync(certificateNumber, cancellationToken));

    [HttpGet("stats")]
    public async Task<ActionResult<InspectionStatsDto>> Stats(CancellationToken cancellationToken) =>
        Ok(await _service.GetStatsAsync(cancellationToken));

    /// <summary>The printable certificate for one inspection, as an A4 PDF.</summary>
    [HttpGet("{id:int}/certificate.pdf")]
    public async Task<IActionResult> Certificate(int id, CancellationToken cancellationToken)
    {
        var certificate = await _service.GetCertificateAsync(id, _linkBuilder.PublicBaseUrl, cancellationToken);
        var pdf = _certificatePdf.Render(certificate);
        return File(pdf, "application/pdf", $"{certificate.CertificateNumber}.pdf");
    }

    [HttpPost]
    public async Task<ActionResult<InspectionDto>> Create(CreateInspectionRequest request, CancellationToken cancellationToken)
    {
        var created = await _service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }
}
