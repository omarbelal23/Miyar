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

    /// <summary>
    /// The procedure line the form prints, set from the lab's own sheet. Only this field: a template
    /// row decides what the wizard asks for and what the paper carries, and a change to any of that
    /// is a separate decision, not a side effect of fixing a line of text.
    /// </summary>
    [HttpPut("procedure")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SetProcedure(
        [FromBody] SetTemplateProcedureRequest request,
        CancellationToken cancellationToken)
    {
        // The form number carries slashes (F/AD.P/11/03), so it travels in the body: an encoded
        // slash in a path is refused by the router before the action ever runs.
        var template = await _db.CertificateTemplates
            .FirstOrDefaultAsync(t => t.Code == request.Code, cancellationToken);

        if (template is null)
        {
            return NotFound();
        }

        template.DefaultProcedure = string.IsNullOrWhiteSpace(request.Procedure) ? null : request.Procedure.Trim();
        template.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { template.Code, template.DefaultProcedure });
    }
}

/// <summary>The procedure line to print on this form.</summary>
public sealed record SetTemplateProcedureRequest(string Code, string? Procedure);
