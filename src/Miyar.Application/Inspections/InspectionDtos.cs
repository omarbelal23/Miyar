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
    int DaysUntilDue,
    // The form the certificate printed on: the template code the record holds, and the short key
    // the screens name it by. Both null when the record never recorded a form.
    string? CertificateTemplateCode = null,
    string? CertificateForm = null,
    // A cancelled certificate keeps its row and its number; these say so, and why.
    bool IsVoided = false,
    DateTime? VoidedAtUtc = null,
    string? VoidedByName = null,
    string? VoidReason = null);

public sealed record CreateInspectionRequest(
    int EquipmentId,
    DateTime? InspectedAtUtc,
    bool Passed,
    int? ValidityDays,
    string? Notes,
    string? ReferenceStandardName = null,
    string? ReferenceStandardCertificate = null,
    DateTime? ReferenceStandardDueAtUtc = null,
    string? ProcedureRef = null,
    decimal? TemperatureC = null,
    decimal? HumidityPercent = null,
    decimal? UncertaintyValue = null,
    string? UncertaintyUnit = null,
    decimal? CoverageFactor = null,
    string? DecisionRule = null,
    string? ApprovedByName = null,
    IReadOnlyList<CreateReadingRequest>? Readings = null,
    string? OverrideReason = null,
    string? CertificateTemplateCode = null,
    decimal? TemperatureStartC = null,
    decimal? TemperatureEndC = null,
    decimal? ZeroBeforeM1 = null,
    decimal? ZeroBeforeM2 = null,
    decimal? ZeroAfterThirdRun = null,
    decimal? ReferenceZeroDeviation = null,
    string? PreviousCertificateNumber = null,
    DateTime? PreviousCertificateDateUtc = null,
    int? PreviousInspectionId = null,
    IReadOnlyList<CreateSignatureRequest>? Signatures = null,
    decimal? BudgetStdDrift = null,
    decimal? BudgetTemperature = null,
    decimal? BudgetStdError = null,
    decimal? BudgetHead = null);

/// <summary>One measurement point as the technician types it: the point, what was read, the limit.</summary>
public sealed record CreateReadingRequest(
    string Point,
    decimal? ReferenceValue,
    decimal? MeasuredValue,
    decimal? Tolerance,
    string? Unit,
    bool? Passed = null,
    decimal? AcceptancePercent = null,
    decimal? MeasuredValue2 = null,
    decimal? StandardValue = null,
    decimal? StandardValue2 = null);

/// <summary>One signature block as the technician records it for this job.</summary>
public sealed record CreateSignatureRequest(int Slot, string? Role, string? Position, string? Name);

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
public sealed record VoidInspectionRequest(string Reason);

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
    DateTime IssuedAtUtc,
    bool DeviceIsOutOfService = false,
    string? ReplacedByCertificateNumber = null,
    string? ReferenceStandardName = null,
    decimal? UncertaintyValue = null,
    string? UncertaintyUnit = null,
    decimal? CoverageFactor = null,
    IReadOnlyList<CertificateReadingDto>? Readings = null,
    bool DeviceMissing = false,
    string? OverrideReason = null,
    bool TraceabilityIncomplete = false,
    bool DecisionPossible = true,
    bool BudgetIncomplete = false,
    // Cancelled: the paper in someone's hand must never look valid once the lab has withdrawn it.
    bool Voided = false,
    DateTime? VoidedAtUtc = null,
    string? VoidedByName = null,
    string? VoidReason = null);
