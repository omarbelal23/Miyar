using Miyar.Domain.Common;

namespace Miyar.Domain.Entities;

/// <summary>
/// One measurement point on a certificate: the point on the device's range, what the reference
/// standard read, what the device read, the error, and the limit it was judged against.
/// The points are what turns a pass/fail sheet into a calibration certificate.
/// </summary>
public class InspectionReading : BaseEntity
{
    public int InspectionId { get; set; }

    public Inspection? Inspection { get; set; }

    /// <summary>Order on the certificate, so the points print in the order they were taken.</summary>
    public int Position { get; set; }

    /// <summary>The point as the lab names it, e.g. "50% من المدى" or "10 bar".</summary>
    public string Point { get; set; } = string.Empty;

    /// <summary>What the reference standard read.</summary>
    public decimal? ReferenceValue { get; set; }

    /// <summary>What the device under calibration read on the first run (M1).</summary>
    public decimal? MeasuredValue { get; set; }

    /// <summary>
    /// The second run (M2) on the accredited form. Without it there is no hysteresis and no mean,
    /// which is why the template decides whether the wizard asks for it.
    /// </summary>
    public decimal? MeasuredValue2 { get; set; }

    /// <summary>What the reference standard read at this nominal point.</summary>
    public decimal? StandardValue { get; set; }

    /// <summary>
    /// The reference standard read a second time at the same point. His accredited results sheet
    /// prints M1 and M2 side by side and takes their mean, so a form that records only one reading
    /// loses a number his procedure already takes.
    /// </summary>
    public decimal? StandardValue2 { get; set; }

    /// <summary>(M1 + M2) / 2, computed and stored at issue so the paper never recomputes.</summary>
    public decimal? MeanValue { get; set; }

    /// <summary>M1 - M2 at this point: the difference between increasing and decreasing load.</summary>
    public decimal? HysteresisValue { get; set; }

    /// <summary>This point's mean minus the same point's mean on the previous certificate.</summary>
    public decimal? DriftValue { get; set; }

    /// <summary>Measured minus reference, stored so the printed error never drifts from the data.</summary>
    public decimal? ErrorValue { get; set; }

    /// <summary>The limit at this point, in the device's unit.</summary>
    public decimal? Tolerance { get; set; }

    /// <summary>
    /// Where the limit came from when it was the device's acceptance percentage: 1 means "1% of full
    /// scale", and the certificate prints both the percentage and the figure it produced. Null when
    /// the technician typed the limit for this job.
    /// </summary>
    public decimal? AcceptancePercent { get; set; }

    public string? Unit { get; set; }

    /// <summary>Whether this point was inside its limit. Null when no limit is known.</summary>
    public bool? Passed { get; set; }

    // ---------- the uncertainty budget, computed at issue time ----------
    // Stored rather than recomputed: the standard's own uncertainty can be re-entered later, and a
    // reprint must show the numbers the certificate was issued with.

    public decimal? UncertaintyStd { get; set; }

    public decimal? UncertaintyStdDrift { get; set; }

    public decimal? UncertaintyTemperature { get; set; }

    public decimal? UncertaintyStdError { get; set; }

    public decimal? UncertaintyStdResolution { get; set; }

    public decimal? UncertaintyZeroDeviation { get; set; }

    public decimal? UncertaintyHysteresis { get; set; }

    public decimal? UncertaintyUutResolution { get; set; }

    public decimal? UncertaintyHead { get; set; }

    public decimal? UncertaintyCombined { get; set; }

    public decimal? UncertaintyExpanded { get; set; }
}
