using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Miyar.Api.Controllers;

/// <summary>
/// The demo build names the one open account it was configured with, so the sign-in page can show
/// it and a visitor can get in without an account of their own. A real deployment has no Demo
/// section at all, answers enabled=false, and the page renders exactly as it always did.
/// </summary>
[ApiController]
[Route("api/demo")]
[AllowAnonymous]
public sealed class DemoController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public DemoController(IConfiguration configuration) => _configuration = configuration;

    [HttpGet]
    public ActionResult<DemoInfoDto> Get()
    {
        var section = _configuration.GetSection("Demo");
        var enabled = section.GetValue("Enabled", false);

        return Ok(new DemoInfoDto(
            enabled,
            enabled ? section["Username"] : null,
            enabled ? section["Password"] : null,
            enabled ? section["NoteAr"] : null,
            enabled ? section["NoteEn"] : null));
    }
}

/// <summary>
/// The organisation as this deployment names it. A real deployment answers with the laboratory's
/// own four lines; a demonstration build answers with an invented laboratory and no mark, so its
/// pages name nobody real.
/// </summary>
[ApiController]
[Route("api/meta")]
[AllowAnonymous]
public sealed class MetaController : ControllerBase
{
    [HttpGet]
    public ActionResult<OrgMetaDto> Get() =>
        Ok(new OrgMetaDto(
            Miyar.Application.Common.OrgIdentity.NameAr,
            Miyar.Application.Common.OrgIdentity.UnitsAr,
            Miyar.Application.Common.OrgIdentity.NameEn,
            Miyar.Application.Common.OrgIdentity.UnitsEn,
            !string.IsNullOrWhiteSpace(Miyar.Application.Common.OrgIdentity.LogoFileName)));

    public sealed record OrgMetaDto(string NameAr, string UnitsAr, string NameEn, string UnitsEn, bool Logo);
}

/// <summary>What the sign-in page needs to know: whether this is the demo, and how to enter it.</summary>
public sealed record DemoInfoDto(bool Enabled, string? Username, string? Password, string? NoteAr, string? NoteEn);
