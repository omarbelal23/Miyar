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
        // The lab's day, not UTC's: the report already counts in lab time, and two answers to
        // "is this device overdue" is what the auditor finds first.
        var utcNow = DateTime.UtcNow;
        var labNow = LabClock.Local(utcNow);
        var now = LabClock.StartOfTodayUtc(utcNow);
        // The attention list uses the same window as the queue. A card that says nothing needs
        // action while the queue lists sixty-two devices is two answers to one question.
        var weekAhead = now.AddDays(Equipment.DueSoonWindowDays);
        var dueSoonLimit = now.AddDays(Equipment.DueSoonWindowDays);

        // Counted in the database, not by loading every device and counting in memory: the
        // register grows and the overview is the first screen anyone opens.
        var visibleDevices = _db.Equipment.AsNoTracking().VisibleTo(_currentUser).Where(e => !e.IsArchived);

        var total = await visibleDevices.CountAsync(cancellationToken);
        var outOfService = await visibleDevices.CountAsync(e => e.IsOutOfService, cancellationToken);

        // A device the system has never seen a calibration for. Its due date came from the register's
        // plan sheet, so it is not "in service" and it is not "overdue" either - nothing about it has
        // been established here yet. Counted separately so the validity figure is about devices that
        // actually hold a record.
        var notRecorded = await visibleDevices.CountAsync(
            e => !e.IsOutOfService && e.LastCalibratedAtUtc == null, cancellationToken);
        var recorded = visibleDevices.Where(e => e.LastCalibratedAtUtc != null);

        // The same rule the queue uses, and for the same reason: the register's plan gives a device
        // a due date, and a device that has never been calibrated is exactly the one whose date
        // matters. Counting only devices that already hold a record reported zero due and zero
        // late in a lab where nothing has been calibrated at all.
        var overdue = await visibleDevices.CountAsync(
            // Due today is due, not late: overdue starts the day after the due date, on the lab's
            // calendar, which is the same line the report draws.
            e => !e.IsOutOfService && e.NextDueAtUtc != null && e.NextDueAtUtc < now, cancellationToken);
        var dueSoon = await visibleDevices.CountAsync(
            e => !e.IsOutOfService && e.NextDueAtUtc != null && e.NextDueAtUtc > now && e.NextDueAtUtc <= dueSoonLimit,
            cancellationToken);
        // In service is what is left once the three stated states are taken out, so the four figures
        // on the page always add up to the register. "Never calibrated" is counted on its own as a
        // fact about the record, and it overlaps these: a device with no record can still be due.
        var inService = total - outOfService - overdue - dueSoon;

        // Compliance: a device counts while its calibration is valid, over the devices that hold a
        // record. A register imported from a plan sheet is not 100% compliant because nothing has
        // been calibrated yet; it is a register with almost nothing recorded, which is a different
        // sentence and a true one.
        var recordedTotal = total - notRecorded;
        var recordedInService = await recorded.CountAsync(
            e => !e.IsOutOfService && (e.NextDueAtUtc == null || e.NextDueAtUtc > dueSoonLimit), cancellationToken);
        var complianceRate = recordedTotal <= 0 ? 100d : Math.Round(recordedInService * 100d / recordedTotal, 1);

        var departmentRows = await visibleDevices
            .GroupBy(e => new { e.DepartmentId, e.Department!.Code, e.Department!.NameAr, e.Department!.NameEn })
            .Select(g => new
            {
                g.Key.DepartmentId,
                g.Key.Code,
                g.Key.NameAr,
                g.Key.NameEn,
                Total = g.Count(),
                Out = g.Count(d => d.IsOutOfService),
                NotRecorded = g.Count(d => !d.IsOutOfService && d.LastCalibratedAtUtc == null),
                Planned = g.Count(d => d.NextDueAtUtc != null),
                // Same rule as the queue: a due date the plan set is a due date whether or not a
                // calibration was ever recorded against the device.
                Overdue = g.Count(d => !d.IsOutOfService && d.NextDueAtUtc != null && d.NextDueAtUtc < now),
                DueSoon = g.Count(d => !d.IsOutOfService && d.NextDueAtUtc != null && d.NextDueAtUtc > now && d.NextDueAtUtc <= dueSoonLimit)
            })
            .OrderBy(g => g.Code)
            .ToListAsync(cancellationToken);

        var byDepartment = departmentRows
            .Select(g =>
            {
                var deptIn = g.Total - g.Out - g.NotRecorded - g.Overdue - g.DueSoon;
                var deptRecorded = g.Total - g.NotRecorded;
                return new DepartmentBreakdownDto(
                    g.DepartmentId,
                    g.Code,
                    g.NameAr,
                    g.NameEn,
                    g.Total,
                    deptIn,
                    g.DueSoon,
                    g.Overdue,
                    g.Out,
                    deptRecorded <= 0 ? null : Math.Round((deptIn + g.DueSoon) * 100d / deptRecorded, 1),
                    g.NotRecorded,
                    g.Planned);
            })
            .ToList();

        var dueThisWeekList = (await visibleDevices
                .Where(e => !e.IsOutOfService && e.NextDueAtUtc != null && e.NextDueAtUtc <= weekAhead)
                .OrderBy(e => e.NextDueAtUtc)
                .Take(8)
                .Select(e => new
                {
                    e.Id,
                    e.Label,
                    e.SerialNumber,
                    e.DepartmentId,
                    e.Department!.NameAr,
                    e.Department!.NameEn,
                    e.NextDueAtUtc,
                    e.IsOutOfService
                })
                .ToListAsync(cancellationToken))
            .Select(d => ToDeviceDto(d.Id, d.Label, d.SerialNumber, d.NameAr, d.NameEn, d.NextDueAtUtc, d.IsOutOfService, now))
            .ToList();

        var outOfServiceList = (await visibleDevices
                .Where(e => e.IsOutOfService)
                .OrderBy(e => e.Label)
                .Take(8)
                .Select(e => new
                {
                    e.Id,
                    e.Label,
                    e.SerialNumber,
                    e.DepartmentId,
                    e.Department!.NameAr,
                    e.Department!.NameEn,
                    e.NextDueAtUtc,
                    e.IsOutOfService
                })
                .ToListAsync(cancellationToken))
            .Select(d => ToDeviceDto(d.Id, d.Label, d.SerialNumber, d.NameAr, d.NameEn, d.NextDueAtUtc, d.IsOutOfService, now))
            .ToList();

        // A cancelled certificate is not activity: the figures count what the lab actually issued.
        var inspections = _db.Inspections.AsNoTracking().Where(i => i.VoidedAtUtc == null).AsQueryable();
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
        var trendStart = new DateTime(labNow.Year, labNow.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-5);
        var trendRows = await inspections
            .Where(i => i.InspectedAtUtc >= trendStart)
            .GroupBy(i => new { i.InspectedAtUtc.Year, i.InspectedAtUtc.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Total = g.Count(),
                Passed = g.Count(i => i.Passed)
            })
            .ToListAsync(cancellationToken);

        var trend = Enumerable.Range(0, 6)
            .Select(offset =>
            {
                var month = trendStart.AddMonths(offset);
                var row = trendRows.FirstOrDefault(r => r.Year == month.Year && r.Month == month.Month);
                var totalInMonth = row?.Total ?? 0;
                var passedInMonth = row?.Passed ?? 0;
                var failedInMonth = totalInMonth - passedInMonth;
                var passRate = totalInMonth == 0 ? 0 : (int)Math.Round(passedInMonth * 100d / totalInMonth);
                return new MonthlyTrendDto(month.ToString("yyyy-MM"), passedInMonth, failedInMonth, totalInMonth, passRate);
            })
            .ToList();

        // ---- الحصر، الخطة، اللي حصل ----
        // The plan is the due dates the register holds; the execution is the calibrations recorded
        // against them. The plan year is the year those due dates fall in, not today's year: a lab
        // working through a 2027 plan in December 2026 is planning next year, not this one.
        var plannedDevices = visibleDevices.Where(e => e.NextDueAtUtc != null);
        var planYear = await plannedDevices
            .Select(e => e.NextDueAtUtc!.Value.Year)
            .OrderByDescending(year => year)
            .FirstOrDefaultAsync(cancellationToken);
        var planLoaded = planYear != 0;

        var planStart = new DateTime(planYear == 0 ? labNow.Year : planYear, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var planEnd = planStart.AddYears(1);

        var plannedTotal = planLoaded
            ? await plannedDevices.CountAsync(e => e.NextDueAtUtc >= planStart && e.NextDueAtUtc < planEnd, cancellationToken)
            : 0;

        var plannedRows = planLoaded
            ? await plannedDevices
                .Where(e => e.NextDueAtUtc >= planStart && e.NextDueAtUtc < planEnd)
                .GroupBy(e => e.NextDueAtUtc!.Value.Month)
                .Select(g => new { Month = g.Key, Total = g.Count() })
                .ToListAsync(cancellationToken)
            : new List<dynamic>().Select(_ => new { Month = 0, Total = 0 }).ToList();

        var executedRows = await inspections
            .Where(i => i.InspectedAtUtc >= planStart && i.InspectedAtUtc < planEnd)
            .GroupBy(i => i.InspectedAtUtc.Month)
            .Select(g => new { Month = g.Key, Total = g.Count() })
            .ToListAsync(cancellationToken);

        var executedTotal = executedRows.Sum(r => r.Total);

        var planByMonth = Enumerable.Range(1, 12)
            .Select(month => new PlanMonthDto(
                month,
                plannedRows.Where(r => r.Month == month).Sum(r => r.Total),
                executedRows.Where(r => r.Month == month).Sum(r => r.Total)))
            .ToList();

        // What each department has actually executed inside the plan year, so its line can say
        // "تم 0 من 354" instead of a health figure about the one device that holds a record.
        if (planLoaded)
        {
            var executedByDepartment = await inspections
                .Where(i => i.InspectedAtUtc >= planStart && i.InspectedAtUtc < planEnd)
                .GroupBy(i => i.DepartmentId)
                .Select(g => new { DepartmentId = g.Key, Total = g.Count() })
                .ToListAsync(cancellationToken);

            var executedLookup = executedByDepartment.ToDictionary(r => r.DepartmentId, r => r.Total);

            byDepartment = byDepartment
                .Select(d => d with
                {
                    ExecutedInPlanYear = executedLookup.TryGetValue(d.DepartmentId, out var done) ? done : 0
                })
                .ToList();
        }

        // The lab's paperwork, measured: how many of the device's own fields the register holds.
        // These are the columns the old system's البيانات الأساسية screen carries and the ones the
        // imported sheet leaves blank, so the figure tells him how much of his own paperwork is
        // still missing from the system - and it can rise without anyone calibrating anything.
        var recordRows = await visibleDevices
            .Select(e => new
            {
                e.DeviceCode,
                e.ClassificationCode,
                e.CentreCode,
                e.ResponsibleName,
                e.ResponsibleRegisterNumber,
                e.ModelType,
                e.SerialNumber,
                e.PurchaseDate,
                e.ServiceStartDate,
                e.LastReportDate,
                e.SupplierName,
                e.ItemName
            })
            .ToListAsync(cancellationToken);

        const int recordFieldsPerDevice = 12;

        var recordFilled = recordRows.Sum(row =>
            Filled(row.DeviceCode) + Filled(row.ClassificationCode) + Filled(row.CentreCode)
            + Filled(row.ResponsibleName) + Filled(row.ResponsibleRegisterNumber) + Filled(row.ModelType)
            + Filled(row.SerialNumber) + Filled(row.PurchaseDate) + Filled(row.ServiceStartDate)
            + Filled(row.LastReportDate) + Filled(row.SupplierName) + Filled(row.ItemName));

        var recordPossible = recordRows.Count * recordFieldsPerDevice;

        var byType = await visibleDevices
            .GroupBy(e => e.DeviceType)
            .Select(g => new DeviceTypeCountDto(g.Key ?? "", g.Count()))
            .ToListAsync(cancellationToken);

        byType = byType.OrderByDescending(t => t.Total).ThenBy(t => t.DeviceType).ToList();

        var from = utcNow.AddDays(-30);
        var passed30 = await inspections.CountAsync(i => i.InspectedAtUtc >= from && i.Passed, cancellationToken);
        var failed30 = await inspections.CountAsync(i => i.InspectedAtUtc >= from && !i.Passed, cancellationToken);
        var thisYear = await inspections.CountAsync(i => i.InspectedAtUtc.Year == labNow.Year, cancellationToken);

        return new DashboardDto(
            total,
            inService,
            dueSoon,
            overdue,
            outOfService,
            complianceRate,
            notRecorded,
            recordedTotal,
            dueThisWeekList.Count,
            byDepartment,
            dueThisWeekList,
            outOfServiceList,
            recent,
            new InspectionStatsDto(passed30 + failed30, passed30, failed30, thisYear),
            trend,
            planYear,
            plannedTotal,
            executedTotal,
            Equipment.DueSoonWindowDays,
            planByMonth,
            byType,
            recordFieldsPerDevice,
            recordFilled,
            recordPossible,
            recordPossible == 0 ? null : Math.Round(recordFilled * 100d / recordPossible, 1),
            planLoaded);
    }

    /// <summary>One field of the device's own record: filled or not. No half measures.</summary>
    private static int Filled(string? value) => string.IsNullOrWhiteSpace(value) ? 0 : 1;

    private static int Filled(DateTime? value) => value is null ? 0 : 1;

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
                : nextDue < now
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
        CalibrationState.NotRecorded => Messages.Get(MessageKeys.StateNotRecorded, language),
        _ => Messages.Get(MessageKeys.StateInService, language)
    };
}
