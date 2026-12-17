namespace Miyar.Application.Auth;

public sealed record LoginRequest(string UserName, string Password);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    int UserId,
    string FullName,
    string UserName,
    string Email,
    string Role,
    int? DepartmentId,
    string? DepartmentNameAr,
    string? DepartmentNameEn);

public sealed record MeResponse(
    int UserId,
    string FullName,
    string UserName,
    string Email,
    string Role,
    int? DepartmentId,
    string? DepartmentNameAr,
    string? DepartmentNameEn);
