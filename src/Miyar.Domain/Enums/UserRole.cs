namespace Miyar.Domain.Enums;

/// <summary>
/// Two roles only. Admin runs the system (departments, users, all equipment).
/// User works inside one department and sees nothing outside it.
/// </summary>
public enum UserRole
{
    Admin = 1,
    User = 2
}
