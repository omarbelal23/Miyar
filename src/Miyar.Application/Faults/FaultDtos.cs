namespace Miyar.Application.Faults;

public sealed record FaultDto(
    int Id,
    int EquipmentId,
    string EquipmentLabel,
    string EquipmentSerial,
    int DepartmentId,
    string DepartmentNameAr,
    string DepartmentNameEn,
    string ReportedByName,
    DateTime ReportedAtUtc,
    string Description,
    string Severity,
    bool IsClosed,
    DateTime? ClosedAtUtc,
    string? ClosedByName,
    string? Resolution,
    int DaysOpen);

public sealed record CreateFaultRequest(int EquipmentId, string Description, string? Severity);

public sealed record CloseFaultRequest(string? Resolution);

public sealed record FaultQuery(int? EquipmentId, int? DepartmentId, string? Status, int Page = 1, int PageSize = 20);
