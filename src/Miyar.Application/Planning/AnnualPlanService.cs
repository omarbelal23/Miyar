using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;

namespace Miyar.Application.Planning;

/// <summary>One device as it appears on the annual plan, on its month's page.</summary>
public sealed record PlanRow(
    int EquipmentId,
    string DeviceCode,
    string Label,
    string DeviceName,
    string DepartmentName,
    string? ResponsibleName,
    string? ResponsibleRegisterNumber,
    string Range,
    string? Unit,
    string? AcceptanceCriteria,
    DateTime DueDateUtc);

/// <summary>One month of the plan, with the devices due in it.</summary>
public sealed record PlanMonth(int Month, int Count, IReadOnlyList<PlanRow> Devices);

public sealed record AnnualPlan(int Year, int Total, IReadOnlyList<PlanMonth> Months);

/// <summary>
/// The annual calibration plan is derived, never imported: it is the inventory, grouped by the
/// month each device is due. The register ships an empty grid for the year, which is exactly what
/// this fills, and it stays correct when a device is added, retired or rescheduled.
/// </summary>
public class AnnualPlanService
{
    private static readonly string[] MonthNamesAr =
    [
        "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو",
        "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"
    ];

    private readonly IApplicationDbContext _db;

    public AnnualPlanService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<AnnualPlan> BuildAsync(int year, CancellationToken cancellationToken = default)
    {
        var devices = await _db.Equipment
            .AsNoTracking()
            .Include(e => e.Department)
            // The plan is the register's plan: only devices that came from it, so a leftover
            // demo row cannot inflate a month.
            .Where(e => e.DeviceCode != null)
            .Where(e => e.DueYear == year || (e.DueYear == null && e.NextDueAtUtc != null && e.NextDueAtUtc.Value.Year == year))
            .OrderBy(e => e.DueMonth)
            .ThenBy(e => e.DeviceCode)
            .ToListAsync(cancellationToken);

        var months = new List<PlanMonth>(12);

        for (var month = 1; month <= 12; month++)
        {
            var rows = devices
                .Where(d => DueMonth(d) == month)
                .Select(d => new PlanRow(
                    d.Id,
                    d.DeviceCode ?? d.Label,
                    d.Label,
                    string.IsNullOrWhiteSpace(d.PartNumber) ? d.Range : d.PartNumber!,
                    d.Department?.NameAr ?? string.Empty,
                    d.ResponsibleName,
                    d.ResponsibleRegisterNumber,
                    d.Range,
                    d.Unit,
                    d.AcceptanceCriteria,
                    DueDate(d)))
                .ToList();

            months.Add(new PlanMonth(month, rows.Count, rows));
        }

        return new AnnualPlan(year, devices.Count, months);
    }

    public static string MonthName(int month) =>
        month is >= 1 and <= 12 ? MonthNamesAr[month - 1] : month.ToString();

    private static int DueMonth(Domain.Entities.Equipment device) =>
        device.DueMonth ?? device.NextDueAtUtc?.Month ?? 1;

    private static DateTime DueDate(Domain.Entities.Equipment device) =>
        device.NextDueAtUtc
        ?? (device.DueYear is > 0 && device.DueMonth is >= 1 and <= 12
            ? new DateTime(device.DueYear.Value, device.DueMonth.Value, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1).AddDays(-1)
            : DateTime.UtcNow);
}
