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
    int? DaysUntilDue);

public sealed record CreateEquipmentRequest(
    string Label,
    string PartNumber,
    string SerialNumber,
    string Range,
    string Accuracy,
    int? DepartmentId,
    int CalibrationIntervalDays,
    DateTime? LastCalibratedAtUtc);

public sealed record UpdateEquipmentRequest(
    string Label,
    string PartNumber,
    string SerialNumber,
    string Range,
    string Accuracy,
    int CalibrationIntervalDays,
    DateTime? LastCalibratedAtUtc);

public sealed record EquipmentQuery(
    int? DepartmentId,
    string? Search,
    string? State,
    int Page = 1,
    int PageSize = 20);

public sealed record QrPayloadDto(int EquipmentId, string Label, string QrToken, string ScanUrl);
