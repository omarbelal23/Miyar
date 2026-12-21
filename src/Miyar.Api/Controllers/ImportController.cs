using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Imports;

namespace Miyar.Api.Controllers;

/// <summary>
/// Brings the government register into the system. Administrator only, because a bad file
/// touches every device at once.
/// </summary>
[ApiController]
[Route("api/import")]
[Authorize(Roles = "Admin")]
public class ImportController : ControllerBase
{
    private readonly InventoryImporter _importer;

    public ImportController(InventoryImporter importer)
    {
        _importer = importer;
    }

    /// <summary>Takes the register export (CSV) and returns what it did, row by row accounting.</summary>
    [HttpPost("inventory")]
    [RequestSizeLimit(20_000_000)]
    public async Task<ActionResult<ImportResult>> Inventory(IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { detail = "No file was uploaded." });
        }

        await using var stream = file.OpenReadStream();
        var result = await _importer.ImportAsync(stream, file.FileName, cancellationToken);
        return Ok(result);
    }
}
