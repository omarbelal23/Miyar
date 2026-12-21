using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Application.Localization;
using Miyar.Domain.Common;
using Miyar.Domain.Entities;

namespace Miyar.Application.Departments;

/// <summary>
/// Departments are the scoping unit. An Admin manages them; a normal user can only read
/// the one department they belong to.
/// </summary>
public class DepartmentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public DepartmentService(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<DepartmentDto>> ListAsync(bool includeArchived, CancellationToken cancellationToken)
    {
        var query = _db.Departments
            .AsNoTracking()
            .VisibleTo(_currentUser);

        // Archived departments are hidden everywhere they are chosen from: the departments screen,
        // the device form and the user-assignment list all read this one list. An Admin can ask to
        // see them, which is how one is restored.
        if (!includeArchived || !_currentUser.IsAdmin)
        {
            query = query.Where(d => !d.IsArchived);
        }

        return await Project(query.OrderBy(d => d.Code)).ToListAsync(cancellationToken);
    }

    public async Task<DepartmentDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        var dto = await Project(_db.Departments.AsNoTracking().Where(d => d.Id == id))
            .FirstOrDefaultAsync(cancellationToken);

        if (dto is null)
        {
            throw new NotFoundException(MessageKeys.DepartmentNotFound, id);
        }

        // A normal user asking for another department gets 404, not 403:
        // the system does not confirm that a department they cannot see exists.
        if (!_currentUser.IsAdmin && _currentUser.DepartmentId != id)
        {
            throw new NotFoundException(MessageKeys.DepartmentNotFound, id);
        }

        return dto;
    }

    public async Task<DepartmentDto> CreateAsync(CreateDepartmentRequest request, CancellationToken cancellationToken)
    {
        EnsureAdmin();
        Validate(request.NameAr, request.NameEn, request.Code);

        var code = request.Code.Trim().ToUpperInvariant();
        var exists = await _db.Departments.AnyAsync(d => d.Code == code, cancellationToken);
        if (exists)
        {
            throw new ConflictException(MessageKeys.DepartmentCodeTaken, code);
        }

        var department = new Department
        {
            NameAr = request.NameAr.Trim(),
            NameEn = request.NameEn.Trim(),
            Code = code,
            IsActive = true
        };

        _db.Departments.Add(department);
        await _db.SaveChangesAsync(cancellationToken);

        return await GetAsync(department.Id, cancellationToken);
    }

    public async Task<DepartmentDto> UpdateAsync(int id, UpdateDepartmentRequest request, CancellationToken cancellationToken)
    {
        EnsureAdmin();
        Validate(request.NameAr, request.NameEn, request.Code);

        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
                         ?? throw new NotFoundException(MessageKeys.DepartmentNotFound, id);

        var code = request.Code.Trim().ToUpperInvariant();
        var codeTaken = await _db.Departments.AnyAsync(d => d.Code == code && d.Id != id, cancellationToken);
        if (codeTaken)
        {
            throw new ConflictException(MessageKeys.DepartmentCodeTaken, code);
        }

        department.NameAr = request.NameAr.Trim();
        department.NameEn = request.NameEn.Trim();
        department.Code = code;
        department.IsActive = request.IsActive;
        department.ReferenceStandardName = string.IsNullOrWhiteSpace(request.ReferenceStandardName)
            ? null
            : request.ReferenceStandardName.Trim();
        department.ReferenceStandardCertificate = string.IsNullOrWhiteSpace(request.ReferenceStandardCertificate)
            ? null
            : request.ReferenceStandardCertificate.Trim();
        department.ReferenceStandardDueAtUtc = request.ReferenceStandardDueAtUtc?.ToUniversalTime();
        department.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>
    /// Hides a department without losing it. Refused while it still holds devices, because those
    /// devices would vanish from every screen except an Admin's: the devices move first.
    /// </summary>
    public async Task ArchiveAsync(int id, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
                         ?? throw new NotFoundException(MessageKeys.DepartmentNotFound, id);

        var hasEquipment = await _db.Equipment.AnyAsync(e => e.DepartmentId == id, cancellationToken);
        if (hasEquipment)
        {
            throw new ConflictException(MessageKeys.DepartmentHasEquipment);
        }

        department.IsArchived = true;
        department.ArchivedAtUtc = DateTime.UtcNow;
        department.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Brings an archived department back into every list it was hidden from.</summary>
    public async Task RestoreAsync(int id, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
                         ?? throw new NotFoundException(MessageKeys.DepartmentNotFound, id);

        department.IsArchived = false;
        department.ArchivedAtUtc = null;
        department.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(int id, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
                         ?? throw new NotFoundException(MessageKeys.DepartmentNotFound, id);

        // A department that still holds devices or active staff is not deleted by accident:
        // its equipment would become invisible to everyone except Admins.
        var hasEquipment = await _db.Equipment.AnyAsync(e => e.DepartmentId == id, cancellationToken);
        if (hasEquipment)
        {
            throw new ConflictException(MessageKeys.DepartmentHasEquipment);
        }

        var hasUsers = await _db.Users.AnyAsync(u => u.DepartmentId == id && u.IsActive, cancellationToken);
        if (hasUsers)
        {
            throw new ConflictException(MessageKeys.DepartmentHasUsers);
        }

        department.IsActive = false;
        department.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }

    private void EnsureAdmin()
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException(MessageKeys.DepartmentAdminOnly);
        }
    }

    private static void Validate(string nameAr, string nameEn, string code)
    {
        if (string.IsNullOrWhiteSpace(nameAr) || string.IsNullOrWhiteSpace(nameEn) || string.IsNullOrWhiteSpace(code))
        {
            throw new ValidationException(MessageKeys.DepartmentFieldsRequired);
        }

        if (code.Trim().Length is < 2 or > 12)
        {
            throw new ValidationException(MessageKeys.DepartmentCodeLength);
        }
    }

    private static IQueryable<DepartmentDto> Project(IQueryable<Department> query) =>
        query.Select(d => new DepartmentDto(
            d.Id,
            d.NameAr,
            d.NameEn,
            d.Code,
            d.IsActive,
            d.IsArchived,
            d.ArchivedAtUtc,
            d.Equipment.Count,
            d.Users.Count,
            d.ReferenceStandardName,
            d.ReferenceStandardCertificate,
            d.ReferenceStandardDueAtUtc));
}
