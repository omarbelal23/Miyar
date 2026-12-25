namespace Miyar.Application.Certificates;

/// <summary>
/// One device's record as the laboratory keeps it, ready to print: the old system's البيانات
/// الأساسية screen, field for field. Every value is nullable because the register leaves fields
/// empty, and an empty field prints as a dash rather than as a guess.
/// </summary>
public sealed record DeviceRecordData(
    string Label,
    string? DeviceCode,
    string? ClassificationCode,
    string? DeviceType,
    string? ActivityCode,
    string? RankCode,
    string? CentreCode,
    string? ResponsibleName,
    string? ResponsibleRegisterNumber,
    string? CalibrationLocation,
    int? CalibrationWeek,
    int? CalibrationYear,
    DateTime? LastCalibrationDate,
    string? CalibrationLocation2,
    int? CalibrationWeek2,
    int? CalibrationYear2,
    DateTime? LastCalibrationDate2,
    DateTime? LastReportDate,
    string? SupplierName,
    string? ItemName,
    string? ModelType,
    string? PartNumber,
    string? SerialNumber,
    string? Range,
    string? Accuracy,
    string? AcceptanceCriteria,
    DateTime? PurchaseDate,
    DateTime? ServiceStartDate,
    string? RepairCode,
    string? RepairState,
    string? CalibratingEngineer,
    string? Notes,
    string? Workshop,
    string DepartmentNameAr,
    string? DepartmentNameEn,
    // The laboratory that issues the sheet, and its accreditation number when it has one.
    string? LabNameAr,
    string? LabNameEn,
    string? LabAddressAr,
    string? LabAddressEn,
    string? LabTelephones,
    string? LabFaxes,
    string? AccreditationNumber,
    DateTime PrintedAtUtc);
