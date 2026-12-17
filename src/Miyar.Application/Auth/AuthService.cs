using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Domain.Common;
using Miyar.Domain.Entities;

namespace Miyar.Application.Auth;

/// <summary>
/// Login and password change. There is no registration: accounts are created by an Admin.
/// </summary>
public class AuthService
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwt;

    public AuthService(IApplicationDbContext db, IPasswordHasher passwordHasher, IJwtTokenService jwt)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwt = jwt;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ValidationException("UserName and Password are required.");
        }

        var userName = request.UserName.Trim().ToLowerInvariant();

        var user = await _db.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.UserName.ToLower() == userName, cancellationToken);

        // One message for "no such user" and "wrong password": never tell an attacker which one it was.
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedException("Invalid username or password.");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException("This account is disabled. Contact the administrator.");
        }

        if (user.Role == Domain.Enums.UserRole.User && user.DepartmentId is null)
        {
            throw new ForbiddenException("This account is not assigned to a department yet. Contact the administrator.");
        }

        user.LastLoginAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        var token = _jwt.Create(user);

        return new LoginResponse(
            token.AccessToken,
            token.ExpiresAtUtc,
            user.Id,
            user.FullName,
            user.UserName,
            user.Email,
            user.Role.ToString(),
            user.DepartmentId,
            user.Department?.NameAr,
            user.Department?.NameEn);
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
        {
            throw new ValidationException("The new password must be at least 8 characters.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
                   ?? throw NotFoundException.For("User", userId);

        if (!_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new ValidationException("The current password is not correct.");
        }

        user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        user.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<MeResponse> GetMeAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .Include(u => u.Department)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw NotFoundException.For("User", userId);

        return new MeResponse(
            user.Id,
            user.FullName,
            user.UserName,
            user.Email,
            user.Role.ToString(),
            user.DepartmentId,
            user.Department?.NameAr,
            user.Department?.NameEn);
    }
}
