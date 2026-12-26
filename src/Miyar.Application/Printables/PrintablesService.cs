using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Localization;
using Miyar.Domain.Common;
using Miyar.Domain.Enums;

namespace Miyar.Application.Printables;

/// <summary>
/// Builds the two printables from the live register. The order is the register's own order
/// (device code, then label) so a printed page and the workbook a lab already keeps agree.
/// </summary>
public class PrintablesService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly ILabFormPdf _pdf;

    public PrintablesService(IApplicationDbContext db, ICurrentUser currentUser, ILabFormPdf pdf)
    {
        _db = db;
        _currentUser = currentUser;
        _pdf = pdf;
    }

    public async Task<PrintableDocument> RegisterAsync(
        DateTime? issueDate,
        int? year,
        int? month,
        CancellationToken cancellationToken)
    {
        RequireAdmin();

        var issue = issueDate ?? DateTime.UtcNow;
        var all = await LoadAsync(cancellationToken);
        var (devices, label) = Scope(all, year, month);
        // The register carries devices from every lab (HD/P, CW/P, EX/P ...). A header naming one
        // lab over another lab's devices is a contradiction the reader has to resolve, so it names
        // the administration, exactly as the annual plan does.
        var context = new PrintableFormContext(
            issue,
            "الإدارة العامة للمعامل",
            year ?? issue.Year,
            PeriodLabel: label);

        var bytes = _pdf.Register(devices, context);
        var stamp = year is null ? "all" : month is null ? $"{year}" : $"{year}-{month:00}";
        return new PrintableDocument(bytes, $"miyar-register-{stamp}.pdf", "application/pdf");
    }

    /// <summary>
    /// How many devices a register or plan for this period would carry. The screen asks before it
    /// offers the sheet, so a period that holds nothing says so instead of printing a blank page.
    /// </summary>
    public async Task<int> CountAsync(int? year, int? month, CancellationToken cancellationToken)
    {
        RequireAdmin();

        var all = await LoadAsync(cancellationToken);
        var (scoped, _) = Scope(all, year, month);
        return scoped.Count;
    }

    public async Task<PrintableDocument> AnnualPlanAsync(
        int? year,
        int? month,
        DateTime? issueDate,
        CancellationToken cancellationToken)
    {
        RequireAdmin();

        var planYear = year ?? DateTime.UtcNow.Year;
        var all = await LoadAsync(cancellationToken, planYear);
        var (scoped, label) = Scope(all, planYear, month);
        var devices = scoped.Select((device, index) => device with { No = index + 1 }).ToList();
        // The sheet carries every device in the lab, so its header names the administration and no
        // single lab: a header that said "pressure lab" over electrical devices is a contradiction
        // the reader has to resolve.
        var context = new PrintableFormContext(
            issueDate ?? DateTime.UtcNow,
            "الإدارة العامة للمعامل",
            planYear,
            PeriodLabel: label);

        var bytes = _pdf.AnnualPlan(devices, context);
        var stamp = month is null ? $"{planYear}" : $"{planYear}-{month:00}";
        return new PrintableDocument(bytes, $"miyar-annual-plan-{stamp}.pdf", "application/pdf");
    }

    private static readonly string[] EnglishMonths =
    {
        "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December"
    };

    private static readonly string[] ArabicMonths =
    {
        "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو",
        "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"
    };

    /// <summary>
    /// Which devices a sheet covers, and the words that say so on the paper. No year means the whole
    /// register, which is what the form was always printed for; a year, or a month inside it, keeps
    /// the devices whose next due date falls there.
    /// </summary>
    private static (IReadOnlyList<PrintableDevice> Devices, string Label) Scope(
        IReadOnlyList<PrintableDevice> devices,
        int? year,
        int? month)
    {
        if (year is null)
        {
            return (devices, "كل السجل / whole register");
        }

        if (month is not null and (< 1 or > 12))
        {
            throw new ValidationException(MessageKeys.PeriodMonthRange);
        }

        var from = new DateTime(year.Value, month ?? 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = month is null ? from.AddYears(1) : from.AddMonths(1);

        var scoped = devices
            .Where(d => d.DueDate is not null && d.DueDate >= from && d.DueDate < to)
            .ToList();

        var label = month is null
            ? $"سنة {year} / year {year}"
            : $"شهر {ArabicMonths[month.Value - 1]} {year} / {EnglishMonths[month.Value - 1]} {year}";

        return (scoped, label);
    }

    private void RequireAdmin()
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException(MessageKeys.UserAdminOnly);
        }
    }

    private async Task<IReadOnlyList<PrintableDevice>> LoadAsync(
        CancellationToken cancellationToken,
        int? executedYear = null)
    {
        var rows = await _db.Equipment
            .AsNoTracking()
            .Where(e => !e.IsArchived)
            .OrderBy(e => e.DeviceCode == null)
            .ThenBy(e => e.DeviceCode)
            .ThenBy(e => e.Label)
            .Select(e => new
            {
                e.Label,
                e.DeviceCode,
                e.PartNumber,
                e.SerialNumber,
                e.Range,
                e.ResponsibleName,
                e.IntervalMonths,
                e.NextDueAtUtc,
                e.CentreCode,
                e.DueMonth,
                e.PlanWeek,
                // The class the device carries, printed as a figure. The stored criteria text is
                // often the bare "% FS" the import left behind, which tells a reader nothing.
                e.AcceptanceCriteria,
                e.AcceptancePercentFs,
                e.Resolution,
                e.Unit,
                e.ResponsibleRegisterNumber,
                e.DeviceType,
                e.CalibrationIntervalDays,
                e.Id,
                DepartmentNameAr = e.Department!.NameAr
            })
            .ToListAsync(cancellationToken);

        // What the plan year actually executed, per device. Read from the inspections, which are
        // the only record of a calibration that happened.
        var executed = new Dictionary<int, List<int>>();

        if (executedYear is not null)
        {
            var from = new DateTime(executedYear.Value, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var to = from.AddYears(1);

            var marks = await _db.Inspections
                .AsNoTracking()
                .Where(i => i.InspectedAtUtc >= from && i.InspectedAtUtc < to)
                .Select(i => new { i.EquipmentId, i.InspectedAtUtc })
                .ToListAsync(cancellationToken);

            executed = marks
                .GroupBy(m => m.EquipmentId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(m => m.InspectedAtUtc.Month).Distinct().OrderBy(m => m).ToList());
        }

        return rows.Select((e, index) => new PrintableDevice(
                index + 1,
                // The description says what the device is, and it never prints a bare dash: a column
                // of dashes reads as a broken form to whoever signs it. In order: the type the
                // register recorded, then the model, then the code.
                Describe(e.DeviceType, e.PartNumber, e.DeviceCode, e.Label),
                e.DeviceCode ?? e.Label,
                Dash(e.PartNumber),
                Dash(e.SerialNumber),
                string.IsNullOrWhiteSpace(e.Range) ? "ــــــ" : e.Range,
                e.ResponsibleName,
                e.IntervalMonths ?? Math.Max(1, (int)Math.Round(e.CalibrationIntervalDays / 30d)),
                e.NextDueAtUtc,
                e.CentreCode,
                e.DueMonth,
                e.PlanWeek,
                // The class the device carries, printed as a figure. The stored criteria text is
                // often the bare "% FS" the import left behind, which tells a reader nothing.
                e.AcceptancePercentFs > 0
                    ? $"{e.AcceptancePercentFs.Value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)} % FS"
                    : string.IsNullOrWhiteSpace(e.AcceptanceCriteria) || e.AcceptanceCriteria.TrimStart().StartsWith('%')
                        ? "—"
                        : e.AcceptanceCriteria,
                e.Resolution,
                e.Unit,
                e.ResponsibleRegisterNumber,
                e.DeviceType,
                e.PlanWeek,
                executed.TryGetValue(e.Id, out var months) ? months : null))
            .ToList();
    }

    private static string Dash(string? value) => string.IsNullOrWhiteSpace(value) ? "ــــــ" : value;

    /// <summary>
    /// What a device is called on a printed form: its type, else its model, else its code. The same
    /// order is used wherever a description is printed, so one rule covers every sheet.
    /// </summary>
    private static string Describe(params string?[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate;
            }
        }

        return "ــــــ";
    }
}
