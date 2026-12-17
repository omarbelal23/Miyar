using Microsoft.AspNetCore.Identity;
using Miyar.Application.Abstractions;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Identity;

/// <summary>
/// ASP.NET Core Identity's PBKDF2 implementation, used on its own without the full Identity stack.
/// It produces salted, iterated hashes and can verify its own format after a framework upgrade.
/// </summary>
public class PasswordHasherAdapter : IPasswordHasher
{
    private readonly PasswordHasher<User> _inner = new();

    public string Hash(string password) => _inner.HashPassword(new User(), password);

    public bool Verify(string password, string hash)
    {
        var result = _inner.VerifyHashedPassword(new User(), hash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
