using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Localization;
using Miyar.Domain.Common;
using Miyar.Domain.Entities;

namespace Miyar.Application.Standards;

/// <summary>
/// The lab's reference standards, kept as records rather than as nine text boxes on a department.
/// A standard carries its own certificate, the organisation that calibrated it and its validity,
/// because that is the link an assessor follows. Nothing here is filled in on someone's behalf:
/// a field left blank stays blank and the certificate prints "— (يُستكمل)".
/// </summary>
public class ReferenceStandardService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public ReferenceStandardService(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<ReferenceStandardDto>> ListAsync(CancellationToken cancellationToken)
    {
        RequireAuthenticated();

        var rows = await _db.ReferenceStandards
            .AsNoTracking()
            .OrderBy(s => s.IsArchived)
            .ThenBy(s => s.Name)
            .Select(s => new { s.Id, s.Name, s.Description, s.ModelType, s.SerialNumber, s.Range, s.Resolution,
                s.Uncertainty, s.UncertaintyUnit, s.CertificateNumber, s.CertificateIssuedAtUtc, s.CertificateDueAtUtc,
                s.CalibratedBy, s.CalibratorAccreditation, s.EquipmentId, s.DepartmentId,
                DepartmentNameAr = s.Department != null ? s.Department.NameAr : null, s.IsArchived })
            .ToListAsync(cancellationToken);

        return rows.Select(r => new ReferenceStandardDto(r.Id, r.Name, r.Description, r.ModelType, r.SerialNumber,
            r.Range, r.Resolution, r.Uncertainty, r.UncertaintyUnit, r.CertificateNumber, r.CertificateIssuedAtUtc,
            r.CertificateDueAtUtc, r.CalibratedBy, r.CalibratorAccreditation, r.EquipmentId, r.DepartmentId,
            r.DepartmentNameAr, r.IsArchived)).ToList();
    }

    public async Task<ReferenceStandardDto> CreateAsync(SaveReferenceStandardRequest request, CancellationToken cancellationToken)
    {
        RequireAdmin();

        var standard = new ReferenceStandard();
        Apply(standard, request);

        _db.ReferenceStandards.Add(standard);
        await _db.SaveChangesAsync(cancellationToken);

        return (await ListAsync(cancellationToken)).First(s => s.Id == standard.Id);
    }

    public async Task<ReferenceStandardDto> UpdateAsync(int id, SaveReferenceStandardRequest request, CancellationToken cancellationToken)
    {
        RequireAdmin();

        var standard = await _db.ReferenceStandards.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
                       ?? throw new NotFoundException(MessageKeys.EquipmentNotFound, id);

        Apply(standard, request);
        await _db.SaveChangesAsync(cancellationToken);

        return (await ListAsync(cancellationToken)).First(s => s.Id == id);
    }

    /// <summary>Points a department at a standard record. Null unlinks it and leaves the typed text alone.</summary>
    public async Task LinkDepartmentAsync(int departmentId, int? standardId, CancellationToken cancellationToken)
    {
        RequireAdmin();

        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == departmentId, cancellationToken)
                         ?? throw new NotFoundException(MessageKeys.DepartmentNotFound, departmentId);

        if (standardId is not null
            && !await _db.ReferenceStandards.AnyAsync(s => s.Id == standardId && !s.IsArchived, cancellationToken))
        {
            throw new NotFoundException(MessageKeys.EquipmentNotFound, standardId.Value);
        }

        department.ReferenceStandardId = standardId;
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static void Apply(ReferenceStandard standard, SaveReferenceStandardRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ValidationException(MessageKeys.StandardNameRequired);
        }

        standard.Name = request.Name.Trim();
        standard.Description = Trim(request.Description);
        standard.ModelType = Trim(request.ModelType);
        standard.SerialNumber = Trim(request.SerialNumber);
        standard.Range = Trim(request.Range);
        standard.Resolution = Trim(request.Resolution);
        standard.Uncertainty = request.Uncertainty;
        standard.UncertaintyUnit = Trim(request.UncertaintyUnit);
        standard.CertificateNumber = Trim(request.CertificateNumber);
        standard.CertificateIssuedAtUtc = request.CertificateIssuedAtUtc?.ToUniversalTime();
        standard.CertificateDueAtUtc = request.CertificateDueAtUtc?.ToUniversalTime();
        standard.CalibratedBy = Trim(request.CalibratedBy);
        standard.CalibratorAccreditation = Trim(request.CalibratorAccreditation);
        standard.EquipmentId = request.EquipmentId;
        standard.DepartmentId = request.DepartmentId;
    }

    private static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private void RequireAuthenticated()
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedException(MessageKeys.AuthInvalidCredentials);
        }
    }

    private void RequireAdmin()
    {
        RequireAuthenticated();
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException(MessageKeys.UserAdminOnly);
        }
    }
}
