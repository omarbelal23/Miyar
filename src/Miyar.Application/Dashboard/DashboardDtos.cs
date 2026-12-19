using Miyar.Application.Inspections;

namespace Miyar.Application.Dashboard;

/// <summary>One row of the per-lab breakdown: how much equipment a lab holds and how healthy it is.</summary>
public sealed record DepartmentBreakdownDto(
    int DepartmentId,
    string Code,
    string NameAr,
    string NameEn,
    int Total,
    int InService,
    int DueSoon,
    int Overdue,
    int OutOfService,
    double ComplianceRate);

/// <summary>A device in a list that is about a date: due this week, or already out of service.</summary>
public sealed record DashboardDeviceDto(
    int Id,
    string Label,
    string SerialNumber,
    string DepartmentNameAr,
    string DepartmentNameEn,
    DateTime? NextDueAtUtc,
    int? DaysUntilDue,
    string State,
    string StateAr,
    string StateEn,
    bool IsOutOfService);

/// <summary>One month of inspection activity: how many passed, how many failed.</summary>
public sealed record MonthlyTrendDto(string Month, int Passed, int Failed, int Total, int PassRate);

/// <summary>
/// Everything the dashboard draws, computed on the server in one round trip. The screens do not
/// recompute "overdue" or "compliance" themselves: one definition, one place.
/// </summary>
public sealed record DashboardDto(
    int TotalEquipment,
    int InService,
    int DueSoon,
    int Overdue,
    int OutOfService,
    double ComplianceRate,
    int DueThisWeek,
    IReadOnlyList<DepartmentBreakdownDto> Departments,
    IReadOnlyList<DashboardDeviceDto> DueThisWeekList,
    IReadOnlyList<DashboardDeviceDto> OutOfServiceList,
    IReadOnlyList<InspectionDto> RecentInspections,
    InspectionStatsDto Inspections,
    IReadOnlyList<MonthlyTrendDto> Trend);
