using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Application.Inspections;
using Miyar.Application.Localization;
using Miyar.Domain.Common;
using Miyar.Domain.Entities;
using Miyar.Domain.Enums;

namespace Miyar.Application.Dashboard;

/// <summary>
/// The overview screen. It answers four questions a lab manager asks every morning: what do I
/// have, what is about to lapse, what is already late, and what is out of service. The numbers
/// come from the same rules the rest of the app uses, so the dashboard cannot disagree with the
/// device list.
/// </summary>
public class DashboardService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public DashboardService(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<DashboardDto> GetAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var weekAhead = now.AddDays(7);
        var dueSoonLimit = now.AddDays(Equipment.DueSoonWindowDays);

        var devices = await _db.Equipment
            .AsNoTracking()
            .VisibleTo(_currentUser)
            .Select(e => new
            {
                e.Id,
                e.Label,
                e.SerialNumber,
                e.DepartmentId,
                e.NextDueAtUtc,
                e.IsOutOfService,
                DepartmentCode = e.Department!.Code,
                DepartmentNameAr = e.Department!.NameAr,
                DepartmentNameEn = e.Department!.NameEn
            })
            .ToListAsync(cancellationToken);

        var total = devices.Count;
        var outOfService = devices.Count(d => d.IsOutOfService);
        var overdue = devices.Count(d => !d.IsOutOfService && d.NextDueAtUtc is not null && d.NextDueAtUtc <= now);
        var dueSoon = devices.Count(d => !d.IsOutOfService && d.NextDueAtUtc is not null && d.NextDueAtUtc > now && d.NextDueAtUtc <= dueSoonLimit);
        var inService = total - outOfService - overdue - dueSoon;

        // Compliance: a device counts while its calibration is valid. Overdue and out-of-service
        // devices are the ones an auditor would write down.
        var compliant = inService + dueSoon;
        var complianceRate = total == 0 ? 100d : Math.Round(compliant * 100d / total, 1);

        var byDepartment = devices
            .GroupBy(d => new { d.DepartmentId, d.DepartmentCode, d.DepartmentNameAr, d.DepartmentNameEn })
            .OrderBy(g => g.Key.DepartmentCode)
            .Select(g =>
            {
                var deptTotal = g.Count();
                var deptOut = g.Count(d => d.IsOutOfService);
                var deptOverdue = g.Count(d => !d.IsOutOfService && d.NextDueAtUtc is not null && d.NextDueAtUtc <= now);
                var deptDueSoon = g.Count(d => !d.IsOutOfService && d.NextDueAtUtc is not null && d.NextDueAtUtc > now && d.NextDueAtUtc <= dueSoonLimit);
                var deptIn = deptTotal - deptOut - deptOverdue - deptDueSoon;

                return new DepartmentBreakdownDto(
                    g.Key.DepartmentId,
                    g.Key.DepartmentCode,
                    g.Key.DepartmentNameAr,
                    g.Key.DepartmentNameEn,
                    deptTotal,
                    deptIn,
                    deptDueSoon,
                    deptOverdue,
                    deptOut,
                    deptTotal == 0 ? 100d : Math.Round((deptIn + deptDueSoon) * 100d / deptTotal, 1));
            })
            .ToList();

        var dueThisWeekList = devices
            .Where(d => !d.IsOutOfService && d.NextDueAtUtc is not null && d.NextDueAtUtc <= weekAhead)
            .OrderBy(d => d.NextDueAtUtc)
            .Take(8)
            .Select(d => ToDeviceDto(d.Id, d.Label, d.SerialNumber, d.DepartmentNameAr, d.DepartmentNameEn, d.NextDueAtUtc, d.IsOutOfService, now))
            .ToList();

        var outOfServiceList = devices
            .Where(d => d.IsOutOfService)
            .OrderBy(d => d.Label)
            .Take(8)
            .Select(d => ToDeviceDto(d.Id, d.Label, d.SerialNumber, d.DepartmentNameAr, d.DepartmentNameEn, d.NextDueAtUtc, d.IsOutOfService, now))
            .ToList();

        var inspections = _db.Inspections.AsNoTracking().AsQueryable();
        if (!_currentUser.IsAdmin)
        {
            var departmentId = _currentUser.DepartmentId ?? throw new ForbiddenException(MessageKeys.AuthNoDepartment);
            inspections = inspections.Where(i => i.DepartmentId == departmentId);
        }

        var recent = await inspections
            .OrderByDescending(i => i.InspectedAtUtc)
            .Take(6)
            .Select(i => new InspectionDto(
                i.Id,
                i.EquipmentId,
                i.Equipment!.Label,
                i.Equipment!.SerialNumber,
                i.Equipment!.Range,
                i.Equipment!.Accuracy,
                i.DepartmentId,
                i.Department!.NameAr,
                i.Department!.NameEn,
                i.InspectorName,
                i.InspectedAtUtc,
                i.Passed,
                i.ValidityDays,
                i.NextDueAtUtc,
                i.Notes,
                i.CertificateNumber,
                i.DeviceWasOutOfService,
                i.Equipment!.NextDueAtUtc == i.NextDueAtUtc,
                (int)Math.Floor((i.NextDueAtUtc - now).TotalDays)))
            .ToListAsync(cancellationToken);

        // Six months of inspection activity, oldest first, so the overview can show movement
        // rather than only today's snapshot. Months with no inspections are kept as zeroes:
        // a gap in the line is information too.
        var trendStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-5);
        var trendRows = await inspections
            .Where(i => i.InspectedAtUtc >= trendStart)
            .Select(i => new { i.InspectedAtUtc, i.Passed })
            .ToListAsync(cancellationToken);

        var trend = Enumerable.Range(0, 6)
            .Select(offset =>
            {
                var month = trendStart.AddMonths(offset);
                var inMonth = trendRows.Where(r => r.InspectedAtUtc.Year == month.Year && r.InspectedAtUtc.Month == month.Month).ToList();
                var passedInMonth = inMonth.Count(r => r.Passed);
                var failedInMonth = inMonth.Count - passedInMonth;
                var passRate = inMonth.Count == 0 ? 0 : (int)Math.Round(passedInMonth * 100d / inMonth.Count);
                return new MonthlyTrendDto(month.ToString("yyyy-MM"), passedInMonth, failedInMonth, inMonth.Count, passRate);
            })
            .ToList();

        var from = now.AddDays(-30);
        var passed30 = await inspections.CountAsync(i => i.InspectedAtUtc >= from && i.Passed, cancellationToken);
        var failed30 = await inspections.CountAsync(i => i.InspectedAtUtc >= from && !i.Passed, cancellationToken);
        var thisYear = await inspections.CountAsync(i => i.InspectedAtUtc.Year == now.Year, cancellationToken);

        return new DashboardDto(
            total,
            inService,
            dueSoon,
            overdue,
            outOfService,
            complianceRate,
            dueThisWeekList.Count,
            byDepartment,
            dueThisWeekList,
            outOfServiceList,
            recent,
            new InspectionStatsDto(passed30 + failed30, passed30, failed30, thisYear),
            trend);
    }

    private static DashboardDeviceDto ToDeviceDto(
        int id,
        string label,
        string serial,
        string departmentNameAr,
        string departmentNameEn,
        DateTime? nextDue,
        bool isOutOfService,
        DateTime now)
    {
        var state = isOutOfService
            ? CalibrationState.OutOfService
            : nextDue is null
                ? CalibrationState.InService
                : nextDue <= now
                    ? CalibrationState.Overdue
                    : nextDue <= now.AddDays(Equipment.DueSoonWindowDays)
                        ? CalibrationState.DueSoon
                        : CalibrationState.InService;

        return new DashboardDeviceDto(
            id,
            label,
            serial,
            departmentNameAr,
            departmentNameEn,
            nextDue,
            nextDue is null ? null : (int)Math.Floor((nextDue.Value - now).TotalDays),
            state.ToString(),
            StateText(state, Language.Ar),
            StateText(state, Language.En),
            isOutOfService);
    }

    private static string StateText(CalibrationState state, Language language) => state switch
    {
        CalibrationState.OutOfService => Messages.Get(MessageKeys.StateOutOfService, language),
        CalibrationState.Overdue => Messages.Get(MessageKeys.StateOverdue, language),
        CalibrationState.DueSoon => Messages.Get(MessageKeys.StateDueSoon, language),
        _ => Messages.Get(MessageKeys.StateInService, language)
    };
}
