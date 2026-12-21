using Miyar.Domain.Common;
using Miyar.Domain.Enums;

namespace Miyar.Domain.Entities;

/// <summary>
/// An employee account. There is no public registration: an Admin creates every account
/// and decides which department it belongs to.
/// The username is the identity: it is unique and it is what signs in. An email address is
/// optional and never required — the lab does not want mail in the account flow — but when one
/// is stored it can also be used to sign in. The full name is only a display name.
/// </summary>
public class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;

    /// <summary>Unique, validated, and what signs in.</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>Optional. Never required, never used to send anything, and can also sign in.</summary>
    public string? Email { get; set; }

    /// <summary>Where the person is based, as recorded by the administrator.</summary>
    public string? Address { get; set; }

    /// <summary>The year the person joined. A year, not a full date: that is what the record keeps.</summary>
    public int? HireYear { get; set; }

    /// <summary>Complaints recorded against this person. Read together with the profile.</summary>
    public List<EmployeeComplaint> Complaints { get; set; } = new();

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

    /// <summary>Usernames and emails are compared case-insensitively, so both are stored trimmed and lower case.</summary>
    public static string NormalizeUsername(string username) => (username ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>Emails are compared case-insensitively, so they are stored trimmed and lower case.</summary>
    public static string NormalizeEmail(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>3 to 60 characters: letters, digits, dot, dash and underscore. No spaces.</summary>
    public static bool IsValidUsername(string username)
    {
        var normalized = NormalizeUsername(username);
        return normalized.Length is >= 3 and <= 60 &&
               normalized.All(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_');
    }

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
