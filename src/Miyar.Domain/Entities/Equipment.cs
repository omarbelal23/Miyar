using Miyar.Domain.Common;
using Miyar.Domain.Enums;

namespace Miyar.Domain.Entities;

/// <summary>
/// A device under calibration. Identity is the label (unique) and the serial number (unique).
/// </summary>
public class Equipment : BaseEntity
{
    /// <summary>Business label printed on the device, e.g. ELEC-0001. Unique.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Archived, not deleted. An archived device keeps its label, its history and its certificate
    /// numbers, stays readable by id, and disappears from the register, the dashboard and every
    /// export until somebody restores it. This is how a demo row or a retired device leaves the
    /// working register without destroying the record of what was calibrated on it.
    /// </summary>
    public bool IsArchived { get; set; }

    /// <summary>
    /// Bumped on every edit and checked in the WHERE clause, so two admins editing the same
    /// device cannot silently overwrite each other: the second save is refused instead.
    /// </summary>
    public int Version { get; set; }

    /// <summary>Model (P.N in the government register). Null when the source has none.</summary>
    public string? PartNumber { get; set; }

    /// <summary>Serial number (S.N). Null when the source has none: never invented to fill a gap.</summary>
    public string? SerialNumber { get; set; }

    // ---------- The real register's own fields ----------
    // These come from the government equipment register (ن/202/52). Everything here is nullable
    // on purpose: the register leaves fields empty, and an empty field must stay empty rather than
    // be filled with a plausible-looking guess.

    /// <summary>The device code the register uses as its business key, e.g. AR/P:01.</summary>
    public string? DeviceCode { get; set; }

    /// <summary>Responsible person for the device.</summary>
    public string? ResponsibleName { get; set; }

    /// <summary>That person's registry number (سجل). It identifies the person, never the device.</summary>
    public string? ResponsibleRegisterNumber { get; set; }

    // ---------- reference standard override ----------
    // Empty on almost every device: the lab's standard applies. Set only when this particular
    // device is calibrated against a different reference instrument.

    public string? ReferenceStandardName { get; set; }

    public string? ReferenceStandardCertificate { get; set; }

    public DateTime? ReferenceStandardDueAtUtc { get; set; }

    public decimal? RangeFrom { get; set; }

    public decimal? RangeTo { get; set; }

    /// <summary>Normalised unit, e.g. bar, MPa, kg/cm².</summary>
    public string? Unit { get; set; }

    /// <summary>Acceptance criteria as written, e.g. "+/-1% FS". Separate from accuracy.</summary>
    public string? AcceptanceCriteria { get; set; }

    /// <summary>
    /// The acceptance limit as a percentage of full scale - the figure the register's "% FS" column
    /// never carries. Empty means nobody has chosen it, and a certificate must then judge nothing
    /// rather than invent a limit. A technician can still type a limit for one job.
    /// </summary>
    public decimal? AcceptancePercentFs { get; set; }

    // ---------- what the certificate prints about the instrument ----------
    // The register carries none of these as a value: its accuracy column repeats the literal "% FS"
    // on all 444 rows, so every figure below is entered by the lab, never inherited from the import.

    /// <summary>Manufacture, e.g. the country or maker the form asks for.</summary>
    public string? Manufacture { get; set; }

    /// <summary>Model / type as the form prints it.</summary>
    public string? ModelType { get; set; }

    /// <summary>Resolution, with its unit, e.g. "0.1 bar".</summary>
    public string? ResolutionValue { get; set; }

    public string? Resolution { get; set; }

    /// <summary>Calibration interval in months (the register works in months, not days).</summary>
    public int? IntervalMonths { get; set; }

    public int? DueMonth { get; set; }

    public int? DueYear { get; set; }

    /// <summary>Centre code, present for only part of the register.</summary>
    public string? CentreCode { get; set; }

    public string? ClassificationCode { get; set; }

    public string? DeviceType { get; set; }

    public string? ActivityCode { get; set; }

    public string? RankCode { get; set; }

    /// <summary>Where the calibration is performed (the register names two).</summary>
    public string? CalibrationLocation { get; set; }

    /// <summary>
    /// The second calibration place the old system records beside the first, with its own week,
    /// year and last date. The lab reads them as "where it is calibrated" and "where it is
    /// calibrated when the first is unavailable", so they are kept apart rather than merged.
    /// </summary>
    public string? CalibrationLocation2 { get; set; }

    /// <summary>The week of the year the first calibration place plans for.</summary>
    public int? CalibrationWeek { get; set; }

    public int? CalibrationYear { get; set; }

    public int? CalibrationWeek2 { get; set; }

    public int? CalibrationYear2 { get; set; }

    /// <summary>The last date recorded at the second calibration place.</summary>
    public DateTime? LastCalibrationDate2 { get; set; }

    /// <summary>Supplier the device was bought from (المورد), as the old system records it.</summary>
    public string? SupplierName { get; set; }

    /// <summary>Item class (الصنف): the kind of thing this is, in the store's own words.</summary>
    public string? ItemName { get; set; }

