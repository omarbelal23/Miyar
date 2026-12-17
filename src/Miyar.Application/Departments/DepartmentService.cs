using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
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

    public async Task<IReadOnlyList<DepartmentDto>> ListAsync(CancellationToken cancellationToken)
    {
        var query = _db.Departments
            .AsNoTracking()
            .VisibleTo(_currentUser);

        return await Project(query.OrderBy(d => d.Code)).ToListAsync(cancellationToken);
    }

    public async Task<DepartmentDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        var dto = await Project(_db.Departments.AsNoTracking().Where(d => d.Id == id))
            .FirstOrDefaultAsync(cancellationToken);

        if (dto is null)
        {
            throw NotFoundException.For("Department", id);
        }

        // A normal user asking for another department gets 404, not 403:
        // the system does not confirm that a department they cannot see exists.
        if (!_currentUser.IsAdmin && _currentUser.DepartmentId != id)
        {
            throw NotFoundException.For("Department", id);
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
            throw new ConflictException($"A department with code '{code}' already exists.");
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
                         ?? throw NotFoundException.For("Department", id);

        var code = request.Code.Trim().ToUpperInvariant();
        var codeTaken = await _db.Departments.AnyAsync(d => d.Code == code && d.Id != id, cancellationToken);
        if (codeTaken)
        {
            throw new ConflictException($"A department with code '{code}' already exists.");
        }

        department.NameAr = request.NameAr.Trim();
        department.NameEn = request.NameEn.Trim();
        department.Code = code;
        department.IsActive = request.IsActive;
        department.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task DeactivateAsync(int id, CancellationToken cancellationToken)
    {
        EnsureAdmin();

        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
                         ?? throw NotFoundException.For("Department", id);

        // A department that still holds devices or active staff is not deleted by accident:
        // its equipment would become invisible to everyone except Admins.
        var hasEquipment = await _db.Equipment.AnyAsync(e => e.DepartmentId == id, cancellationToken);
        if (hasEquipment)
        {
            throw new ConflictException("This department still has equipment. Move or remove the equipment first.");
        }

        var hasUsers = await _db.Users.AnyAsync(u => u.DepartmentId == id && u.IsActive, cancellationToken);
        if (hasUsers)
        {
            throw new ConflictException("This department still has active users. Move or disable them first.");
        }

        department.IsActive = false;
        department.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }

    private void EnsureAdmin()
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException("Only an administrator can manage departments.");
        }
    }

    private static void Validate(string nameAr, string nameEn, string code)
    {
        if (string.IsNullOrWhiteSpace(nameAr) || string.IsNullOrWhiteSpace(nameEn) || string.IsNullOrWhiteSpace(code))
        {
            throw new ValidationException("NameAr, NameEn and Code are required.");
        }

        if (code.Trim().Length is < 2 or > 12)
        {
            throw new ValidationException("Code must be between 2 and 12 characters.");
        }
    }

    private static IQueryable<DepartmentDto> Project(IQueryable<Department> query) =>
        query.Select(d => new DepartmentDto(
            d.Id,
            d.NameAr,
            d.NameEn,
            d.Code,
            d.IsActive,
            d.Equipment.Count,
            d.Users.Count));
}
