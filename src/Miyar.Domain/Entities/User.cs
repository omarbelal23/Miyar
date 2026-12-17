using Miyar.Domain.Common;
using Miyar.Domain.Enums;

namespace Miyar.Domain.Entities;

/// <summary>
/// An employee account. There is no public registration: an Admin creates every account
/// and decides which department it belongs to.
/// </summary>
public class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    /// <summary>PBKDF2 hash produced by ASP.NET Core Identity's PasswordHasher. Never the plain password.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.User;

    /// <summary>Null for Admins, who work across all departments.</summary>
    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? LastLoginAtUtc { get; set; }
}
