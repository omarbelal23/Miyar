using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Application.Localization;
using Miyar.Domain.Common;
using Miyar.Domain.Entities;

namespace Miyar.Application.Faults;

/// <summary>
/// Faults are the other half of an inspection: a device can be reported broken between
/// calibrations, and the report stays open until someone writes what was done about it.
/// </summary>
public class FaultService
{
    private static readonly string[] Severities = { "Low", "Medium", "High" };

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public FaultService(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<FaultDto>> ListAsync(FaultQuery query, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var rows = _db.FaultReports
            .AsNoTracking()
            .Include(f => f.Equipment)
            .Include(f => f.Department)
            .AsQueryable();

        if (!_currentUser.IsAdmin)
        {
            var departmentId = _currentUser.DepartmentId ?? throw new ForbiddenException(MessageKeys.AuthNoDepartment);
            rows = rows.Where(f => f.DepartmentId == departmentId);
        }
        else if (query.DepartmentId is not null)
        {
            rows = rows.Where(f => f.DepartmentId == query.DepartmentId.Value);
        }

        if (query.EquipmentId is not null)
        {
            rows = rows.Where(f => f.EquipmentId == query.EquipmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            rows = query.Status.Trim().ToLowerInvariant() switch
            {
                "open" => rows.Where(f => !f.IsClosed),
                "closed" => rows.Where(f => f.IsClosed),
                _ => throw new ValidationException(MessageKeys.EquipmentStateInvalid)
            };
        }

        var total = await rows.CountAsync(cancellationToken);
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 200 ? 20 : query.PageSize;

        var items = await rows
            .OrderBy(f => f.IsClosed)
            .ThenByDescending(f => f.ReportedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new FaultDto(
                f.Id,
                f.EquipmentId,
                f.Equipment!.Label,
                f.Equipment!.SerialNumber,
                f.DepartmentId,
                f.Department!.NameAr,
                f.Department!.NameEn,
                f.ReportedByName,
                f.ReportedAtUtc,
                f.Description,
                f.Severity,
                f.IsClosed,
                f.ClosedAtUtc,
                f.ClosedByName,
                f.Resolution,
                (int)((f.ClosedAtUtc ?? now) - f.ReportedAtUtc).TotalDays))
            .ToListAsync(cancellationToken);

        return new PagedResult<FaultDto>(items, page, pageSize, total);
    }

    public async Task<FaultDto> CreateAsync(CreateFaultRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            throw new UnauthorizedException(MessageKeys.AuthInvalidCredentials);
        }

        var description = request.Description?.Trim();
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ValidationException(MessageKeys.FaultDescriptionRequired);
        }

        if (description.Length > 2000)
        {
            throw new ValidationException(MessageKeys.FaultDescriptionTooLong);
        }

        var severity = string.IsNullOrWhiteSpace(request.Severity) ? "Medium" : request.Severity.Trim();
        if (!Severities.Contains(severity, StringComparer.OrdinalIgnoreCase))
        {
            throw new ValidationException(MessageKeys.FaultSeverityInvalid);
        }

        var equipment = await _db.Equipment.FirstOrDefaultAsync(e => e.Id == request.EquipmentId, cancellationToken);
        if (equipment is null || !CanSee(equipment.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.EquipmentNotFound, request.EquipmentId);
        }

        var reporter = await _db.Users
            .Where(u => u.Id == _currentUser.UserId!.Value)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken) ?? _currentUser.Email ?? "—";

        var fault = new FaultReport
        {
            EquipmentId = equipment.Id,
            DepartmentId = equipment.DepartmentId,
            ReportedByUserId = _currentUser.UserId.Value,
            ReportedByName = reporter,
            ReportedAtUtc = DateTime.UtcNow,
            Description = description,
            Severity = char.ToUpperInvariant(severity[0]) + severity[1..].ToLowerInvariant()
        };

        _db.FaultReports.Add(fault);
        await _db.SaveChangesAsync(cancellationToken);

        return await GetAsync(fault.Id, cancellationToken);
    }

    public async Task<FaultDto> CloseAsync(int id, CloseFaultRequest request, CancellationToken cancellationToken)
    {
        var fault = await _db.FaultReports.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
        if (fault is null || !CanSee(fault.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.FaultNotFound, id);
        }

        if (fault.IsClosed)
        {
            throw new ConflictException(MessageKeys.FaultAlreadyClosed, id);
        }

        var resolution = request.Resolution?.Trim();
        if (resolution is { Length: > 2000 })
        {
            throw new ValidationException(MessageKeys.FaultResolutionTooLong);
        }

        var closer = await _db.Users
            .Where(u => u.Id == _currentUser.UserId!.Value)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken) ?? _currentUser.Email ?? "—";

        fault.IsClosed = true;
        fault.ClosedAtUtc = DateTime.UtcNow;
        fault.ClosedByUserId = _currentUser.UserId;
        fault.ClosedByName = closer;
        fault.Resolution = string.IsNullOrWhiteSpace(resolution) ? null : resolution;

        await _db.SaveChangesAsync(cancellationToken);
        return await GetAsync(fault.Id, cancellationToken);
    }

    public async Task<FaultDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var fault = await _db.FaultReports
            .AsNoTracking()
            .Include(f => f.Equipment)
            .Include(f => f.Department)
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

        if (fault is null || !CanSee(fault.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.FaultNotFound, id);
        }

        return new FaultDto(
            fault.Id,
            fault.EquipmentId,
            fault.Equipment!.Label,
            fault.Equipment!.SerialNumber,
            fault.DepartmentId,
            fault.Department!.NameAr,
            fault.Department!.NameEn,
            fault.ReportedByName,
            fault.ReportedAtUtc,
            fault.Description,
            fault.Severity,
            fault.IsClosed,
            fault.ClosedAtUtc,
            fault.ClosedByName,
            fault.Resolution,
            (int)((fault.ClosedAtUtc ?? now) - fault.ReportedAtUtc).TotalDays);
    }

    private bool CanSee(int departmentId) =>
        _currentUser.IsAdmin || _currentUser.DepartmentId == departmentId;
}
