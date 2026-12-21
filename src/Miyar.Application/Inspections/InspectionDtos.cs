namespace Miyar.Application.Inspections;

/// <summary>One inspection, as the screens and the certificate read it.</summary>
public sealed record InspectionDto(
    int Id,
    int EquipmentId,
    string EquipmentLabel,
    string EquipmentSerial,
    string EquipmentRange,
    string EquipmentAccuracy,
    int DepartmentId,
    string DepartmentNameAr,
    string DepartmentNameEn,
    string InspectorName,
    DateTime InspectedAtUtc,
    bool Passed,
    int ValidityDays,
    DateTime NextDueAtUtc,
    string? Notes,
    string CertificateNumber,
    bool DeviceWasOutOfService,
    bool IsCurrent,
    int DaysUntilDue);

public sealed record CreateInspectionRequest(
    int EquipmentId,
    DateTime? InspectedAtUtc,
    bool Passed,
    int? ValidityDays,
    string? Notes);

public sealed record InspectionQuery(
    int? EquipmentId,
    int? DepartmentId,
    string? Search,
    string? Result,
    bool Mine = false,
    int Page = 1,
    int PageSize = 20);

/// <summary>What the dashboard and the device page need to know about the inspection programme.</summary>
public sealed record InspectionStatsDto(
    int Last30Days,
    int PassedLast30Days,
    int FailedLast30Days,
    int DevicesInspectedThisYear);

/// <summary>
/// What anyone holding the paper certificate may check: the number printed on it, the device it
/// belongs to, who signed it, when, and whether it still stands. It carries nothing that is not
/// already printed on the certificate itself.
/// </summary>
public sealed record PublicCertificateDto(
    string CertificateNumber,
    string DeviceLabel,
    string SerialNumber,
    string PartNumber,
    string DepartmentNameAr,
    string DepartmentNameEn,
    string InspectorName,
    DateTime InspectedAtUtc,
    bool Passed,
    int ValidityDays,
    DateTime? NextDueAtUtc,
    DateTime IssuedAtUtc);
