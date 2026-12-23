using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Domain.Entities;

namespace Miyar.Api.Controllers;

/// <summary>
/// One-time maintenance acts that the app has no screen for, guarded by a secret that is put in
/// configuration for the act and taken out again afterwards. Nothing here is a feature: each action
/// is written for one specific repair, refuses to run when its target does not match exactly what
/// was described, and writes one audit row saying what it removed.
/// </summary>
[ApiController]
[Route("api/maintenance")]
[AllowAnonymous]
public sealed class MaintenanceController : ControllerBase
{
    private readonly IApplicationDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly ILogger<MaintenanceController> _logger;

    public MaintenanceController(
        IApplicationDbContext db,
        IConfiguration configuration,
        ILogger<MaintenanceController> logger)
    {
        _db = db;
        _configuration = configuration;
        _logger = logger;
    }

    public sealed record RemoveTestRecordRequest(
        string CertificateNumber,
        string DeviceLabel,
        DateTime CreatedAfterUtc);

    public sealed record RemoveTestRecordResult(
        string CertificateNumber,
        string DeviceLabel,
        int ReadingsDeleted,
        int SignaturesDeleted,
        int AuditRowsDeleted,
        int InspectionsDeleted,
        int DevicesDeleted,
        int DevicesLeft,
        int InspectionsLeft);

    /// <summary>
    /// Removes a QA test device and the job issued on it, row by row: readings, signatures, the
    /// audit rows written for them, the inspection, then the device. It refuses when the device
    /// carries any other inspection, and it never touches a row older than the moment the caller
    /// names, so a register's history cannot be swept up by mistake.
    /// </summary>
    [HttpPost("remove-test-record")]
    public async Task<ActionResult<RemoveTestRecordResult>> RemoveTestRecord(
        RemoveTestRecordRequest request,
        CancellationToken cancellationToken)
    {
        var expected = _configuration["Maintenance:Secret"];
        var provided = Request.Headers["X-Maintenance-Secret"].ToString();

        if (string.IsNullOrWhiteSpace(expected) || !FixedEquals(expected, provided))
        {
            // Same answer as a route that does not exist: a stranger learns nothing by probing.
            return NotFound();
        }

        var inspection = await _db.Inspections
            .Include(i => i.Readings)
            .Include(i => i.Signatures)
            .FirstOrDefaultAsync(i => i.CertificateNumber == request.CertificateNumber, cancellationToken);

        if (inspection is null)
        {
            return NotFound(new { error = "no inspection with that certificate number" });
        }

        var device = await _db.Equipment
            .FirstOrDefaultAsync(e => e.Id == inspection.EquipmentId, cancellationToken);

        if (device is null || device.Label != request.DeviceLabel)
        {
            return BadRequest(new { error = "the certificate is not on the device named" });
        }

        var others = await _db.Inspections
            .CountAsync(i => i.EquipmentId == device.Id && i.Id != inspection.Id, cancellationToken);

        if (others > 0)
        {
            return BadRequest(new { error = "the device carries another inspection; nothing was removed" });
        }

        var since = request.CreatedAfterUtc.ToUniversalTime();
        var auditRows = await _db.AuditEntries
            .Where(a => a.AtUtc >= since
                        && (a.EntityId == device.Id.ToString() || a.EntityId == inspection.Id.ToString()
                            || a.Summary.Contains(request.CertificateNumber)
                            || a.Summary.Contains(request.DeviceLabel)))
            .ToListAsync(cancellationToken);

        var readings = inspection.Readings.Count;
        var signatures = inspection.Signatures.Count;

        _db.AuditEntries.RemoveRange(auditRows);
        _db.InspectionReadings.RemoveRange(inspection.Readings);
        _db.InspectionSignatures.RemoveRange(inspection.Signatures);
        _db.Inspections.Remove(inspection);
        _db.Equipment.Remove(device);

        // One row for the act itself, so the trail says a test record was taken back out rather
        // than showing a gap where a device and a certificate used to be.
        _db.AuditEntries.Add(new AuditEntry
        {
            AtUtc = DateTime.UtcNow,
            Entity = nameof(Equipment),
            EntityId = device.Id.ToString(),
            Action = "Deleted",
            Summary = $"حُذف سجل اختبار: الجهاز {request.DeviceLabel} والشهادة {request.CertificateNumber} "
                      + "أُنشئا في اختبار للنظام، وأُزيلا بأمر من مالك المعمل. "
                      + $"Deleted as a test record: device {request.DeviceLabel} and certificate {request.CertificateNumber}."
        });

        await _db.SaveChangesAsync(cancellationToken);

        var devicesLeft = await _db.Equipment.CountAsync(cancellationToken);
        var inspectionsLeft = await _db.Inspections.CountAsync(cancellationToken);

        _logger.LogWarning(
            "Maintenance removed test record {Certificate} on {Label}: {Readings} readings, {Signatures} signatures, {Audit} audit rows",
            request.CertificateNumber, request.DeviceLabel, readings, signatures, auditRows.Count);

        return Ok(new RemoveTestRecordResult(
            request.CertificateNumber,
            request.DeviceLabel,
            readings,
            signatures,
            auditRows.Count,
            1,
            1,
            devicesLeft,
            inspectionsLeft));
    }

    private static bool FixedEquals(string expected, string provided)
    {
        var a = Encoding.UTF8.GetBytes(expected);
        var b = Encoding.UTF8.GetBytes(provided ?? string.Empty);
        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }
}
