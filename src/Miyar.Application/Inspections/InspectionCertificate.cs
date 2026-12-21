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
    DateTime GeneratedAtUtc);
