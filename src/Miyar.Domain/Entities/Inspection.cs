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


    // ---- cancellation ----

    /// <summary>
    /// When the lab cancelled this certificate, or null while it stands. A cancelled record is
    /// never deleted and its number is never reissued: the row stays in the register, marked, with
    /// the reason and the person who cancelled it, which is what an auditor expects to find.
    /// </summary>
    public DateTime? VoidedAtUtc { get; set; }

    public int? VoidedByUserId { get; set; }

    /// <summary>The name of whoever cancelled it, frozen at the moment of cancellation.</summary>
    public string? VoidedByName { get; set; }

    /// <summary>Why it was cancelled, in the words of the person who cancelled it.</summary>
    public string? VoidReason { get; set; }

    /// <summary>True once cancelled. A cancelled record counts for nothing: not in the dashboard,
    /// not in a report, not as the device's current certificate.</summary>
    public bool IsVoided => VoidedAtUtc is not null;

    /// <summary>The device's state before this inspection, so the audit trail can explain a change.</summary>
    public bool DeviceWasOutOfService { get; set; }

    // ---- what an auditor reads on the certificate ----

    /// <summary>The reference standard the device was checked against, by name.</summary>
    public string? ReferenceStandardName { get; set; }

    /// <summary>That standard's own calibration certificate number, so traceability is on the paper.</summary>
    public string? ReferenceStandardCertificate { get; set; }

    /// <summary>When the reference standard is next due; a traceable chain with a lapsed link is no chain.</summary>
    public DateTime? ReferenceStandardDueAtUtc { get; set; }

    /// <summary>The lab's procedure, as a reference it can produce when asked.</summary>
    public string? ProcedureRef { get; set; }

    /// <summary>Temperature in the lab at the time, degrees Celsius.</summary>
    public decimal? TemperatureC { get; set; }

    /// <summary>Relative humidity in the lab at the time, percent.</summary>
    public decimal? HumidityPercent { get; set; }

    /// <summary>Expanded uncertainty of measurement, printed as ± value unit.</summary>
    public decimal? UncertaintyValue { get; set; }

    public string? UncertaintyUnit { get; set; }

    /// <summary>The coverage factor behind that uncertainty, usually 2 for 95%.</summary>
    public decimal? CoverageFactor { get; set; }

    /// <summary>The rule used to decide pass or fail, stated so the decision can be checked.</summary>
    public string? DecisionRule { get; set; }

    /// <summary>Who approved the certificate, when it is someone other than the inspector.</summary>
    public string? ApprovedByName { get; set; }

    /// <summary>
    /// Everything the printed certificate showed, captured at the moment it was issued. A
    /// certificate that changes when a template, a device or a lab's settings change afterwards is
    /// not a certificate, it is a view: this is what the paper said, and reprinting reads it back
    /// instead of reading today's data.
    /// </summary>
    public string? PrintSnapshotJson { get; set; }

    /// <summary>When the snapshot was taken. Null on certificates issued before snapshots existed.</summary>
    public DateTime? PrintSnapshotAtUtc { get; set; }

    /// <summary>
    /// The acceptance class the certificate was issued under, captured then. Null means no class
    /// was recorded at issue - and the reprint says so, rather than borrowing today's figure.
    /// </summary>
    public decimal? AccuracyClassAtIssue { get; set; }

    public DateTime? ApprovedAtUtc { get; set; }

    /// <summary>
    /// Set only when a technician recorded a pass while a point was outside its limit. The reason is
    /// printed on the certificate, because an override nobody can read is an override nobody made.
    /// </summary>
    public string? OverrideReason { get; set; }

    // ---------- the form this certificate was issued on ----------
    // Stored by code as well as by id: a certificate that is reprinted years later must print the
    // form it was issued on, even if the template row has since been edited or retired.

    public int? CertificateTemplateId { get; set; }

    public CertificateTemplate? CertificateTemplate { get; set; }

    public string? CertificateTemplateCode { get; set; }

    /// <summary>Temperature at the start of the calibration, when the form records a pair.</summary>
    public decimal? TemperatureStartC { get; set; }

    /// <summary>Temperature at the end.</summary>
    public decimal? TemperatureEndC { get; set; }

    /// <summary>Zero deviation before the first run.</summary>
    public decimal? ZeroBeforeM1 { get; set; }

    /// <summary>Zero deviation before the second run.</summary>
    public decimal? ZeroBeforeM2 { get; set; }

    /// <summary>Zero deviation after the third run, when the form records one.</summary>
    public decimal? ZeroAfterThirdRun { get; set; }

    /// <summary>Reference zero deviation.</summary>
    public decimal? ReferenceZeroDeviation { get; set; }

    // ---------- drift against the previous certificate ----------
    // The previous sheet may be in this system or may be one the lab holds on paper, so both a
    // link and the printed number are kept.

    public int? PreviousInspectionId { get; set; }

    public string? PreviousCertificateNumber { get; set; }

    public DateTime? PreviousCertificateDateUtc { get; set; }

    public ICollection<InspectionReading> Readings { get; set; } = new List<InspectionReading>();

    /// <summary>The signature blocks this job carries, in the order the form prints them.</summary>
    public ICollection<InspectionSignature> Signatures { get; set; } = new List<InspectionSignature>();
}
