using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Certificates;

namespace Miyar.Api.Controllers;

/// <summary>
/// The printable forms the lab uses, with the fields each one requires. The wizard reads this to
/// decide what to ask for: two runs, a drift block, a budget, an environment pair, and how many
/// signatures. Adding a form is a row, not a release.
/// </summary>
[ApiController]
[Route("api/certificate-templates")]
[Authorize]
public sealed class CertificateTemplatesController : ControllerBase
{
    private readonly IApplicationDbContext _db;

    public CertificateTemplatesController(IApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CertificateTemplateDto>>> GetAll(CancellationToken cancellationToken)
    {
        var rows = await _db.CertificateTemplates
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.Id)
            .Select(t => new CertificateTemplateDto(
                t.Code,
                t.Name,
                t.AccreditationBody,
                t.AccreditationNumber,
                t.RequiresTwoRuns,
                t.RequiresDrift,
                t.RequiresUncertaintyBudget,
                t.EnvironmentMode,
                t.ToleranceBasis,
                t.DefaultProcedure,
                t.Signatures.OrderBy(s => s.Slot)
                    .Select(s => new CertificateTemplateSlotDto(s.Slot, s.Role, s.Position))
                    .ToList()))
            .ToListAsync(cancellationToken);

        return Ok(rows);
    }

}
