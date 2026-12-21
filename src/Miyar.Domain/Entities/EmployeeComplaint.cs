using Miyar.Domain.Common;

namespace Miyar.Domain.Entities;

/// <summary>
/// A complaint recorded against an employee. The question an administrator asks before assigning
/// work is "has this person had complaints before?", so a complaint belongs to a user, carries the
/// details of what happened, and is closed with a resolution rather than deleted.
/// </summary>
public class EmployeeComplaint : BaseEntity
{
    public int UserId { get; set; }

    public User? User { get; set; }

    /// <summary>One line: what the complaint is about.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>What happened, in the reporter's words.</summary>
    public string Details { get; set; } = string.Empty;

    public DateTime ReportedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>The administrator who recorded it, when they are a user of this system.</summary>
    public int? ReportedByUserId { get; set; }

    public User? ReportedBy { get; set; }

    /// <summary>Open until it is resolved; a resolved complaint keeps its resolution.</summary>
    public bool IsResolved { get; set; }

    public DateTime? ResolvedAtUtc { get; set; }

    public string? Resolution { get; set; }
}
