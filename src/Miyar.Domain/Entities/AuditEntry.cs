namespace Miyar.Domain.Entities;

/// <summary>
/// Who changed what, when. Written by the persistence layer on every save, so no service can
/// forget to log. It deliberately does not inherit BaseEntity: an audit row has no author to
/// stamp and must never be updated.
/// </summary>
public class AuditEntry
{
    public long Id { get; set; }

    public DateTime AtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Null when the change came from the system itself (seeding, a background job).</summary>
    public int? UserId { get; set; }

    public string? UserEmail { get; set; }

    /// <summary>Entity type name, e.g. "Equipment".</summary>
    public string Entity { get; set; } = string.Empty;

    public string? EntityId { get; set; }

    /// <summary>Added, Modified or Deleted.</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Readable summary of the changed fields, e.g. "State: InService -> OutOfService".</summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>
    /// Set when many rows are one act - a migration, a bulk import. The trail then shows the act
    /// once, under BatchTitle, with the rows behind it, instead of four hundred lines of machinery.
    /// </summary>
    public string? BatchId { get; set; }

    /// <summary>What the batch did, in one sentence, as a person would say it.</summary>
    public string? BatchTitle { get; set; }

    /// <summary>The request's correlation id, so an audit row can be tied to the log line.</summary>
    public string? CorrelationId { get; set; }
}
