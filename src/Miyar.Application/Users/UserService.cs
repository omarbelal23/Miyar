using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Domain.Common;
using Miyar.Domain.Entities;
using Miyar.Domain.Enums;

namespace Miyar.Application.Users;

/// <summary>
/// Admin-only account management. The Admin is the only one who can create accounts
/// and the only one who decides which department an account belongs to.
/// </summary>
public class UserService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IPasswordHasher _passwordHasher;

    public UserService(IApplicationDbContext db, ICurrentUser currentUser, IPasswordHasher passwordHasher)
    {
        _db = db;
        _currentUser = currentUser;
        _passwordHasher = passwordHasher;
    }

    public async Task<PagedResult<UserDto>> ListAsync(int? departmentId, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        var query = _db.Users.AsNoTracking();

        if (departmentId is not null)
        {
            query = query.Where(u => u.DepartmentId == departmentId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u => u.FullName.Contains(term) || u.UserName.Contains(term) || u.Email.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await Project(query.OrderBy(u => u.FullName).Page(page, pageSize))
            .ToListAsync(cancellationToken);

        return new PagedResult<UserDto>(items, page < 1 ? 1 : page, pageSize is < 1 or > 200 ? 20 : pageSize, total);
    }

    public async Task<UserDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        var dto = await Project(_db.Users.AsNoTracking().Where(u => u.Id == id))
            .FirstOrDefaultAsync(cancellationToken);

        return dto ?? throw NotFoundException.For("User", id);
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        var userName = (request.UserName ?? string.Empty).Trim().ToLowerInvariant();
        var role = ParseRole(request.Role);

        if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(request.Email))
        {
            throw new ValidationException("FullName, UserName and Email are required.");
        }

        if (userName.Length is < 3 or > 32)
        {
            throw new ValidationException("UserName must be between 3 and 32 characters.");
        }

        if (!request.Email.Contains('@'))
        {
            throw new ValidationException("Email is not valid.");
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            throw new ValidationException("Password must be at least 8 characters.");
        }

        var userNameTaken = await _db.Users.AnyAsync(u => u.UserName.ToLower() == userName, cancellationToken);
        if (userNameTaken)
        {
            throw new ConflictException($"The username '{userName}' is already taken.");
        }

        var departmentId = await ResolveDepartmentAsync(role, request.DepartmentId, cancellationToken);

        var user = new User
        {
            FullName = request.FullName.Trim(),
            UserName = userName,
            Email = request.Email.Trim(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = role,
            DepartmentId = departmentId,
            IsActive = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        return await GetAsync(user.Id, cancellationToken);
    }

    public async Task<UserDto> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
                   ?? throw NotFoundException.For("User", id);

        var role = ParseRole(request.Role);

        if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Email))
        {
            throw new ValidationException("FullName and Email are required.");
        }

        if (user.Id == _currentUser.UserId && (role != UserRole.Admin || !request.IsActive))
        {
            throw new ConflictException("You cannot remove your own admin role or disable your own account.");
        }

        var departmentId = await ResolveDepartmentAsync(role, request.DepartmentId, cancellationToken);

        user.FullName = request.FullName.Trim();
        user.Email = request.Email.Trim();
        user.Role = role;
        user.DepartmentId = departmentId;
        user.IsActive = request.IsActive;
        user.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task ResetPasswordAsync(int id, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
        {
            throw new ValidationException("Password must be at least 8 characters.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
                   ?? throw NotFoundException.For("User", id);

        user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        user.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<int?> ResolveDepartmentAsync(UserRole role, int? requestedDepartmentId, CancellationToken cancellationToken)
    {
        if (role == UserRole.Admin)
        {
            // Admins work across all departments, so they carry no department.
            return null;
        }

        if (requestedDepartmentId is null)
        {
            throw new ValidationException("A department is required for a normal user.");
        }

        var department = await _db.Departments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == requestedDepartmentId, cancellationToken)
            ?? throw ValidationExceptionForDepartment(requestedDepartmentId.Value);

        if (!department.IsActive)
        {
            throw new ConflictException("This department is not active.");
        }

        return department.Id;
    }

    private static ValidationException ValidationExceptionForDepartment(int id) =>
        new($"Department with id '{id}' was not found.");

    private static UserRole ParseRole(string? role)
    {
        if (Enum.TryParse<UserRole>(role, ignoreCase: true, out var parsed))
        {
            return parsed;
        }

        throw new ValidationException("Role must be either 'Admin' or 'User'.");
    }

    private void EnsureAdmin()
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException("Only an administrator can manage users.");
        }
    }

    private static IQueryable<UserDto> Project(IQueryable<User> query) =>
        query.Select(u => new UserDto(
            u.Id,
            u.FullName,
            u.UserName,
            u.Email,
            u.Role == UserRole.Admin ? "Admin" : "User",
            u.DepartmentId,
            u.Department == null ? null : u.Department.NameAr,
            u.Department == null ? null : u.Department.NameEn,
            u.IsActive,
            u.LastLoginAtUtc));
}
