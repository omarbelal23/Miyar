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
    // Null when the lab has no calibration recorded at all: a percentage of nothing is not 100%,
    // it is a question the register cannot answer yet.
    double? ComplianceRate,
    // Devices in this lab with no calibration record at all: not in service, not overdue.
    int NotRecorded = 0,
    // Devices the plan gives a due date. The denominator behind every date in this row: a
    // department with no planned device cannot be "on time", it is simply not scheduled.
    int Planned = 0,
    // Calibrations recorded in the plan year. The numerator of the only progress figure on the
    // screen: done against the plan, not "healthy" against the one device that has a record.
    int ExecutedInPlanYear = 0);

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

/// <summary>
/// One month of the plan year: how many devices the plan makes due in it, and how many were
/// actually calibrated in it. The two numbers side by side are the gap the lab lives with.
/// </summary>
public sealed record PlanMonthDto(int Month, int Planned, int Executed);

/// <summary>How many devices the register holds of one type.</summary>
public sealed record DeviceTypeCountDto(string DeviceType, int Total);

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
    // Devices with no calibration record at all, and how many do hold one. The validity figure is
    // over the second number, so the screen can say what its denominator is.
    int NotRecorded,
    int RecordedEquipment,
    int DueThisWeek,
    IReadOnlyList<DepartmentBreakdownDto> Departments,
    IReadOnlyList<DashboardDeviceDto> DueThisWeekList,
    IReadOnlyList<DashboardDeviceDto> OutOfServiceList,
    IReadOnlyList<InspectionDto> RecentInspections,
    InspectionStatsDto Inspections,
    IReadOnlyList<MonthlyTrendDto> Trend,
    // ---- the lab's own three sheets: الحصر، الخطة، اللي حصل ----
    // The year the plan is about, taken from the due dates the register actually holds.
    int PlanYear = 0,
    // Devices the plan makes due in PlanYear.
    int PlannedTotal = 0,
    // Calibrations recorded inside PlanYear.
    int ExecutedTotal = 0,
    // How many days before its due date a device enters the queue. The screen prints it, so the
    // rule behind a row is never something the reader has to guess.
    int DueSoonWindowDays = 60,
    // PlanYear month by month: planned against executed.
    IReadOnlyList<PlanMonthDto>? PlanByMonth = null,
    // The register's devices by type, largest first.
    IReadOnlyList<DeviceTypeCountDto>? ByType = null,
    // How much of the lab's own paperwork the register actually holds. Per device, how many of the
    // البيانات الأساسية fields are filled; summed over the register and over the fields. A low
    // number is the truth, and it is the only measure on the screen that can rise without a
    // calibration being performed - which is exactly what a person entering the paperwork needs.
    int RecordFieldsPerDevice = 0,
    int RecordFieldsFilled = 0,
    int RecordFieldsPossible = 0,
    // Null when the register holds no device at all: there is nothing to be a percentage of.
    double? RecordCompletenessPercent = null,
    // False when the register holds no due date at all, so the screen can say the plan has not
    // been loaded instead of drawing twelve confident zeroes.
    bool PlanLoaded = false);
