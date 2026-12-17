namespace Miyar.Application.Departments;

public sealed record DepartmentDto(
    int Id,
    string NameAr,
    string NameEn,
    string Code,
    bool IsActive,
    int EquipmentCount,
    int UserCount);

public sealed record CreateDepartmentRequest(string NameAr, string NameEn, string Code);

public sealed record UpdateDepartmentRequest(string NameAr, string NameEn, string Code, bool IsActive);
