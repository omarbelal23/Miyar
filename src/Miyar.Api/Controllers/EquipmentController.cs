using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Application.Devices;
using Miyar.Application.Inspections;
using Miyar.Infrastructure.Certificates;
using Miyar.Infrastructure.Backups;

namespace Miyar.Api.Controllers;

/// <summary>
/// Devices. Every read is scoped to the caller's department; an Admin sees all departments.
/// </summary>
[ApiController]
[Route("api/equipment")]
[Authorize]
public class EquipmentController : ControllerBase
{
    private readonly EquipmentService _service;
    private readonly IApplicationDbContext _db;
    private readonly DeviceRecordPdfService _recordPdf;
    private readonly InspectionService _inspections;
    private readonly CalibrationFormPdfService _formPdf;

    public EquipmentController(
        EquipmentService service,
        IApplicationDbContext db,
        DeviceRecordPdfService recordPdf,
        InspectionService inspections,
        CalibrationFormPdfService formPdf)
    {
        _service = service;
        _db = db;
        _recordPdf = recordPdf;
        _inspections = inspections;
        _formPdf = formPdf;
    }

    /// <summary>
    /// One device's record as an A4 PDF, on the same sheet as the certificate: the organisation's
    /// mark, the same letterhead and footer, and the old system's البيانات الأساسية fields in its own
    /// order. This is the sheet the lab hands over when someone asks what the register holds about
    /// a device.
    /// </summary>
    [HttpGet("{id:int}/record.pdf")]
    public async Task<IActionResult> Record(int id, CancellationToken cancellationToken)
    {
        var data = await _service.GetRecordAsync(id, cancellationToken);
        var pdf = _recordPdf.Render(data);
        return File(pdf, "application/pdf", $"{data.DeviceCode ?? data.Label}-record.pdf");
    }

    /// <summary>
    /// One of the lab's three certificate forms for this device, printed blank and filled with what
    /// the register holds about it. The lab hands these out to be written on, so nothing here is
    /// issued: no certificate number and no date. The form is chosen by the caller - accredited,
    /// unaccredited or internal - and each prints its own header, footer, form number and signature
    /// block, exactly as the lab's paper does.
    /// </summary>
    [HttpGet("{id:int}/form.pdf")]
    public async Task<IActionResult> Form(int id, [FromQuery] string? form, CancellationToken cancellationToken)
    {
        var code = CertificateFormCode(form);
        var data = await _inspections.GetBlankFormAsync(id, code, cancellationToken);
        var pdf = _formPdf.Render(data);
        var label = data.Device.Code ?? data.Device.Description ?? id.ToString();
        var suffix = CertificateForm.KeyFor(data.TemplateCode) ?? "form";
        return File(pdf, "application/pdf", $"{label}-{suffix}.pdf");
    }

    /// <summary>
    /// The form the caller asked for, by the name the app uses or by the form's own number. An
    /// unknown or missing value falls back to the accredited form, which is the lab's default.
    /// </summary>
    private static string CertificateFormCode(string? form) => (form ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "unaccredited" or "f/ad.p/11/01" => CertificateForm.UnaccreditedCode,
        "internal" or "n/523/4-a" => CertificateForm.InternalCode,
        _ => CertificateForm.AccreditedCode
    };

    /// <summary>
    /// The whole register as one CSV, uncapped. This is the second copy of the devices that does
    /// not depend on the database surviving: no paging, no row limit, every column in the file.
    /// </summary>
    /// <summary>
    /// The rule behind the queue, so a screen can print it instead of hard-coding a number that
    /// then drifts from the code that decides it. The window is what makes a device appear before
    /// its due date; it is one constant, and this is how the pages read it.
    /// </summary>
    [HttpGet("rules")]
    public IActionResult Rules() =>
        Ok(new { dueSoonWindowDays = Miyar.Domain.Entities.Equipment.DueSoonWindowDays });

    [HttpGet("export")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Export(CancellationToken cancellationToken)
    {
        var devices = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .ToListAsync(Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .AsNoTracking(_db.Equipment.Where(e => !e.IsArchived)), cancellationToken);
        var departments = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .ToListAsync(Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .AsNoTracking(_db.Departments), cancellationToken);

        var bytes = EquipmentCsv.Build(devices, departments);
        return File(bytes, "text/csv", $"miyar-register-{DateTime.Now:yyyyMMdd-HHmm}.csv");
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<EquipmentDto>>> GetAll(
        [FromQuery] int? departmentId,
        [FromQuery] string? search,
        [FromQuery] string? state,
        [FromQuery] bool includeArchived,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await _service.ListAsync(new EquipmentQuery(departmentId, search, state, page, pageSize, includeArchived), cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EquipmentDto>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await _service.GetAsync(id, cancellationToken));

    /// <summary>What a scanned QR code resolves to.</summary>
    [HttpGet("scan/{qrToken}")]
    public async Task<ActionResult<EquipmentDto>> Scan(string qrToken, CancellationToken cancellationToken) =>
        Ok(await _service.GetByQrTokenAsync(qrToken, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<EquipmentDto>> Create(CreateEquipmentRequest request, CancellationToken cancellationToken)
    {
        var created = await _service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<EquipmentDto>> Update(int id, UpdateEquipmentRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.UpdateAsync(id, request, cancellationToken));

    /// <summary>Takes a device out of the register without deleting its history. Reversible.</summary>
    [HttpPost("{id:int}/archive")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<EquipmentDto>> Archive(int id, CancellationToken cancellationToken) =>
        Ok(await _service.ArchiveAsync(id, cancellationToken));

    /// <summary>Puts an archived device back into the register.</summary>
    [HttpPost("{id:int}/restore")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<EquipmentDto>> Restore(int id, CancellationToken cancellationToken) =>
        Ok(await _service.RestoreAsync(id, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _service.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/image")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<EquipmentDto>> UploadImage(int id, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { detail = "No file was uploaded." });
        }

        await using var stream = file.OpenReadStream();
        var updated = await _service.UploadImageAsync(id, stream, file.FileName, file.ContentType, file.Length, cancellationToken);
        return Ok(updated);
    }

    /// <summary>The QR payload and the URL it encodes.</summary>
    [HttpGet("{id:int}/qr")]
    public async Task<ActionResult<QrPayloadDto>> GetQr(int id, CancellationToken cancellationToken) =>
        Ok(await _service.GetQrPayloadAsync(id, cancellationToken));

    /// <summary>The printable QR code itself, as a PNG.</summary>
    [HttpGet("{id:int}/qr.png")]
    public async Task<IActionResult> GetQrPng(int id, CancellationToken cancellationToken)
    {
        var png = await _service.GetQrPngAsync(id, cancellationToken);
        return File(png, "image/png", $"miyar-{id}-qr.png");
    }
}
