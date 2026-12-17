using Miyar.Domain.Enums;

namespace Miyar.Application.Abstractions;

/// <summary>
/// Who is making the current request. The API fills it from the JWT claims;
/// the application services read it to scope every query by department.
/// </summary>
public interface ICurrentUser
{
    int? UserId { get; }

    string? UserName { get; }

    UserRole? Role { get; }

    int? DepartmentId { get; }

    bool IsAdmin { get; }

    bool IsAuthenticated { get; }
}
