namespace Miyar.Domain.Common;

/// <summary>
/// Every entity in Miyar shares these three fields: an identity and the two audit stamps.
/// Keeping them here means no table can forget to record when its row was created.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }
}
