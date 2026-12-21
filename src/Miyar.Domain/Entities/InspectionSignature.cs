using Miyar.Domain.Common;

namespace Miyar.Domain.Entities;

/// <summary>
/// One signature block on a certificate: which slot, what the form calls the role, and who signed
/// it in that job. The names are recorded per inspection, never defaulted from a previous one: a
/// certificate carries the people who signed it, not the people who usually sign.
/// </summary>
public class InspectionSignature : BaseEntity
{
    public int InspectionId { get; set; }

    public Inspection? Inspection { get; set; }

    /// <summary>Order on the paper, left to right.</summary>
    public int Slot { get; set; }

    /// <summary>The role as the form prints it, e.g. "Calibrated by" or "Reviewed by".</summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>The position under the name, e.g. Lab Technician, Lab Section Head.</summary>
    public string? Position { get; set; }

    /// <summary>Empty until this job records it; prints "— (يُستكمل)".</summary>
    public string? Name { get; set; }
}
