using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Application.Localization;
using Miyar.Domain.Common;
using Miyar.Domain.Entities;
using Miyar.Domain.Enums;

namespace Miyar.Application.Users;

/// <summary>
/// Admin-only account management. The Admin creates every account, decides the department,
/// and the email address is the identity the person signs in with.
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
            query = query.Where(u =>
                u.FullName.Contains(term) ||
                u.Username.Contains(term) ||
                (u.Email != null && u.Email.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(u => u.FullName)
            .Page(page, pageSize)
            .Select(u => new
            {
                User = u,
                DepartmentNameAr = u.Department == null ? null : u.Department.NameAr,
                DepartmentNameEn = u.Department == null ? null : u.Department.NameEn
            })
            .ToListAsync(cancellationToken);

        var items = rows.Select(r => ToDto(r.User, r.DepartmentNameAr, r.DepartmentNameEn)).ToList();

        return new PagedResult<UserDto>(items, page < 1 ? 1 : page, pageSize is < 1 or > 200 ? 20 : pageSize, total);
    }

    public async Task<UserDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
            ?? throw new NotFoundException(MessageKeys.UserNotFound, id);

        return ToDto(user, user.Department?.NameAr, user.Department?.NameEn);
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            throw new ValidationException(MessageKeys.AuthFullNameRequired);
        }

        // An account is a username and a password. No email address, no invitation, no mail.
        if (!User.IsValidUsername(request.Username))
        {
            throw new ValidationException(MessageKeys.AuthUsernameInvalid);
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            throw new ValidationException(MessageKeys.AuthPasswordTooShort);
        }

        var role = ParseRole(request.Role);
        var username = User.NormalizeUsername(request.Username);

        var usernameTaken = await _db.Users.AnyAsync(u => u.Username == username, cancellationToken);
        if (usernameTaken)
        {
            throw new ConflictException(MessageKeys.AuthUsernameTaken, username);
        }

        var departmentId = await ResolveDepartmentAsync(role, request.DepartmentId, cancellationToken);

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Username = username,
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = role,
            DepartmentId = departmentId,
            Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim(),
            HireYear = request.HireYear,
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
                   ?? throw new NotFoundException(MessageKeys.UserNotFound, id);

        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            throw new ValidationException(MessageKeys.AuthFullNameRequired);
        }

        if (!User.IsValidUsername(request.Username))
        {
            throw new ValidationException(MessageKeys.AuthUsernameInvalid);
        }

        var role = ParseRole(request.Role);

        if (user.Id == _currentUser.UserId && (role != UserRole.Admin || !request.IsActive))
        {
            throw new ConflictException(MessageKeys.AuthCannotSelfDemote);
        }

        // The last active admin must stay an active admin, whoever is editing them. Without this,
        // one admin can demote or disable the only other admin and lock everybody out.
        var losingAdmin = user.Role == UserRole.Admin && user.IsActive && (role != UserRole.Admin || !request.IsActive);
        if (losingAdmin)
        {
            var otherActiveAdmins = await _db.Users.CountAsync(
                u => u.Id != id && u.Role == UserRole.Admin && u.IsActive, cancellationToken);
            if (otherActiveAdmins == 0)
            {
                throw new ConflictException(MessageKeys.AuthLastAdmin);
            }
        }

        var username = User.NormalizeUsername(request.Username);
        var usernameTaken = await _db.Users.AnyAsync(u => u.Username == username && u.Id != id, cancellationToken);
        if (usernameTaken)
        {
            throw new ConflictException(MessageKeys.AuthUsernameTaken, username);
        }

        var departmentId = await ResolveDepartmentAsync(role, request.DepartmentId, cancellationToken);

        user.FullName = request.FullName.Trim();
        user.Username = username;
        user.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        user.HireYear = request.HireYear;
        user.Role = role;
        user.DepartmentId = departmentId;
        user.IsActive = request.IsActive;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task ResetPasswordAsync(int id, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
        {
            throw new ValidationException(MessageKeys.AuthPasswordTooShort);
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
                   ?? throw new NotFoundException(MessageKeys.UserNotFound, id);

        user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        // An admin reset also signs the person out everywhere: any token they hold is now stale.
        user.SecurityStamp = Guid.NewGuid().ToString("N");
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
            throw new ValidationException(MessageKeys.AuthDepartmentRequired);
        }

        var department = await _db.Departments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == requestedDepartmentId, cancellationToken)
            ?? throw new ValidationException(MessageKeys.DepartmentNotFound, requestedDepartmentId.Value);

        if (!department.IsActive)
        {
            throw new ConflictException(MessageKeys.DepartmentInactive);
        }

        return department.Id;
    }

    private static UserRole ParseRole(string? role)
    {
        if (Enum.TryParse<UserRole>(role, ignoreCase: true, out var parsed))
        {
            return parsed;
        }

        throw new ValidationException(MessageKeys.AuthRoleInvalid);
    }

    private void EnsureAdmin()
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException(MessageKeys.UserAdminOnly);
        }
    }

    private static UserDto ToDto(
        User user,
        string? departmentNameAr,
        string? departmentNameEn,
        int complaintCount = 0,
        int openComplaintCount = 0)
    {
        var role = Messages.RoleLabels(user.Role);

        return new UserDto(
            user.Id,
            user.FullName,
            user.Username,
            user.Email,
            user.Role.ToString(),
            role.Ar,
            role.En,
            user.DepartmentId,
            departmentNameAr,
            departmentNameEn,
            user.IsActive,
            user.LastLoginAtUtc,
            user.Address,
            user.HireYear,
            complaintCount,
            openComplaintCount);
    }

    /// <summary>
    /// One person's own record: their profile plus every complaint recorded against them, newest
    /// first. This is what the administrator opens before trusting someone with a device.
    /// </summary>
    public async Task<UserProfileDto> GetProfileAsync(int id, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
            ?? throw new NotFoundException(MessageKeys.UserNotFound, id);

        var complaints = await _db.EmployeeComplaints
            .AsNoTracking()
            .Where(c => c.UserId == id)
            .OrderByDescending(c => c.ReportedAtUtc)
            .Select(c => new ComplaintDto(
                c.Id,
                c.Title,
                c.Details,
                c.ReportedAtUtc,
                c.ReportedBy == null ? null : c.ReportedBy.FullName,
                c.IsResolved,
                c.ResolvedAtUtc,
                c.Resolution))
            .ToListAsync(cancellationToken);

        var dto = ToDto(
            user,
            user.Department?.NameAr,
            user.Department?.NameEn,
            complaints.Count,
            complaints.Count(c => !c.IsResolved));

        return new UserProfileDto(dto, complaints);
    }

    public async Task<ComplaintDto> AddComplaintAsync(int userId, CreateComplaintRequest request, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
                   ?? throw new NotFoundException(MessageKeys.UserNotFound, userId);

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ValidationException(MessageKeys.ComplaintTitleRequired);
        }

        if (string.IsNullOrWhiteSpace(request.Details))
        {
            throw new ValidationException(MessageKeys.ComplaintDetailsRequired);
        }

        var complaint = new EmployeeComplaint
        {
            UserId = user.Id,
            Title = request.Title.Trim(),
            Details = request.Details.Trim(),
            ReportedAtUtc = DateTime.UtcNow,
            ReportedByUserId = _currentUser.UserId
        };

        _db.EmployeeComplaints.Add(complaint);
        await _db.SaveChangesAsync(cancellationToken);

        return new ComplaintDto(
            complaint.Id,
            complaint.Title,
            complaint.Details,
            complaint.ReportedAtUtc,
            _currentUser.Username,
            complaint.IsResolved,
            complaint.ResolvedAtUtc,
            complaint.Resolution);
    }

    public async Task<ComplaintDto> ResolveComplaintAsync(int userId, int complaintId, ResolveComplaintRequest request, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        var complaint = await _db.EmployeeComplaints
            .FirstOrDefaultAsync(c => c.Id == complaintId && c.UserId == userId, cancellationToken)
            ?? throw new NotFoundException(MessageKeys.ComplaintNotFound, complaintId);

        if (string.IsNullOrWhiteSpace(request.Resolution))
        {
            throw new ValidationException(MessageKeys.ComplaintResolutionRequired);
        }

        complaint.IsResolved = true;
        complaint.ResolvedAtUtc = DateTime.UtcNow;
        complaint.Resolution = request.Resolution.Trim();
        complaint.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        return new ComplaintDto(
            complaint.Id,
            complaint.Title,
            complaint.Details,
            complaint.ReportedAtUtc,
            null,
            complaint.IsResolved,
            complaint.ResolvedAtUtc,
            complaint.Resolution);
    }
}
