using Miyar.Domain.Common;

namespace Miyar.Domain.Entities;

/// <summary>
/// A lab / workshop. It is the scoping unit of the whole system:
/// a User belongs to exactly one department and only sees that department's equipment.
/// </summary>
public class Department : BaseEntity
{
    public string NameAr { get; set; } = string.Empty;

    public string NameEn { get; set; } = string.Empty;

    /// <summary>Short code used on labels and reports, e.g. ELEC.</summary>
    public string Code { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Archived departments are kept, never deleted: their rows stay so history still names them,
    /// and they disappear from the departments screen and from the user-assignment list.
    /// </summary>
    public bool IsArchived { get; set; }

    public DateTime? ArchivedAtUtc { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();

    public ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();
}
