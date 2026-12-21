using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Infrastructure.Backups;

namespace Miyar.Api.Controllers;

/// <summary>
/// Backup management. Admin only: a backup file is the whole register in one download.
/// </summary>
[ApiController]
[Route("api/backup")]
[Authorize(Roles = "Admin")]
public class BackupController : ControllerBase
{
    private readonly BackupService _backups;

    public BackupController(BackupService backups)
    {
        _backups = backups;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<BackupFileInfo>> List() => Ok(_backups.List());

    /// <summary>Run a backup now, without waiting for the nightly job.</summary>
    [HttpPost("run")]
    public async Task<ActionResult<BackupResult>> Run(CancellationToken cancellationToken) =>
        Ok(await _backups.CreateAsync(cancellationToken));

    /// <summary>Download one backup file, by the exact name the list returned.</summary>
    [HttpGet("{name}")]
    public async Task<IActionResult> Download(string name, CancellationToken cancellationToken)
    {
        var payload = await _backups.ReadAsync(name, cancellationToken);
        if (payload is null)
        {
            return NotFound();
        }

        var path = _backups.Resolve(name)!;
        var stream = System.IO.File.OpenRead(path);
        return File(stream, "application/gzip", name);
    }

    /// <summary>
    /// Restore a backup into this database. Refuses to touch a database that already holds data
    /// unless replace=true, so the only way to wipe the live register is to say so explicitly.
    /// </summary>
    [HttpPost("restore/{name}")]
    public async Task<ActionResult<object>> Restore(
        string name,
        [FromQuery] bool replace,
        [FromQuery] bool allowShrink,
        CancellationToken cancellationToken)
    {
        var payload = await _backups.ReadAsync(name, cancellationToken);
        if (payload is null)
        {
            return NotFound();
        }

        try
        {
            var counts = await _backups.RestoreAsync(payload, replace, allowShrink, cancellationToken);
            return Ok(new { restored = true, counts });
        }
        catch (InvalidOperationException ex)
        {
            // The database already holds data and replace was not passed: a conflict, not a crash.
            return Conflict(new { detail = ex.Message, replaceRequired = true });
        }
    }
}
