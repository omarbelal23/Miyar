using Miyar.Domain.Common;
using Miyar.Domain.Enums;

namespace Miyar.Domain.Entities;

/// <summary>
/// An employee account. There is no public registration: an Admin creates every account
/// and decides which department it belongs to.
/// The email is the identity: it is unique and it is what signs in. The full name is only a
/// display name and never authenticates anything.
/// </summary>
public class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;

    /// <summary>Unique, validated, and used as the login name.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>PBKDF2 hash produced by ASP.NET Core Identity's PasswordHasher. Never the plain password.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.User;

    /// <summary>Null for Admins, who work across all departments.</summary>
    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? LastLoginAtUtc { get; set; }

    /// <summary>
    /// Changes whenever the account's security-relevant state changes (password, email, role,
    /// department, active flag). Every token carries it, and a request whose stamp no longer
    /// matches is rejected, so a change takes effect immediately instead of when the token expires.
    /// </summary>
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Emails are compared case-insensitively, so they are stored trimmed and lower case.</summary>
    public static string NormalizeEmail(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    public static bool IsValidEmail(string email)
    {
        var normalized = NormalizeEmail(email);

        if (normalized.Length is < 5 or > 200 || normalized.Count(c => c == '@') != 1)
        {
            return false;
        }

        var parts = normalized.Split('@');
        return parts[0].Length > 0 && parts[1].Contains('.') && !parts[1].StartsWith('.') && !parts[1].EndsWith('.');
    }
}
