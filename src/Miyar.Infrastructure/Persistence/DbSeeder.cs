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

    /// <summary>
    /// Runs only on an empty database. Returns the accounts it created with the passwords it
    /// generated, so the caller can put them somewhere local and private; nothing is ever
    /// hard-coded, printed to a log, or committed, because a seed password in a public
    /// repository is a working password on every deployment that seeded with it.
    /// </summary>
    public async Task<IReadOnlyList<(string Email, string Password)>> SeedAsync(CancellationToken cancellationToken = default)
    {
        // Never create an account, and never set an admin password, on a database that already has
        // users: that is how a redeploy would otherwise overwrite somebody's own password.
        if (await _db.Users.AnyAsync(cancellationToken))
        {
            return Array.Empty<(string, string)>();
        }

        if (await _db.Departments.AnyAsync(cancellationToken))
        {
            // The demo data is already there; only the inspection history may be missing, for
            // example on a database created before inspections existed.
            await SeedInspectionsAsync(cancellationToken);
            return Array.Empty<(string, string)>();
        }

        var electrical = new Department { NameAr = "معمل الكهرباء", NameEn = "Electrical Lab", Code = "ELEC" };
        var pressure = new Department { NameAr = "معمل الضغط", NameEn = "Pressure Lab", Code = "PRES" };
        var torque = new Department { NameAr = "معمل العزم", NameEn = "Torque Lab", Code = "TORQ" };

        _db.Departments.AddRange(electrical, pressure, torque);
        await _db.SaveChangesAsync(cancellationToken);

        var adminPassword = NewPassword();
        var ahmedPassword = NewPassword();
        var monaPassword = NewPassword();
        var hassanPassword = NewPassword();

        _db.Users.AddRange(
            new User
            {
                FullName = "System Administrator",
                Email = "admin@miyar.local",
                PasswordHash = _passwordHasher.Hash(adminPassword),
                Role = UserRole.Admin
            },
            new User
            {
                FullName = "Ahmed Samir",
                Email = "ahmed.samir@miyar.local",
                PasswordHash = _passwordHasher.Hash(ahmedPassword),
                Role = UserRole.User,
                DepartmentId = electrical.Id
            },
            new User
            {
                FullName = "Mona Adel",
                Email = "mona.adel@miyar.local",
                PasswordHash = _passwordHasher.Hash(monaPassword),
                Role = UserRole.User,
                DepartmentId = pressure.Id
            },
            new User
            {
                FullName = "Hassan Fouad",
                Email = "hassan.fouad@miyar.local",
                PasswordHash = _passwordHasher.Hash(hassanPassword),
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

        await SeedInspectionsAsync(cancellationToken);

        return new List<(string, string)>
        {
            ("admin@miyar.local", adminPassword),
            ("ahmed.samir@miyar.local", ahmedPassword),
            ("mona.adel@miyar.local", monaPassword),
            ("hassan.fouad@miyar.local", hassanPassword)
        };
    }

    /// <summary>24 characters from a cryptographic source: a seed password is never a constant.</summary>
    private static string NewPassword()
    {
        const string alphabet = "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var bytes = new byte[24];
        System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
        return new string(bytes.Select(b => alphabet[b % alphabet.Length]).ToArray());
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

    /// <summary>
    /// A believable inspection history: each device was inspected by the technician of its lab,
    /// the out-of-service device failed its most recent inspection, and the certificate numbers
    /// run in the same sequence the app itself would produce. It runs only when there is no
    /// history yet, so a restart never duplicates it.
    /// </summary>
    private async Task SeedInspectionsAsync(CancellationToken cancellationToken)
    {
        if (await _db.Inspections.AnyAsync(cancellationToken))
        {
            return;
        }

        var devices = await _db.Equipment.OrderBy(e => e.Label).ToListAsync(cancellationToken);
        var users = await _db.Users.ToListAsync(cancellationToken);
        if (devices.Count == 0 || users.Count == 0)
        {
            return;
        }

        var sequence = 1;
        var inspections = new List<Inspection>();

        string NextNumber(DateTime at) => $"MIYAR-{at.Year}-{sequence++:D6}";

        foreach (var device in devices)
        {
            var inspector = users.FirstOrDefault(u => u.DepartmentId == device.DepartmentId)
                ?? users.First(u => u.Role == UserRole.Admin);
            var lastCalibrated = device.LastCalibratedAtUtc ?? DateTime.UtcNow.AddDays(-90);

            inspections.Add(new Inspection
            {
                EquipmentId = device.Id,
                DepartmentId = device.DepartmentId,
                InspectorUserId = inspector.Id,
                InspectorName = inspector.FullName,
                InspectedAtUtc = lastCalibrated,
                Passed = true,
                ValidityDays = device.CalibrationIntervalDays,
                NextDueAtUtc = lastCalibrated.AddDays(device.CalibrationIntervalDays),
                Notes = "معايرة دورية على معيار مرجعي مُعاير. Periodic calibration against a calibrated reference standard.",
                CertificateNumber = NextNumber(lastCalibrated),
                DeviceWasOutOfService = false
            });

            var earlier = lastCalibrated.AddDays(-device.CalibrationIntervalDays);
            inspections.Add(new Inspection
            {
                EquipmentId = device.Id,
                DepartmentId = device.DepartmentId,
                InspectorUserId = inspector.Id,
                InspectorName = inspector.FullName,
                InspectedAtUtc = earlier,
                Passed = true,
                ValidityDays = device.CalibrationIntervalDays,
                NextDueAtUtc = lastCalibrated,
                Notes = null,
                CertificateNumber = NextNumber(earlier),
                DeviceWasOutOfService = false
            });
        }

        var faulty = devices.FirstOrDefault(d => d.IsOutOfService);
        if (faulty is not null)
        {
            var inspector = users.FirstOrDefault(u => u.DepartmentId == faulty.DepartmentId)
                ?? users.First(u => u.Role == UserRole.Admin);
            var failedAt = DateTime.UtcNow.AddDays(-3);

            inspections.Add(new Inspection
            {
                EquipmentId = faulty.Id,
                DepartmentId = faulty.DepartmentId,
                InspectorUserId = inspector.Id,
                InspectorName = inspector.FullName,
                InspectedAtUtc = failedAt,
                Passed = false,
                ValidityDays = faulty.CalibrationIntervalDays,
                NextDueAtUtc = faulty.NextDueAtUtc ?? failedAt,
                Notes = "انحراف في القراءة عند ٧٥٪ من المدى، أعلى من حد السماحية. الجهاز خارج الخدمة لحين الإصلاح وإعادة المعايرة. Reading drifted at 75% of range beyond the allowed tolerance; out of service until repaired and recalibrated.",
                CertificateNumber = NextNumber(failedAt),
                DeviceWasOutOfService = false
            });
        }

        _db.Inspections.AddRange(inspections);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
