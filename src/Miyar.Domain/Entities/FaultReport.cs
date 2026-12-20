using Miyar.Domain.Common;

namespace Miyar.Domain.Entities;

/// <summary>
/// A fault reported against a device. It stays open until someone closes it with a resolution,
/// so the list of open faults is the list of things still wrong with the lab's equipment.
/// A failed inspection opens one automatically; a technician can also raise one by hand.
/// </summary>
public class FaultReport : BaseEntity
{
    public int EquipmentId { get; set; }

    public Equipment? Equipment { get; set; }

    public int DepartmentId { get; set; }

    public Department? Department { get; set; }

    public int ReportedByUserId { get; set; }

    public User? ReportedBy { get; set; }

    public string ReportedByName { get; set; } = string.Empty;

    public DateTime ReportedAtUtc { get; set; }

    public string Description { get; set; } = string.Empty;

    /// <summary>Low, Medium or High. Kept as text so the enum can grow without a migration.</summary>
    public string Severity { get; set; } = "Medium";

    public bool IsClosed { get; set; }

    public DateTime? ClosedAtUtc { get; set; }

    public int? ClosedByUserId { get; set; }

    public User? ClosedBy { get; set; }

    public string? ClosedByName { get; set; }

    public string? Resolution { get; set; }
}
