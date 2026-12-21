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
    public async Task<ActionResult<ImportResult>> Inventory(
        IFormFile file,
        [FromQuery] string? mode,
        [FromQuery] string? mapping,
        [FromQuery] bool archive,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { detail = "No file was uploaded." });
        }

        // "fill" fills the fields of devices that are already on the register and never creates a
        // device or a department. Anything else is a normal register import.
        _importer.FillOnly = string.Equals(mode, "fill", StringComparison.OrdinalIgnoreCase);

        // "labs" selects the reviewed table in which a workshop whose name is a lab becomes that
        // lab's department. "archive" additionally converts the register: labs created, every other
        // department that holds no device archived rather than deleted.
        _importer.MappingFile = string.Equals(mapping, "labs", StringComparison.OrdinalIgnoreCase)
            ? "import-mapping-labs.json"
            : "import-mapping.json";
        _importer.ArchiveLeftoverDepartments = archive && !_importer.FillOnly;

        await using var stream = file.OpenReadStream();
        var result = await _importer.ImportAsync(stream, file.FileName, cancellationToken);
        return Ok(result);
    }
}
