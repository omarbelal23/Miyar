using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Domain.Entities;
using Miyar.Domain.Enums;

namespace Miyar.Infrastructure.Persistence;

/// <summary>
/// Development seed: three labs, an admin, one technician per lab, and six devices
/// in different calibration states so every screen has something to show.
/// It runs only when the database is empty, so restarting never duplicates data.
/// </summary>
public class DbSeeder
{
    private readonly MiyarDbContext _db;
    private readonly IPasswordHasher _passwordHasher;

    public DbSeeder(MiyarDbContext db, IPasswordHasher passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await _db.Departments.AnyAsync(cancellationToken))
        {
            return;
        }

        var electrical = new Department { NameAr = "معمل الكهرباء", NameEn = "Electrical Lab", Code = "ELEC" };
        var pressure = new Department { NameAr = "معمل الضغط", NameEn = "Pressure Lab", Code = "PRES" };
        var torque = new Department { NameAr = "معمل العزم", NameEn = "Torque Lab", Code = "TORQ" };

        _db.Departments.AddRange(electrical, pressure, torque);
        await _db.SaveChangesAsync(cancellationToken);

        _db.Users.AddRange(
            new User
            {
                FullName = "System Administrator",
                UserName = "admin",
                Email = "admin@miyar.local",
                PasswordHash = _passwordHasher.Hash("Admin@12345"),
                Role = UserRole.Admin
            },
            new User
            {
                FullName = "Ahmed Samir",
                UserName = "el.tech",
                Email = "ahmed.samir@miyar.local",
                PasswordHash = _passwordHasher.Hash("User@12345"),
                Role = UserRole.User,
                DepartmentId = electrical.Id
            },
            new User
            {
                FullName = "Mona Adel",
                UserName = "pr.tech",
                Email = "mona.adel@miyar.local",
                PasswordHash = _passwordHasher.Hash("User@12345"),
                Role = UserRole.User,
                DepartmentId = pressure.Id
            },
            new User
            {
                FullName = "Hassan Fouad",
                UserName = "tq.tech",
                Email = "hassan.fouad@miyar.local",
                PasswordHash = _passwordHasher.Hash("User@12345"),
                Role = UserRole.User,
                DepartmentId = torque.Id
            });

        await _db.SaveChangesAsync(cancellationToken);

        var today = DateTime.UtcNow;

        var devices = new[]
        {
            NewDevice("ELEC-0001", "FLUKE-87V", "SN-4471190", "0-1000 V AC/DC", "+/-0.05%", electrical.Id, 365, today.AddDays(-27)),
            NewDevice("ELEC-0002", "KEITHLEY-2000", "SN-9930012", "0-1000 V DC", "+/-0.002%", electrical.Id, 180, today.AddDays(-230)),
            NewDevice("PRES-0001", "DRUCK-DPI612", "SN-2200331", "0-1000 kPa", "+/-0.025% FS", pressure.Id, 365, today.AddDays(-16)),
            NewDevice("PRES-0002", "WIKA-CPH7000", "SN-5510987", "0-70 MPa", "+/-0.1% FS", pressure.Id, 365, today.AddDays(-336)),
            NewDevice("TORQ-0001", "NORBAR-150", "SN-7712345", "10-150 N.m", "+/-1%", torque.Id, 365, today.AddDays(-381)),
            NewDevice("TORQ-0002", "CDI-2503MFRMH", "SN-1188220", "20-250 N.m", "+/-2%", torque.Id, 365, today.AddDays(-60))
        };

        devices[4].IsOutOfService = true;

        _db.Equipment.AddRange(devices);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static Equipment NewDevice(
        string label,
        string partNumber,
        string serialNumber,
        string range,
        string accuracy,
        int departmentId,
        int intervalDays,
        DateTime lastCalibratedAtUtc)
    {
        var device = new Equipment
        {
            Label = label,
            PartNumber = partNumber,
            SerialNumber = serialNumber,
            Range = range,
            Accuracy = accuracy,
            DepartmentId = departmentId,
            QrToken = Guid.NewGuid().ToString("N")
        };

        device.ApplyCalibration(lastCalibratedAtUtc, intervalDays);
        return device;
    }
}
