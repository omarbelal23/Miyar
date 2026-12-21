using Miyar.Domain.Common;

namespace Miyar.Domain.Entities;

/// <summary>
/// A lab / workshop. It is the scoping unit of the whole system:
/// a User belongs to exactly one department and only sees that department's equipment.
/// </summary>
public class Department : BaseEntity
{
    public string NameAr { get; set; } = string.Empty;

    public string NameEn { get; set; } = string.Empty;

    /// <summary>Short code used on labels and reports, e.g. ELEC.</summary>
    public string Code { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Archived departments are kept, never deleted: their rows stay so history still names them,
    /// and they disappear from the departments screen and from the user-assignment list.
    /// </summary>
    public bool IsArchived { get; set; }

    public DateTime? ArchivedAtUtc { get; set; }

    // ---------- the lab's reference standard ----------
    // A lab traces every calibration it issues to one reference instrument. Entered once here, it
    // prints on every certificate the lab issues, so nobody types a certificate number 444 times.
    // A single device can still override it when one job used a different standard.

    /// <summary>Name of the reference standard, e.g. "مقياس ضغط مرجعي".</summary>
    public string? ReferenceStandardName { get; set; }

    /// <summary>The reference standard's own calibration certificate number.</summary>
    public string? ReferenceStandardCertificate { get; set; }

    /// <summary>Until when the reference standard's own calibration is valid.</summary>
    public DateTime? ReferenceStandardDueAtUtc { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();

    public ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();
}
