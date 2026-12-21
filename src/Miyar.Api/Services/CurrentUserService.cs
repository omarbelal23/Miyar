using System.Security.Claims;
using Miyar.Application.Abstractions;
using Miyar.Domain.Enums;
using Miyar.Infrastructure.Identity;

namespace Miyar.Api.Services;

/// <summary>
/// Reads the current user out of the validated JWT claims. Nothing in the request body
/// can change who the user is or which department they belong to.
/// </summary>
public class CurrentUserService : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public int? UserId => ParseInt(Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value);

    public string? Username => Principal?.FindFirst(ClaimTypes.Name)?.Value;

    public string? Email => Principal?.FindFirst(ClaimTypes.Email)?.Value;

    public UserRole? Role =>
        Enum.TryParse<UserRole>(Principal?.FindFirst(ClaimTypes.Role)?.Value, out var role) ? role : null;

    public int? DepartmentId => ParseInt(Principal?.FindFirst(JwtTokenService.DepartmentIdClaim)?.Value);

    public bool IsAdmin => Role == UserRole.Admin;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    private static int? ParseInt(string? value) =>
        int.TryParse(value, out var parsed) ? parsed : null;
}
