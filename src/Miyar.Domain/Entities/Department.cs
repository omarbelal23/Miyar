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

    // ---------- the blocks a certificate prints ----------
    // The lab block and the customer block carry the same shape; a department is the customer of a
    // calibration and the lab that performs one, so the fields live here and are filled per
    // department. Nothing is copied from the sample form.

    public string? Address { get; set; }

    public string? Telephones { get; set; }

    public string? Faxes { get; set; }

    /// <summary>The standard's description as the certificate prints it.</summary>
    public string? ReferenceStandardDescription { get; set; }

    /// <summary>The standard's type/model, e.g. a comparator and its gauge.</summary>
    public string? ReferenceStandardType { get; set; }

    /// <summary>The standard's serial number.</summary>
    public string? ReferenceStandardSerial { get; set; }

    /// <summary>The standard's own uncertainty, as printed, with its unit.</summary>
    public decimal? ReferenceStandardUncertainty { get; set; }

    public string? ReferenceStandardUncertaintyUnit { get; set; }

    /// <summary>The standard's own resolution.</summary>
    public string? ReferenceStandardResolution { get; set; }

    /// <summary>
    /// The standard as a record of its own. When this points at one, the record's fields are what
    /// the certificate prints; the text above stays exactly as it was typed and is never converted
    /// into a record behind anyone's back.
    /// </summary>
    public int? ReferenceStandardId { get; set; }

    public ReferenceStandard? ReferenceStandard { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();

    public ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();
}
