namespace Miyar.Application.Devices;

public sealed record EquipmentDto(
    int Id,
    string Label,
    string PartNumber,
    string SerialNumber,
    string Range,
    string Accuracy,
    string? ImagePath,
    string QrToken,
    int DepartmentId,
    string DepartmentNameAr,
    string DepartmentNameEn,
    int CalibrationIntervalDays,
    DateTime? LastCalibratedAtUtc,
    DateTime? NextDueAtUtc,
    bool IsOutOfService,
    string State,
    string StateAr,
    string StateEn,
    int? DaysUntilDue,
    int Version,
    bool Archived,
    string? ReferenceStandardName = null,
    string? ReferenceStandardCertificate = null,
    DateTime? ReferenceStandardDueAtUtc = null,
    decimal? AcceptancePercentFs = null,
    string? DeviceType = null,
    string? ModelType = null,
    string? Manufacture = null,
    string? Resolution = null,
    // The certificate this device currently holds, and the public page that proves it, so the
    // device screen can open the same page the printed QR opens.
    string? CurrentCertificateNumber = null,
    string? CurrentCertificateVerifyUrl = null,
    // ---- the old system's البيانات الأساسية screen ----
    // The device record as the laboratory's previous system keeps it. Every one of these is
    // nullable: the register leaves them empty, and the screen shows an empty field as empty
    // rather than filling it with a plausible guess.
    string? DeviceCode = null,
    string? ClassificationCode = null,
    string? ActivityCode = null,
    string? RankCode = null,
    string? CentreCode = null,
    string? ResponsibleName = null,
    string? ResponsibleRegisterNumber = null,
    string? CalibrationLocation = null,
    string? CalibrationLocation2 = null,
    int? CalibrationWeek = null,
    int? CalibrationYear = null,
    int? CalibrationWeek2 = null,
    int? CalibrationYear2 = null,
    DateTime? LastCalibrationDate = null,
    DateTime? LastCalibrationDate2 = null,
    DateTime? LastReportDate = null,
    DateTime? PurchaseDate = null,
    DateTime? ServiceStartDate = null,
    string? RepairCode = null,
    string? RepairState = null,
    string? CalibratingEngineer = null,
    string? SupplierName = null,
    string? ItemName = null,
    string? Notes = null,
    string? Workshop = null,
    string? AcceptanceCriteria = null);

public sealed record CreateEquipmentRequest(
    string Label,
    string? PartNumber,
    string? SerialNumber,
    string Range,
    string Accuracy,
    int? DepartmentId,
    int CalibrationIntervalDays,
    DateTime? LastCalibratedAtUtc,
    decimal? AcceptancePercentFs = null,
    string? DeviceType = null,
    string? ModelType = null,
    string? Manufacture = null,
    string? Resolution = null);

public sealed record UpdateEquipmentRequest(
    string Label,
    string? PartNumber,
    string? SerialNumber,
    string Range,
    string Accuracy,
    int CalibrationIntervalDays,
    DateTime? LastCalibratedAtUtc,
    int? Version = null,
    string? ReferenceStandardName = null,
    string? ReferenceStandardCertificate = null,
    DateTime? ReferenceStandardDueAtUtc = null,
    decimal? AcceptancePercentFs = null,
    string? DeviceType = null,
    string? ModelType = null,
    string? Manufacture = null,
    string? Resolution = null);

public sealed record EquipmentQuery(
    int? DepartmentId,
    string? Search,
    string? State,
    int Page = 1,
    int PageSize = 20,
    bool IncludeArchived = false);

public sealed record QrPayloadDto(int EquipmentId, string Label, string QrToken, string ScanUrl);

/// <summary>
/// What the public QR page may show: the device as it is printed on the device itself, its
/// department and its calibration dates. No accounts, no history, no internal ids.
/// </summary>
public sealed record PublicEquipmentCardDto(
    string Label,
    string PartNumber,
    string SerialNumber,
    string Range,
    string Accuracy,
    string DepartmentNameAr,
    string DepartmentNameEn,
    string StateAr,
    string StateEn,
    DateTime? LastCalibratedAtUtc,
    DateTime? NextDueAtUtc,
    // The current certificate, and the public page that proves it. A person who scans a device in
    // front of a customer should reach the certificate from here, not only from the paper.
    string? CertificateNumber = null,
    DateTime? CertificateDateUtc = null,
    string? CertificateVerifyUrl = null);
