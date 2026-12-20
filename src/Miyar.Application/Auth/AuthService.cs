using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Localization;
using Miyar.Domain.Common;
using Miyar.Domain.Entities;

namespace Miyar.Application.Auth;

/// <summary>
/// Login and password change. There is no registration: accounts are created by an Admin.
/// The email is the identity; the full name is only a display name and never signs in.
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
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ValidationException(MessageKeys.AuthEmailRequired);
        }

        var email = User.NormalizeEmail(request.Email);

        var user = await _db.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        // One message for "no such account" and "wrong password": never tell an attacker which it was.
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedException(MessageKeys.AuthInvalidCredentials);
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException(MessageKeys.AuthAccountDisabled);
        }

        if (user.Role == Domain.Enums.UserRole.User && user.DepartmentId is null)
        {
            throw new ForbiddenException(MessageKeys.AuthNoDepartment);
        }

        user.LastLoginAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        var token = _jwt.Create(user);
        var role = Messages.RoleLabels(user.Role);

        return new LoginResponse(
            token.AccessToken,
            token.ExpiresAtUtc,
            user.Id,
            user.FullName,
            user.Email,
            user.Role.ToString(),
            role.Ar,
            role.En,
            user.DepartmentId,
            user.Department?.NameAr,
            user.Department?.NameEn);
    }

    public async Task<ChangePasswordResponse> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
        {
            throw new ValidationException(MessageKeys.AuthPasswordTooShort);
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
                   ?? throw new NotFoundException(MessageKeys.UserNotFound, userId);

        if (!_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new ValidationException(MessageKeys.AuthCurrentPasswordWrong);
        }

        user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        // Every other session is now invalid. This one gets a token for the new stamp.
        return new ChangePasswordResponse(_jwt.Create(user).AccessToken);
    }

    /// <summary>
    /// Change my own sign-in email. The current password is required, the new address is validated
    /// and checked against every other account, and the token stays valid because it is keyed to
    /// the user id, not to the email.
    /// </summary>
    public async Task<ChangeEmailResponse> ChangeEmailAsync(int userId, ChangeEmailRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CurrentPassword))
        {
            throw new ValidationException(MessageKeys.AuthCurrentPasswordWrong);
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
                   ?? throw new NotFoundException(MessageKeys.UserNotFound, userId);

        if (!_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new ValidationException(MessageKeys.AuthCurrentPasswordWrong);
        }

        if (string.IsNullOrWhiteSpace(request.NewEmail) || !User.IsValidEmail(request.NewEmail))
        {
            throw new ValidationException(MessageKeys.AuthEmailInvalid);
        }

        var email = User.NormalizeEmail(request.NewEmail);
        if (string.Equals(email, user.Email, StringComparison.OrdinalIgnoreCase))
        {
            return new ChangeEmailResponse(await GetMeAsync(userId, cancellationToken), null);
        }

        var taken = await _db.Users.AnyAsync(u => u.Email == email && u.Id != userId, cancellationToken);
        if (taken)
        {
            throw new ConflictException(MessageKeys.AuthEmailTaken, email);
        }

        user.Email = email;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        // The stamp bump kills every other session, this one included. Hand this session a token
        // minted with the new stamp so the screen keeps working and shows the new address.
        var me = await GetMeAsync(userId, cancellationToken);
        return new ChangeEmailResponse(me, _jwt.Create(user).AccessToken);
    }

    public async Task<MeResponse> GetMeAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .Include(u => u.Department)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException(MessageKeys.UserNotFound, userId);

        var role = Messages.RoleLabels(user.Role);

        return new MeResponse(
            user.Id,
            user.FullName,
            user.Email,
            user.Role.ToString(),
            role.Ar,
            role.En,
            user.DepartmentId,
            user.Department?.NameAr,
            user.Department?.NameEn);
    }
}
