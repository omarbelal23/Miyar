using Miyar.Domain.Common;

namespace Miyar.Domain.Entities;

/// <summary>
/// One inspection of one device: the record a lab signs. A passed inspection is also the
/// calibration event, so it moves the device's next due date; a failed one takes the device
/// out of service until a later inspection passes.
/// The row is never edited after it is written: a correction is a new inspection, which is
/// what an auditor expects to see.
/// </summary>
public class Inspection : BaseEntity
{
    public int EquipmentId { get; set; }

    public Equipment? Equipment { get; set; }

    /// <summary>The lab that issued the inspection. Denormalised from the device so a report can
    /// be scoped and grouped by lab without joining through equipment.</summary>
    public int DepartmentId { get; set; }

    public Department? Department { get; set; }

    public int InspectorUserId { get; set; }

    public User? Inspector { get; set; }

    /// <summary>The inspector's name as printed on the certificate, frozen at signing time.</summary>
    public string InspectorName { get; set; } = string.Empty;

    public DateTime InspectedAtUtc { get; set; }

    public bool Passed { get; set; }

    /// <summary>How long this inspection stays valid, in days. Copied from the device, but a
    /// single inspection may be given a different interval (a shortened re-check, for example).</summary>
    public int ValidityDays { get; set; }

    /// <summary>InspectedAtUtc + ValidityDays. Stored so the certificate and the due screens agree.</summary>
    public DateTime NextDueAtUtc { get; set; }

    public string? Notes { get; set; }

    /// <summary>Printed on the certificate, e.g. MIYAR-2026-000042. Unique.</summary>
    public string CertificateNumber { get; set; } = string.Empty;

    /// <summary>The device's state before this inspection, so the audit trail can explain a change.</summary>
    public bool DeviceWasOutOfService { get; set; }
}
