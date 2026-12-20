namespace Miyar.Application.Auth;

public sealed record LoginRequest(string Email, string Password);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record ChangeEmailRequest(string CurrentPassword, string NewEmail);

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    int UserId,
    string FullName,
    string Email,
    string Role,
    string RoleAr,
    string RoleEn,
    int? DepartmentId,
    string? DepartmentNameAr,
    string? DepartmentNameEn);

public sealed record ChangeEmailResponse(MeResponse User, string? AccessToken);

public sealed record ChangePasswordResponse(string AccessToken);

public sealed record MeResponse(
    int UserId,
    string FullName,
    string Email,
    string Role,
    string RoleAr,
    string RoleEn,
    int? DepartmentId,
    string? DepartmentNameAr,
    string? DepartmentNameEn);
