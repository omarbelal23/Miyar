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
/// compliance is (in service + due soon) over the devices that hold a calibration record - a device
/// with no record is neither compliant nor overdue. Counting them any other way here would give the
/// lab two answers to one question, and the auditor would find it.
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

    /// <summary>
    /// The years the paper can be printed for, and the year it should open on.
    ///
    /// The years come from the register's own due dates (plus any year that already holds a
    /// certificate, plus this year), because a screen offering "now and the two before it" offered
    /// three years that hold nothing - every device in this register is due in 2027, so the sheet
    /// came out blank for a month that has devices. The default is the newest year the register is
    /// actually due in, so the first sheet printed is one with something on it.
    /// </summary>
    public async Task<PaperYearsDto> PaperYearsAsync(CancellationToken cancellationToken)
    {
        var dueYears = await _db.Equipment
            .AsNoTracking()
            .Where(e => !e.IsArchived)
            .Select(e => e.DueYear ?? (e.NextDueAtUtc != null ? e.NextDueAtUtc.Value.Year : (int?)null))
            .Where(y => y != null)
            .Select(y => y!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

        var issuedYears = await _db.Inspections
            .AsNoTracking()
            .Where(i => i.VoidedAtUtc == null)
            .Select(i => i.InspectedAtUtc.Year)
            .Distinct()
            .ToListAsync(cancellationToken);

        var thisYear = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, LabZone).Year;
        var years = dueYears.Concat(issuedYears).Append(thisYear).Distinct().OrderByDescending(y => y).ToList();
        var defaultYear = dueYears.Count > 0 ? dueYears.Max() : thisYear;

        return new PaperYearsDto(years, defaultYear);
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

        // The reported year as a window, so "planned" means the plan makes the device due inside
        // the year the page is about, not "at some point".
        var yearStart = startUtc;
        var yearEnd = endUtc;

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
                e.LastCalibratedAtUtc,
                e.IsOutOfService
            })
            .ToListAsync(cancellationToken);

        // Inspections of the reported year, and of the year before, in one read each. The rows are
        // projected, not loaded as entities: the report never needs the whole record.
        var yearRows = await _db.Inspections
            .AsNoTracking()
            .Where(i => i.VoidedAtUtc == null)
            .Where(i => visibleIds.Contains(i.EquipmentId))
            .Where(i => i.InspectedAtUtc >= startUtc && i.InspectedAtUtc < endUtc)
            .Select(i => new { i.EquipmentId, i.InspectedAtUtc, i.Passed })
            .ToListAsync(cancellationToken);

        var lastYearIssued = await _db.Inspections
            .AsNoTracking()
            .Where(i => i.VoidedAtUtc == null)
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
                // The overview's rule, exactly: a device with no calibration record is neither
                // compliant nor overdue, and it is not in the denominator of the compliance figure.
                var notRecordedNow = g.Count(d => !d.IsOutOfService && d.LastCalibratedAtUtc == null);
                // The queue's rule, not a second one: a due date the plan set counts whether or not
                // a calibration was ever recorded against the device.
                var overdueNow = g.Count(d => !d.IsOutOfService && d.NextDueAtUtc != null && d.NextDueAtUtc <= now);
                var dueSoonNow = g.Count(d => !d.IsOutOfService && d.NextDueAtUtc != null && d.NextDueAtUtc > now && d.NextDueAtUtc <= dueSoonLimit);
                var recordedTotal = total - notRecordedNow;
                var recordedOverdue = g.Count(d => !d.IsOutOfService && d.LastCalibratedAtUtc != null && d.NextDueAtUtc != null && d.NextDueAtUtc <= now);
                var compliant = recordedTotal - recordedOverdue;
                var ids = g.Select(d => d.Id).ToHashSet();
                var deptRows = yearRows.Where(r => ids.Contains(r.EquipmentId)).ToList();
                // The plan for the reported year, per department, and what of it was done.
                var deptPlanned = g.Count(d => d.NextDueAtUtc >= yearStart && d.NextDueAtUtc < yearEnd);
                var deptExecuted = deptRows.Count;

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
                    deptPlanned,
                    deptExecuted,
                    deptPlanned <= 0 ? null : Math.Round(deptExecuted * 100d / deptPlanned, 1));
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

        var plannedThisYear = devices.Count(d => d.NextDueAtUtc >= yearStart && d.NextDueAtUtc < yearEnd);
        var totalDevices = devices.Count;
        var outOfService = devices.Count(d => d.IsOutOfService);
        var notRecorded = devices.Count(d => !d.IsOutOfService && d.LastCalibratedAtUtc == null);
        // The queue's rule again: overdue is about the plan's date, not about whether a record exists.
        var overdue = devices.Count(d => !d.IsOutOfService && d.NextDueAtUtc != null && d.NextDueAtUtc <= now);
        // Of the devices that hold a record, how many have lapsed: the numerator the compliance
        // figure is about. Devices with no record are outside that denominator on purpose.
        var recordedOverdueTotal = devices.Count(d => !d.IsOutOfService && d.LastCalibratedAtUtc != null && d.NextDueAtUtc != null && d.NextDueAtUtc <= now);
        var recordedDevices = totalDevices - notRecorded;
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
            plannedThisYear,
            issued,
            plannedThisYear <= 0 ? null : Math.Round(issued * 100d / plannedThisYear, 1),
            months,
            departments,
            failing,
            now);
    }


    /// <summary>
    /// One period, asked both ways: what was done, and what was due. Used for "this month",
    /// "next month", a quarter, or any range the lab head picks.
    /// </summary>
    public async Task<PeriodReportDto> GetPeriodAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        if (to < from)
        {
            (from, to) = (to, from);
        }

        // The range is in the lab's calendar: the first day from 00:00 to the day after the last.
        var startLocal = from.ToDateTime(TimeOnly.MinValue);
        var endLocal = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(startLocal, LabZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(endLocal, LabZone);
        var now = DateTime.UtcNow;

        var visible = _db.Equipment.AsNoTracking().VisibleTo(_currentUser).Where(e => !e.IsArchived);
        var visibleIds = visible.Select(e => e.Id);

        var devices = await visible
            .Select(e => new
            {
                e.Id,
                e.Label,
                e.SerialNumber,
                e.NextDueAtUtc,
                e.IntervalMonths,
                e.CalibrationIntervalDays,
                e.IsOutOfService,
                DepartmentNameAr = e.Department!.NameAr,
                DepartmentNameEn = e.Department!.NameEn
            })
            .ToListAsync(cancellationToken);

        var done = await _db.Inspections
            .AsNoTracking()
            .Where(i => i.VoidedAtUtc == null)
            .Where(i => visibleIds.Contains(i.EquipmentId))
            .Where(i => i.InspectedAtUtc >= startUtc && i.InspectedAtUtc < endUtc)
            .Select(i => new
            {
                i.EquipmentId,
                i.Passed,
                i.InspectorName,
                i.CertificateNumber,
                i.InspectedAtUtc,
                Label = i.Equipment!.Label,
                Serial = i.Equipment.SerialNumber,
                DepartmentNameAr = i.Department!.NameAr,
                DepartmentNameEn = i.Department.NameEn
            })
            .ToListAsync(cancellationToken);

        var doneIds = done.Select(d => d.EquipmentId).ToHashSet();

        var inspectors = done
            .GroupBy(d => string.IsNullOrWhiteSpace(d.InspectorName) ? "—" : d.InspectorName)
            .Select(g => new PeriodInspectorDto(g.Key, g.Count(), g.Count(d => d.Passed), g.Count(d => !d.Passed)))
            .OrderByDescending(g => g.Done)
            .ToList();

        var missed = new List<PeriodDueDeviceDto>();
        var carried = new List<PeriodDueDeviceDto>();
        var dueCount = 0;
        var dueDone = 0;

        foreach (var device in devices)
        {
            if (device.IsOutOfService)
            {
                // An out-of-service device cannot be calibrated until it is repaired; listing it as
                // missed work every month would be noise, and the overview already carries it.
                continue;
            }

            var dueDates = DueDatesIn(device.NextDueAtUtc, IntervalDays(device.IntervalMonths, device.CalibrationIntervalDays), device.IntervalMonths, startUtc, endUtc, now);

            if (dueDates.Count > 0)
            {
                dueCount += dueDates.Count;

                if (doneIds.Contains(device.Id))
                {
                    dueDone += dueDates.Count;
                }
                else
                {
                    missed.Add(new PeriodDueDeviceDto(
                        device.Id,
                        device.Label,
                        device.SerialNumber,
                        device.DepartmentNameAr,
                        device.DepartmentNameEn,
                        dueDates[0]));
                }

                continue;
            }

            // Not due inside the period, but already late when it began: carried over, stated
            // separately so it is neither hidden nor counted twice.
            if (device.NextDueAtUtc is { } next && next < startUtc && !doneIds.Contains(device.Id))
            {
                carried.Add(new PeriodDueDeviceDto(
                    device.Id,
                    device.Label,
                    device.SerialNumber,
                    device.DepartmentNameAr,
                    device.DepartmentNameEn,
                    next));
            }
        }

        var doneRows = done
            .OrderByDescending(d => d.InspectedAtUtc)
            .Take(2000)
            .Select(d => new PeriodDoneRowDto(
                d.EquipmentId,
                d.CertificateNumber,
                d.Label,
                d.Serial,
                d.DepartmentNameAr,
                d.DepartmentNameEn,
                d.Passed,
                string.IsNullOrWhiteSpace(d.InspectorName) ? "—" : d.InspectorName,
                d.InspectedAtUtc))
            .ToList();

        // How many pages the printed sheet will be, said before he prints rather than at the
        // printer. The summary page carries up to thirty rows of either list; anything beyond
        // that needs another page. Counted from the rows the file will actually contain, so the
        // figure is not a guess in the ordinary case (a month with a handful of certificates).
        const int rowsPerPage = 30;
        var extraDone = Math.Max(0, (int)Math.Ceiling((doneRows.Count - rowsPerPage) / (double)rowsPerPage));
        var extraMissed = Math.Max(0, (int)Math.Ceiling((missed.Count - rowsPerPage) / (double)rowsPerPage));
        var pdfPages = 1 + extraDone + extraMissed;

        return new PeriodReportDto(
            startLocal,
            endLocal.AddDays(-1),
            done.Count,
            done.Count(d => d.Passed),
            done.Count(d => !d.Passed),
            doneIds.Count,
            inspectors,
            dueCount,
            dueDone,
            missed.Count,
            carried.Count,
            missed.OrderBy(m => m.DueAtUtc).Take(20).ToList(),
            carried.OrderBy(m => m.DueAtUtc).Take(20).ToList(),
            doneRows,
            pdfPages,
            now);
    }

    /// <summary>
    /// The device's own cycle in days. The certificate writes its next due date as the calibration
    /// plus the device's interval in days (360 in this register), so walking a due date back has to
    /// use those days too. Using the register's "12 months" instead walks back a calendar year, and
    /// a device due on 31 January comes out as due on 31 January the year before rather than on the
    /// fifth of February, which is the date its own cycle produces.
    /// </summary>
    private static int IntervalDays(int? intervalMonths, int calibrationIntervalDays) =>
        calibrationIntervalDays > 0
            ? calibrationIntervalDays
            : Math.Max(1, (int)Math.Round((intervalMonths ?? 12) * 30.44d));

    /// <summary>
    /// The due dates a device had inside the period. Its current due date counts when it falls in
    /// the period; when the period is already behind us and a later calibration has moved the due
    /// date on, the due date that was current then is recovered by walking back by the device's
    /// own interval. No invented dates: only dates the device's own cycle produces.
    /// </summary>
    private static List<DateTime> DueDatesIn(DateTime? nextDue, int intervalDays, int? intervalMonths, DateTime startUtc, DateTime endUtc, DateTime now)
    {
        var dates = new List<DateTime>();

        if (nextDue is not { } due)
        {
            return dates;
        }

        // Walking back by the device's own interval. Where the register states months, the step is
        // months too: stepping a 12-month cycle by 360 days walks the due date backwards off its own
        // day of the month, and the further back the period goes the further it drifts.
        DateTime Step(DateTime value) => intervalMonths is > 0
            ? value.AddMonths(-intervalMonths.Value)
            : value.AddDays(-Math.Clamp(intervalDays, 1, 3650));

        var cursor = due;
        var guard = 0;

        while (cursor >= endUtc && guard++ < 400)
        {
            cursor = Step(cursor);
        }

        while (cursor >= startUtc && guard++ < 400)
        {
            if (cursor < endUtc)
            {
                dates.Add(cursor);
            }

            cursor = Step(cursor);
        }

        return dates;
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
