namespace Miyar.Application.Users;

public sealed record UserDto(
    int Id,
    string FullName,
    string UserName,
    string Email,
    string Role,
    int? DepartmentId,
    string? DepartmentNameAr,
    string? DepartmentNameEn,
    bool IsActive,
    DateTime? LastLoginAtUtc);

public sealed record CreateUserRequest(
    string FullName,
    string UserName,
    string Email,
    string Password,
    string Role,
    int? DepartmentId);

public sealed record UpdateUserRequest(
    string FullName,
    string Email,
    string Role,
    int? DepartmentId,
    bool IsActive);

public sealed record ResetPasswordRequest(string NewPassword);
