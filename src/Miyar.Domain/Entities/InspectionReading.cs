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

    /// <summary>What the device under calibration read.</summary>
    public decimal? MeasuredValue { get; set; }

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
}