    /// <summary>Free notes the old system keeps beside the device (ملاحظات), e.g. a repair ticket.</summary>
    public string? Notes { get; set; }

    /// <summary>
    /// The workshop or administration the device belongs to, as the register prints it. Kept as
    /// text beside the lab, not as a department: a technician belongs to a lab, and a device comes
    /// from a workshop, and the two are different things.
    /// </summary>
    public string? Workshop { get; set; }

    public int? PlanWeek { get; set; }

    public int? PlanYear { get; set; }

    public DateTime? LastCalibrationDate { get; set; }

    public DateTime? LastReportDate { get; set; }

    public DateTime? PurchaseDate { get; set; }

    public DateTime? ServiceStartDate { get; set; }

    public string? RepairState { get; set; }

    public string? RepairCode { get; set; }

    /// <summary>The engineer who calibrates, as distinct from the person responsible for the device.</summary>
    public string? CalibratingEngineer { get; set; }

    /// <summary>Which page and row of the source register this record came from, for tracing back.</summary>
    public int? SourcePage { get; set; }

    public int? SourceRow { get; set; }

    /// <summary>Set when the register repeats this device code on another device.</summary>
    public bool HasDuplicateCode { get; set; }

    /// <summary>Measurement range as text, e.g. "0-1000 kPa". Kept as text because units vary per device.</summary>
    public string Range { get; set; } = string.Empty;

    /// <summary>Accuracy as text, e.g. "+/-0.5% FS".</summary>
    public string Accuracy { get; set; } = string.Empty;

    /// <summary>Relative path of the photo inside the file storage, or null.</summary>
    public string? ImagePath { get; set; }

    /// <summary>
    /// Opaque random token carried by the printed QR code. The QR does not expose the database id,
    /// so a scanned code cannot be guessed or enumerated.
    /// </summary>
    public string QrToken { get; set; } = string.Empty;

    public int DepartmentId { get; set; }

    public Department? Department { get; set; }

    /// <summary>How long a calibration stays valid, in days (e.g. 365).</summary>
    public int CalibrationIntervalDays { get; set; } = 365;

    public DateTime? LastCalibratedAtUtc { get; set; }

    /// <summary>LastCalibratedAtUtc + CalibrationIntervalDays. Stored so the database can index and sort on it.</summary>
    public DateTime? NextDueAtUtc { get; set; }

    /// <summary>Set when an inspection fails; the device stays out of service until it passes again.</summary>
    public bool IsOutOfService { get; set; }

    /// <summary>Every inspection ever recorded for this device.</summary>
    public List<Inspection> Inspections { get; set; } = new();

    /// <summary>
    /// How many days before the due date a device counts as "due soon", and therefore appears in
    /// the queue. Sixty, not thirty: a calibration has to be booked, a technician assigned and a
    /// standard set aside, and a warning that arrives with thirty days left arrives after the work
    /// was already scheduled without it. The register dates a device to the end of a month, so the
    /// window also decides whether a batch due at the end of next month is visible today.
    /// </summary>
    public const int DueSoonWindowDays = 60;

    /// <summary>
    /// The state is calculated, not stored: one place decides what "overdue" means,
    /// and no background job has to flip a column when a date passes.
    /// </summary>
    public CalibrationState StateAt(DateTime utcNow)
    {
        if (IsOutOfService)
        {
            return CalibrationState.OutOfService;
        }

        // No calibration recorded at all: the plan sheet gave it a due date, but a due date is not
        // a record of a calibration. Out of service still wins, because that is a decision someone
        // made about the device rather than an absence of one.
        if (LastCalibratedAtUtc is null && Inspections.Count == 0)
        {
            return CalibrationState.NotRecorded;
        }

        if (NextDueAtUtc is null)
        {
            return CalibrationState.InService;
        }

        // Due today is due, not late. Overdue starts the day after the due date; the caller passes
        // the start of the lab's day so this is the same line everywhere it is asked.
        if (NextDueAtUtc.Value < utcNow)
        {
            return CalibrationState.Overdue;
        }

        return NextDueAtUtc.Value <= utcNow.AddDays(DueSoonWindowDays)
            ? CalibrationState.DueSoon
            : CalibrationState.InService;
    }

    /// <summary>Recomputes the due date after a calibration. The only place this rule lives.</summary>
    public void ApplyCalibration(DateTime calibratedAtUtc, int intervalDays, int? intervalMonths = null)
    {
        CalibrationIntervalDays = intervalDays;
        LastCalibratedAtUtc = calibratedAtUtc;

        // The register states its interval in months; a due date computed as months x 30 days lands
        // before the month it names. Where the register holds months, the due date is that many
        // calendar months on, same day of the month.
        NextDueAtUtc = intervalMonths is > 0
            ? calibratedAtUtc.AddMonths(intervalMonths.Value)
            : calibratedAtUtc.AddDays(intervalDays);

        UpdatedAtUtc = DateTime.UtcNow;
    }
}
