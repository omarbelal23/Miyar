using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Miyar.Application.Abstractions;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Identity;

/// <summary>
/// Issues the access token. The claims are the only thing the API needs to scope a request:
/// the role and the department travel inside the token, so no database read is needed per request.
/// </summary>
public class JwtTokenService : IJwtTokenService
{
    public const string SecurityStampClaim = "stamp";
    public const string DepartmentIdClaim = "department_id";
    public const string DepartmentNameClaim = "department_name";

    private readonly JwtOptions _options;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public JwtToken Create(User user)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_options.ExpiryMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("full_name", user.FullName),
            new(SecurityStampClaim, user.SecurityStamp)
        };

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            claims.Add(new Claim(ClaimTypes.Email, user.Email));
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, user.Email));
        }

        if (user.DepartmentId is not null)
        {
            claims.Add(new Claim(DepartmentIdClaim, user.DepartmentId.Value.ToString()));
        }

        if (user.Department is not null)
        {
            claims.Add(new Claim(DepartmentNameClaim, user.Department.NameEn));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials);

        return new JwtToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
