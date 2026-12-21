using Miyar.Domain.Common;

namespace Miyar.Domain.Entities;

/// <summary>
/// A lab's reference standard as a record of its own, not as text on a department.
///
/// A calibration is a chain: the instrument we calibrate was measured against this standard, and
/// this standard was itself calibrated by someone else, whose certificate says when and by whom.
/// That is why the record carries its own certificate number, its issue date and due date, and the
/// organisation that calibrated it - an assessor follows the chain by those, not by a sentence on
/// the certificate saying the work is traceable.
///
/// The link to a device in the register is optional and stays empty in this lab: its standards are
/// not among the working instruments. Nothing here is filled in on someone's behalf; a field nobody
/// entered prints as "— (يُستكمل)".
/// </summary>
public class ReferenceStandard : BaseEntity
{
    /// <summary>What the lab calls it, e.g. "مقياس ضغط مرجعي".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The description the certificate prints in its USED STANDARDS block.</summary>
    public string? Description { get; set; }

    /// <summary>Model / type, e.g. "DPI 104".</summary>
    public string? ModelType { get; set; }

    public string? SerialNumber { get; set; }

    /// <summary>The measuring range as printed, e.g. "0 : 700 bar".</summary>
    public string? Range { get; set; }

    /// <summary>Resolution as printed, with its unit.</summary>
    public string? Resolution { get; set; }

    /// <summary>The standard's own uncertainty, as printed, with its unit.</summary>
    public decimal? Uncertainty { get; set; }

    public string? UncertaintyUnit { get; set; }

    /// <summary>
    /// The standard's accuracy class or stated accuracy, with its unit. It is a different quantity
    /// from the uncertainty and it prints in its own column: an accredited sheet that puts the
    /// uncertainty where the accuracy belongs is stating the wrong number in the right place.
    /// </summary>
    public decimal? Accuracy { get; set; }

    public string? AccuracyUnit { get; set; }

    // ---------- the link in the chain ----------

    /// <summary>The number of the certificate this standard was calibrated under.</summary>
    public string? CertificateNumber { get; set; }

    /// <summary>When that certificate was issued. A chain is followed by issue dates.</summary>
    public DateTime? CertificateIssuedAtUtc { get; set; }

    /// <summary>Until when that certificate is valid.</summary>
    public DateTime? CertificateDueAtUtc { get; set; }

    /// <summary>The laboratory or organisation that calibrated this standard.</summary>
    public string? CalibratedBy { get; set; }

    /// <summary>That calibrator's accreditation number, when it has one.</summary>
    public string? CalibratorAccreditation { get; set; }

    /// <summary>
    /// The standard as a device in this register, when it is one. Nullable and empty by default:
    /// this lab's standards are recorded here, not among the 444 working instruments.
    /// </summary>
    public int? EquipmentId { get; set; }

    public Equipment? Equipment { get; set; }

    /// <summary>The lab that owns the standard. One lab may hold several over time.</summary>
    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public bool IsArchived { get; set; }
}
