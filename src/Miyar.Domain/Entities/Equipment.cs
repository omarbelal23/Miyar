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

    public string PartNumber { get; set; } = string.Empty;

    public string SerialNumber { get; set; } = string.Empty;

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

    /// <summary>How many days before the due date a device counts as "due soon".</summary>
    public const int DueSoonWindowDays = 30;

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

        if (NextDueAtUtc is null)
        {
            return CalibrationState.InService;
        }

        if (NextDueAtUtc.Value <= utcNow)
        {
            return CalibrationState.Overdue;
        }

        return NextDueAtUtc.Value <= utcNow.AddDays(DueSoonWindowDays)
            ? CalibrationState.DueSoon
            : CalibrationState.InService;
    }

    /// <summary>Recomputes the due date after a calibration. The only place this rule lives.</summary>
    public void ApplyCalibration(DateTime calibratedAtUtc, int intervalDays)
    {
        CalibrationIntervalDays = intervalDays;
        LastCalibratedAtUtc = calibratedAtUtc;
        NextDueAtUtc = calibratedAtUtc.AddDays(intervalDays);
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
