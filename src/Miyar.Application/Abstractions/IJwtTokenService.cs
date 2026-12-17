using Miyar.Domain.Entities;

namespace Miyar.Application.Abstractions;

public sealed record JwtToken(string AccessToken, DateTime ExpiresAtUtc);

public interface IJwtTokenService
{
    JwtToken Create(User user);
}
