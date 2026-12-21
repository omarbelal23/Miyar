using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Domain.Entities;
using Miyar.Domain.Enums;
using Miyar.Infrastructure.Identity;
using Miyar.Infrastructure.Persistence;

namespace Miyar.Tests;

/// <summary>
/// A real SQLite database held in memory for the length of one test. Tests run against
/// the same EF model and the same SQL that production uses, not an in-memory fake provider.
/// </summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<MiyarDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new MiyarDbContext(options);
        Context.Database.EnsureCreated();
    }

    public MiyarDbContext Context { get; }

    public IPasswordHasher PasswordHasher { get; } = new PasswordHasherAdapter();

    public (Department Electrical, Department Pressure, User Admin, User Tech) Seed()
    {
        var electrical = new Department { NameAr = "معمل الكهرباء", NameEn = "Electrical Lab", Code = "ELEC" };
        var pressure = new Department { NameAr = "معمل الضغط", NameEn = "Pressure Lab", Code = "PRES" };
        Context.Departments.AddRange(electrical, pressure);
        Context.SaveChanges();

        var admin = new User
        {
            FullName = "Admin",
            Username = "admin",
            Email = "admin@test.local",
            PasswordHash = PasswordHasher.Hash("Admin@12345"),
            Role = UserRole.Admin
        };

        var tech = new User
        {
            FullName = "Tech Person",
            Username = "tech",
            Email = "tech@test.local",
            PasswordHash = PasswordHasher.Hash("User@12345"),
            Role = UserRole.User,
            DepartmentId = electrical.Id
        };

        Context.Users.AddRange(admin, tech);
        Context.SaveChanges();

        return (electrical, pressure, admin, tech);
    }

    public Equipment AddDevice(string label, string serial, int departmentId, DateTime? lastCalibrated, int intervalDays = 365, bool outOfService = false)
    {
        var device = new Equipment
        {
            Label = label,
            PartNumber = "PART-" + label,
            SerialNumber = serial,
            Range = "0-100",
            Accuracy = "+/-1%",
            DepartmentId = departmentId,
            QrToken = Guid.NewGuid().ToString("N"),
            IsOutOfService = outOfService
        };

        if (lastCalibrated is not null)
        {
            device.ApplyCalibration(lastCalibrated.Value, intervalDays);
        }

        Context.Equipment.Add(device);
        Context.SaveChanges();
        return device;
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
