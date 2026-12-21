namespace Miyar.Application.Standards;

/// <summary>One reference standard as the screens and the certificate read it.</summary>
public sealed record ReferenceStandardDto(
    int Id,
    string Name,
    string? Description,
    string? ModelType,
    string? SerialNumber,
    string? Range,
    string? Resolution,
    decimal? Uncertainty,
    string? UncertaintyUnit,
    decimal? Accuracy,
    string? AccuracyUnit,
    string? CertificateNumber,
    DateTime? CertificateIssuedAtUtc,
    DateTime? CertificateDueAtUtc,
    string? CalibratedBy,
    string? CalibratorAccreditation,
    int? EquipmentId,
    int? DepartmentId,
    string? DepartmentNameAr,
    bool IsArchived);

/// <summary>What the lab enters for a standard. Everything but the name may be blank.</summary>
public sealed record SaveReferenceStandardRequest(
    string Name,
    string? Description = null,
    string? ModelType = null,
    string? SerialNumber = null,
    string? Range = null,
    string? Resolution = null,
    decimal? Uncertainty = null,
    string? UncertaintyUnit = null,
    decimal? Accuracy = null,
    string? AccuracyUnit = null,
    string? CertificateNumber = null,
    DateTime? CertificateIssuedAtUtc = null,
    DateTime? CertificateDueAtUtc = null,
    string? CalibratedBy = null,
    string? CalibratorAccreditation = null,
    int? EquipmentId = null,
    int? DepartmentId = null);
