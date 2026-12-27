namespace Miyar.Application.Inspections;

/// <summary>
/// Everything printed on a calibration certificate, and nothing else. It is a snapshot: the
/// PDF is generated from this record, so a certificate always says what was true when the
/// inspection was signed, even if the device has moved on since.
/// </summary>
public sealed record InspectionCertificateDto(
    string CertificateNumber,
    string DeviceLabel,
    string DeviceSerial,
    string DevicePartNumber,
    string DeviceRange,
    string DeviceAccuracy,
    string DepartmentNameAr,
    string DepartmentNameEn,
    string InspectorName,
    DateTime InspectedAtUtc,
    bool Passed,
    int ValidityDays,
    DateTime NextDueAtUtc,
    string? Notes,
    string VerificationUrl,
    string VerificationCode,
    DateTime GeneratedAtUtc,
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
    DateTime? ApprovedAtUtc = null,
    string DeviceUnit = "",
    string? Workshop = null,
    IReadOnlyList<CertificateReadingDto>? Readings = null,
    string? OverrideReason = null,
    bool TraceabilityIncomplete = false,
    bool DecisionPossible = true,
    bool Voided = false,
    DateTime? VoidedAtUtc = null,
    string? VoidedByName = null,
    string? VoidReason = null);

/// <summary>One measurement point as the certificate prints it.</summary>
public sealed record CertificateReadingDto(
    int Position,
    string Point,
    decimal? ReferenceValue,
    decimal? MeasuredValue,
    decimal? ErrorValue,
    decimal? Tolerance,
    string? Unit,
    bool? Passed,
    decimal? AcceptancePercent = null);
