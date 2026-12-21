namespace Miyar.Application.Departments;

public sealed record DepartmentDto(
    int Id,
    string NameAr,
    string NameEn,
    string Code,
    bool IsActive,
    bool IsArchived,
    DateTime? ArchivedAtUtc,
    int EquipmentCount,
    int UserCount,
    string? ReferenceStandardName = null,
    string? ReferenceStandardCertificate = null,
    DateTime? ReferenceStandardDueAtUtc = null);

public sealed record CreateDepartmentRequest(string NameAr, string NameEn, string Code);

public sealed record UpdateDepartmentRequest(
    string NameAr,
    string NameEn,
    string Code,
    bool IsActive,
    string? ReferenceStandardName = null,
    string? ReferenceStandardCertificate = null,
    DateTime? ReferenceStandardDueAtUtc = null);
