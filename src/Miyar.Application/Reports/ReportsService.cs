using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Domain.Entities;

namespace Miyar.Application.Reports;

/// <summary>
/// The year report. The overview answers "how is the lab today"; this answers "how did the year
/// go", which is what an auditor asks and what a lab head is judged on.
///
/// The rules are the overview's rules, not new ones. A device is overdue when it is not out of
/// service and its due date has passed; it is due soon inside the same window the overview uses;
/// compliance is (in service + due soon) over the whole register. Counting them any other way here
/// would give the lab two answers to one question, and the auditor would find it.
///
/// Months are the lab's months, not UTC months: a certificate signed at 00:30 in Cairo belongs to
/// that day and that month, even though it is stored as the previous evening in UTC.
/// </summary>
public class ReportsService
{
    private const int FailingDeviceThreshold = 2;

    private static readonly TimeZoneInfo LabZone = ResolveLabZone();

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public ReportsService(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<ReportDto> GetAsync(int? year, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var labNow = TimeZoneInfo.ConvertTimeFromUtc(now, LabZone);
        var chosen = year ?? labNow.Year;

        var startLocal = new DateTime(chosen, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var endLocal = startLocal.AddYears(1);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(startLocal, LabZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(endLocal, LabZone);

        var lastStartUtc = TimeZoneInfo.ConvertTimeToUtc(startLocal.AddYears(-1), LabZone);
        var lastEndUtc = startUtc;

        var visible = _db.Equipment.AsNoTracking().VisibleTo(_currentUser).Where(e => !e.IsArchived);
        var visibleIds = visible.Select(e => e.Id);

        var devices = await visible
            .Select(e => new
            {
                e.Id,
                e.Label,
                e.SerialNumber,
                e.DepartmentId,
                e.Department!.Code,
                e.Department.NameAr,
                e.Department.NameEn,
                e.NextDueAtUtc,
                e.IsOutOfService
            })
            .ToListAsync(cancellationToken);

        // Inspections of the reported year, and of the year before, in one read each. The rows are
        // projected, not loaded as entities: the report never needs the whole record.
        var yearRows = await _db.Inspections
            .AsNoTracking()
            .Where(i => visibleIds.Contains(i.EquipmentId))
            .Where(i => i.InspectedAtUtc >= startUtc && i.InspectedAtUtc < endUtc)
            .Select(i => new { i.EquipmentId, i.InspectedAtUtc, i.Passed })
            .ToListAsync(cancellationToken);

        var lastYearIssued = await _db.Inspections
            .AsNoTracking()
            .Where(i => visibleIds.Contains(i.EquipmentId))
            .Where(i => i.InspectedAtUtc >= lastStartUtc && i.InspectedAtUtc < lastEndUtc)
            .CountAsync(cancellationToken);

        var months = new List<ReportMonthDto>(12);
        for (var month = 1; month <= 12; month++)
        {
            var inMonth = yearRows
                .Where(r => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(r.InspectedAtUtc, DateTimeKind.Utc), LabZone).Month == month)
                .ToList();

            months.Add(new ReportMonthDto(
                month,
                ArabicMonth(month),
                new DateTime(chosen, month, 1).ToString("MMM"),
                inMonth.Count,
                inMonth.Count(r => r.Passed),
                inMonth.Count(r => !r.Passed)));
        }

        var issued = yearRows.Count;
        var passed = yearRows.Count(r => r.Passed);
        var failed = issued - passed;

        var dueSoonLimit = now.AddDays(Equipment.DueSoonWindowDays);

        var departments = devices
            .GroupBy(d => new { d.DepartmentId, d.Code, d.NameAr, d.NameEn })
            .OrderBy(g => g.Key.Code)
            .Select(g =>
            {
                var total = g.Count();
                var outNow = g.Count(d => d.IsOutOfService);
                var overdueNow = g.Count(d => !d.IsOutOfService && d.NextDueAtUtc != null && d.NextDueAtUtc <= now);
                var dueSoonNow = g.Count(d => !d.IsOutOfService && d.NextDueAtUtc != null && d.NextDueAtUtc > now && d.NextDueAtUtc <= dueSoonLimit);
                var compliant = total - outNow - overdueNow;
                var ids = g.Select(d => d.Id).ToHashSet();
                var deptRows = yearRows.Where(r => ids.Contains(r.EquipmentId)).ToList();

                return new ReportDepartmentDto(
                    g.Key.DepartmentId,
                    g.Key.Code,
                    g.Key.NameAr,
                    g.Key.NameEn,
                    total,
                    deptRows.Count,
                    deptRows.Count(r => !r.Passed),
                    overdueNow,
                    outNow,
                    total == 0 ? 100d : Math.Round(compliant * 100d / total, 1));
            })
            .ToList();

        var deviceById = devices.ToDictionary(d => d.Id);

        var failing = yearRows
            .Where(r => !r.Passed)
            .GroupBy(r => r.EquipmentId)
            .Select(g => new
            {
                EquipmentId = g.Key,
                Failures = g.Count(),
                Last = g.Max(r => r.InspectedAtUtc)
            })
            .Where(g => g.Failures >= FailingDeviceThreshold)
            .OrderByDescending(g => g.Failures)
            .ThenByDescending(g => g.Last)
            .Take(6)
            .Select(g =>
            {
                var device = deviceById[g.EquipmentId];
                return new ReportFailingDeviceDto(
                    device.Id,
                    device.Label,
                    device.SerialNumber,
                    device.NameAr,
                    device.NameEn,
                    g.Failures,
                    g.Last);
            })
            .ToList();

        var totalDevices = devices.Count;
        var outOfService = devices.Count(d => d.IsOutOfService);
        var overdue = devices.Count(d => !d.IsOutOfService && d.NextDueAtUtc != null && d.NextDueAtUtc <= now);
        var calibratedThisYear = yearRows.Select(r => r.EquipmentId).Distinct().Count();

        return new ReportDto(
            chosen,
            issued,
            passed,
            failed,
            lastYearIssued,
            issued == 0 ? 0d : Math.Round(passed * 100d / issued, 1),
            totalDevices,
            calibratedThisYear,
            overdue,
            outOfService,
            totalDevices == 0 ? 100d : Math.Round((totalDevices - outOfService - overdue) * 100d / totalDevices, 1),
            months,
            departments,
            failing,
            now);
    }

    private static string ArabicMonth(int month) => month switch
    {
        1 => "يناير",
        2 => "فبراير",
        3 => "مارس",
        4 => "أبريل",
        5 => "مايو",
        6 => "يونيو",
        7 => "يوليو",
        8 => "أغسطس",
        9 => "سبتمبر",
        10 => "أكتوبر",
        11 => "نوفمبر",
        _ => "ديسمبر"
    };

    private static TimeZoneInfo ResolveLabZone()
    {
        foreach (var id in new[] { "Africa/Cairo", "Egypt Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("MiyarLab", TimeSpan.FromHours(2), "Miyar lab", "Miyar lab");
    }
}
