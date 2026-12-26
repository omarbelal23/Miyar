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
    // Null when the department holds no calibration record at all. A department with nothing
    // recorded is not 100% in force: it is a department the figure cannot speak about, and a
    // green bar over it says the opposite of the truth.
    double? ComplianceRate,
    // The devices the figure is a percentage of, so the screen can print the denominator.
    int RecordedDevices = 0);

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
/// <summary>The years the two printable forms can be printed for, and the year they open on.</summary>
public sealed record PaperYearsDto(IReadOnlyList<int> Years, int DefaultYear);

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
    double? ComplianceRate,
    // The devices the compliance figure is a percentage of: those holding a calibration record.
    int RecordedDevices,
    IReadOnlyList<ReportMonthDto> Months,
    IReadOnlyList<ReportDepartmentDto> Departments,
    IReadOnlyList<ReportFailingDeviceDto> FailingDevices,
    DateTime GeneratedAtUtc);

/// <summary>One inspector's share of the work done inside the period.</summary>
public sealed record PeriodInspectorDto(string Name, int Done, int Passed, int Failed);

/// <summary>A device that fell due inside the period and still has nothing recorded against it.</summary>
public sealed record PeriodDueDeviceDto(
    int EquipmentId,
    string Label,
    string SerialNumber,
    string DepartmentNameAr,
    string DepartmentNameEn,
    DateTime DueAtUtc);

/// <summary>
/// One period, asked both ways: what happened in it, and what was supposed to happen in it.
///
/// "Supposed to happen" has one definition, printed under the figure: a device's due date falls
/// inside the period. A due date is taken from the device's own current due date, and, for a
/// period that has already passed, from the due date that was current then (walked back from
/// today by the device's own interval), because a calibration since then has overwritten it.
/// A device that was already overdue when the period began is not counted as due inside the
/// period; it is counted separately as carried over, so it is neither hidden nor counted twice.
///
/// "Nothing recorded against it" means: due inside the period, and no inspection of that device
/// inside the period.
/// </summary>
/// <summary>One certificate recorded inside the period, for the exported workbook.</summary>
public sealed record PeriodDoneRowDto(
    int EquipmentId,
    string CertificateNumber,
    string Label,
    string SerialNumber,
    string DepartmentNameAr,
    string DepartmentNameEn,
    bool Passed,
    string InspectorName,
    DateTime InspectedAtUtc);

public sealed record PeriodReportDto(
    DateTime From,
    DateTime To,
    int Done,
    int Passed,
    int Failed,
    int DevicesCalibrated,
    IReadOnlyList<PeriodInspectorDto> Inspectors,
    int DueInPeriod,
    int DueDone,
    int DueMissed,
    int CarriedOver,
    IReadOnlyList<PeriodDueDeviceDto> Missed,
    IReadOnlyList<PeriodDueDeviceDto> Carried,
    IReadOnlyList<PeriodDoneRowDto> Rows,
    int PdfPages,
    DateTime GeneratedAtUtc);
