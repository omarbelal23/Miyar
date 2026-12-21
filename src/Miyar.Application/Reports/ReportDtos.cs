namespace Miyar.Application.Reports;

/// <summary>One month of the year: how many certificates the lab issued, and how they came out.</summary>
public sealed record ReportMonthDto(int Month, string MonthAr, string MonthEn, int Issued, int Passed, int Failed);

/// <summary>One department, counted with the same rules the overview uses.</summary>
public sealed record ReportDepartmentDto(
    int DepartmentId,
    string Code,
    string NameAr,
    string NameEn,
    int Devices,
    int IssuedThisYear,
    int FailedThisYear,
    int OverdueNow,
    int OutOfServiceNow,
    double ComplianceRate);

/// <summary>
/// A device that kept failing this year. "Kept failing" has one definition, written here and
/// printed under the list on the screen: two or more failed inspections inside the reported year.
/// A single failure is a bad day, not a pattern.
/// </summary>
public sealed record ReportFailingDeviceDto(
    int EquipmentId,
    string Label,
    string SerialNumber,
    string DepartmentNameAr,
    string DepartmentNameEn,
    int Failures,
    DateTime LastFailedAtUtc);

/// <summary>
/// Everything the reports screen draws, in one request. The counts come from the same rules and
/// the same rows the overview counts from, so the two screens cannot disagree: if the overview
/// says fourteen certificates this month, this says fourteen.
/// </summary>
public sealed record ReportDto(
    int Year,
    int IssuedThisYear,
    int PassedThisYear,
    int FailedThisYear,
    int IssuedLastYear,
    double PassRate,
    int Devices,
    int DevicesCalibratedThisYear,
    int OverdueNow,
    int OutOfServiceNow,
    double ComplianceRate,
    IReadOnlyList<ReportMonthDto> Months,
    IReadOnlyList<ReportDepartmentDto> Departments,
    IReadOnlyList<ReportFailingDeviceDto> FailingDevices,
    DateTime GeneratedAtUtc);
