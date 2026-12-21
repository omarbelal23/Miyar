namespace Miyar.Application.Users;

public sealed record UserDto(
    int Id,
    string FullName,
    string Username,
    string? Email,
    string Role,
    string RoleAr,
    string RoleEn,
    int? DepartmentId,
    string? DepartmentNameAr,
    string? DepartmentNameEn,
    bool IsActive,
    DateTime? LastLoginAtUtc,
    string? Address,
    int? HireYear,
    int ComplaintCount,
    int OpenComplaintCount)
{
    /// <summary>The question an administrator asks: has this person had complaints before?</summary>
    public bool HasComplaints => ComplaintCount > 0;
}

public sealed record CreateUserRequest(
    string FullName,
    string Username,
    string Password,
    string Role,
    int? DepartmentId,
    string? Address = null,
    int? HireYear = null);

public sealed record UpdateUserRequest(
    string FullName,
    string Username,
    string Role,
    int? DepartmentId,
    bool IsActive,
    string? Address = null,
    int? HireYear = null);

public sealed record ResetPasswordRequest(string NewPassword);

public sealed record ComplaintDto(
    int Id,
    string Title,
    string Details,
    DateTime ReportedAtUtc,
    string? ReportedBy,
    bool IsResolved,
    DateTime? ResolvedAtUtc,
    string? Resolution);

/// <summary>One person's own record: the profile and every complaint recorded against them.</summary>
public sealed record UserProfileDto(UserDto User, IReadOnlyList<ComplaintDto> Complaints);

public sealed record CreateComplaintRequest(string Title, string Details);

public sealed record ResolveComplaintRequest(string Resolution);
