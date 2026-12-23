using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Miyar.Infrastructure.Persistence;

namespace Miyar.Infrastructure.Backups;

/// <summary>
/// Where backups go and how many are kept. On the shared host the site folder is the only
/// writable place the application owns, so the default sits beside the database.
/// </summary>
public class BackupOptions
{
    public const string SectionName = "Backup";

    /// <summary>Folder for backup files. Relative paths resolve against the content root.</summary>
    public string Directory { get; set; } = "data/backups";

    /// <summary>
    /// How many files to keep. The oldest are deleted once there are more, in the same call that
    /// writes the newest, so the count and the write cannot drift apart. Thirty is about a week at
    /// the cadence below (a write roughly every six hours, four or five a day) and about 1.5 MB at
    /// today's file size; files named in KeepForever are never counted or pruned.
    /// </summary>
    public int Retention { get; set; } = 30;

    /// <summary>Set false to stop the nightly job (the manual endpoint keeps working).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Backup files that must never be pruned, by name. Set in appsettings for the file that holds
    /// a register we cannot otherwise recover.
    /// </summary>
    public List<string> KeepForever { get; set; } = new();
}

public sealed record BackupFileInfo(
    string Name,
    long Bytes,
    DateTimeOffset ModifiedUtc,
    int Devices,
    int Inspections,
    int Users,
    bool Protected);

public sealed record BackupResult(string FileName, long Bytes, Dictionary<string, int> Counts);

/// <summary>
/// Logical backups: every table written to one JSON document and gzipped. Logical rather than
/// BACKUP DATABASE because the database user on this hosting plan has no rights to write server
/// files, and because a logical file can be read, diffed and restored by the application itself.
/// </summary>
public class BackupService
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = false,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles
    };

    private readonly MiyarDbContext _db;
    private readonly BackupOptions _options;
    private readonly string _directory;
    private readonly ILogger<BackupService> _logger;

    public BackupService(MiyarDbContext db, IOptions<BackupOptions> options, IHostEnvironment environment, ILogger<BackupService> logger)
    {
        _db = db;
        _options = options.Value;
        _logger = logger;
        _directory = Path.IsPathRooted(_options.Directory)
            ? _options.Directory
            : Path.Combine(environment.ContentRootPath, _options.Directory);
    }

    public string Directory_ => _directory;

    public async Task<BackupResult> CreateAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_directory);

        var payload = new BackupPayload
        {
            FormatVersion = 1,
            CreatedAtUtc = DateTime.UtcNow,
            Departments = await _db.Departments.AsNoTracking().ToListAsync(cancellationToken),
            Users = await _db.Users.AsNoTracking().ToListAsync(cancellationToken),
            Equipment = await _db.Equipment.AsNoTracking().ToListAsync(cancellationToken),
            Inspections = await _db.Inspections.AsNoTracking().ToListAsync(cancellationToken),
            FaultReports = await _db.FaultReports.AsNoTracking().ToListAsync(cancellationToken),
            AuditEntries = await _db.AuditEntries.AsNoTracking().ToListAsync(cancellationToken),
            AppSettings = await _db.AppSettings.AsNoTracking().ToListAsync(cancellationToken),
            InspectionReadings = await _db.InspectionReadings.AsNoTracking().ToListAsync(cancellationToken),
            InspectionSignatures = await _db.InspectionSignatures.AsNoTracking().ToListAsync(cancellationToken),
            CertificateTemplates = await _db.CertificateTemplates.AsNoTracking().ToListAsync(cancellationToken),
            CertificateTemplateSignatures = await _db.Set<Miyar.Domain.Entities.CertificateTemplateSignature>().AsNoTracking().ToListAsync(cancellationToken),
            ReferenceStandards = await _db.ReferenceStandards.AsNoTracking().ToListAsync(cancellationToken),
            DeviceTypeSettings = await _db.DeviceTypeSettings.AsNoTracking().ToListAsync(cancellationToken)
        };

        var name = $"miyar-backup-{DateTime.Now:yyyyMMdd-HHmmss}.json.gz";
        var path = Path.Combine(_directory, name);

        await using (var file = File.Create(path))
        await using (var gzip = new GZipStream(file, CompressionLevel.Optimal))
        {
            await JsonSerializer.SerializeAsync(gzip, payload, Json, cancellationToken);
        }

        var counts = payload.Counts();
        ApplyRetention();

        return new BackupResult(name, new FileInfo(path).Length, counts);
    }

    public IReadOnlyList<BackupFileInfo> List()
    {
        if (!Directory.Exists(_directory))
        {
            return Array.Empty<BackupFileInfo>();
        }

        // What is inside each file is part of the list, not a surprise for whoever restores it:
        // a file holding six devices and one holding four hundred and forty-four look identical
        // by name and date, and picking the wrong one puts the wrong register back.
        return Directory.GetFiles(_directory, "miyar-backup-*.json.gz")
            .Select(f => new FileInfo(f))
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .Select(f =>
            {
                var (devices, inspections, users) = Peek(f.FullName);

                return new BackupFileInfo(
                    f.Name,
                    f.Length,
                    f.LastWriteTimeUtc,
                    devices,
                    inspections,
                    users,
                    IsProtected(f.Name));
            })
            .ToList();
    }

    /// <summary>Counts from inside a backup file, without loading the whole thing into the app.</summary>
    private static (int Devices, int Inspections, int Users) Peek(string path)
    {
        try
        {
            using var file = File.OpenRead(path);
            using var gzip = new GZipStream(file, CompressionMode.Decompress);
            using var document = JsonDocument.Parse(gzip);

            int Count(string name) => document.RootElement.TryGetProperty(name, out var array)
                && array.ValueKind == JsonValueKind.Array
                    ? array.GetArrayLength()
                    : 0;

            return (Count("Equipment"), Count("Inspections"), Count("Users"));
        }
        catch (Exception)
        {
            return (0, 0, 0);
        }
    }

    /// <summary>
    /// Files named in Backup:KeepForever are never pruned. One of them is the only copy of a
    /// register that was once lost, and retention by count would eventually delete it.
    /// </summary>
    public bool IsProtected(string name) =>
        _options.KeepForever.Any(k => string.Equals(k, name, StringComparison.OrdinalIgnoreCase));

    private static readonly SemaphoreSlim DueLock = new(1, 1);
    private static DateTime _lastDueCheckUtc = DateTime.MinValue;

    /// <summary>
    /// Take a backup if the newest one is older than <paramref name="maxAge"/>. A timer inside a
    /// web app is not a guarantee: shared hosting unloads an idle process and the timer dies with
    /// it. This is called at startup and on requests, so a process that has just woken up catches
    /// up instead of waiting for a night that may never come.
    /// </summary>
    public async Task<BackupResult?> CreateIfDueAsync(
        TimeSpan maxAge,
        CancellationToken cancellationToken = default,
        TimeSpan? minInterval = null)
    {
        if (DateTime.UtcNow - _lastDueCheckUtc < (minInterval ?? TimeSpan.FromMinutes(5)))
        {
            return null;
        }

        if (!await DueLock.WaitAsync(0, cancellationToken))
        {
            return null;
        }

        try
        {
            _lastDueCheckUtc = DateTime.UtcNow;

            // Two ways to be due: the newest file is older than maxAge, or nothing was written today
            // at all. The second one matters because a process that was unloaded at the nightly hour
            // comes back up with a backup from yesterday evening - fresh enough for the age rule, and
            // the whole day then passes with no copy. A missed night heals itself.
            var files = List();
            var newest = files.FirstOrDefault();
            var today = DateTime.Now.Date;
            var hasToday = files.Any(file => file.ModifiedUtc.LocalDateTime.Date == today);

            if (newest is not null
                && hasToday
                && newest.ModifiedUtc > DateTimeOffset.UtcNow - maxAge)
            {
                return null;
            }

            var result = await CreateAsync(cancellationToken);
            _logger.LogInformation("Catch-up backup {File} written ({Bytes} bytes)", result.FileName, result.Bytes);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Catch-up backup failed");
            return null;
        }
        finally
        {
            DueLock.Release();
        }
    }

    public string? Resolve(string name)
    {
        // Only a bare file name from our own list, never a path.
        if (string.IsNullOrWhiteSpace(name) || name.Contains('/') || name.Contains('\\') || name.Contains(".."))
        {
            return null;
        }

        var path = Path.Combine(_directory, name);
        return File.Exists(path) ? path : null;
    }

    public async Task<BackupPayload?> ReadAsync(string name, CancellationToken cancellationToken = default)
    {
        var path = Resolve(name);
        if (path is null)
        {
            return null;
        }

        await using var file = File.OpenRead(path);
        await using var gzip = new GZipStream(file, CompressionMode.Decompress);
        return await JsonSerializer.DeserializeAsync<BackupPayload>(gzip, Json, cancellationToken);
    }

    /// <summary>
    /// Writes a backup file into an empty database. It refuses a database that already holds data
    /// unless <paramref name="replace"/> is set, so a stray call cannot wipe the live register.
    /// </summary>
    public async Task<Dictionary<string, int>> RestoreAsync(
        BackupPayload payload,
        bool replace,
        bool allowShrink = false,
        CancellationToken cancellationToken = default)
    {
        var hasData = await _db.Equipment.AnyAsync(cancellationToken) || await _db.Departments.AnyAsync(cancellationToken);
        if (hasData && !replace)
        {
            throw new InvalidOperationException("The database already holds data. Pass replace=true to overwrite it.");
        }

        // A backup taken while the site was serving almost nothing looks exactly like a backup of
        // the register, and restoring it would wipe the register. Say so, and make the caller say
        // it meant it.
        if (hasData && !allowShrink)
        {
            var current = await _db.Equipment.CountAsync(cancellationToken);
            var incoming = payload.Equipment.Count;

            if (current >= 20 && incoming < current / 2)
            {
                throw new InvalidOperationException(
                    $"This backup holds {incoming} devices and the register holds {current}. "
                    + "Restoring it would replace the register with a much smaller one. Confirm that this is what you mean.");
            }
        }

        // One transaction: a restore that fails halfway must leave the database as it was, not empty.
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        // The backup brings its own audit trail; the automatic one would collide with it and with
        // the identifiers it carries.
        _db.SuppressAudit = true;

        if (hasData)
        {
            _db.AuditEntries.RemoveRange(_db.AuditEntries);
            _db.InspectionReadings.RemoveRange(_db.InspectionReadings);
            _db.InspectionSignatures.RemoveRange(_db.InspectionSignatures);
            _db.Set<Miyar.Domain.Entities.CertificateTemplateSignature>().RemoveRange(_db.Set<Miyar.Domain.Entities.CertificateTemplateSignature>());
            _db.Inspections.RemoveRange(_db.Inspections);
            _db.FaultReports.RemoveRange(_db.FaultReports);
            _db.Equipment.RemoveRange(_db.Equipment);
            _db.Users.RemoveRange(_db.Users);
            _db.Departments.RemoveRange(_db.Departments);
            _db.AppSettings.RemoveRange(_db.AppSettings);
            _db.CertificateTemplates.RemoveRange(_db.CertificateTemplates);
            _db.ReferenceStandards.RemoveRange(_db.ReferenceStandards);
            _db.DeviceTypeSettings.RemoveRange(_db.DeviceTypeSettings);
            await _db.SaveChangesAsync(cancellationToken);

            // The deleted rows still sit in the change tracker holding their keys, and the backup
            // reuses those keys (it was taken from this very table). Without clearing it, adding
            // the backup's rows fails as a duplicate-key conflict on the tracker itself.
            _db.ChangeTracker.Clear();
        }

        // Navigations are dropped: the backup holds the rows, and re-attaching whole graphs makes
        // the same department look like two different entities.
        foreach (var device in payload.Equipment)
        {
            device.Department = null;
        }

        foreach (var inspection in payload.Inspections)
        {
            inspection.Equipment = null;
            inspection.Department = null;
        }

        foreach (var user in payload.Users)
        {
            user.Department = null;
        }

        foreach (var reading in payload.InspectionReadings)
        {
            reading.Inspection = null;
        }

        foreach (var signature in payload.InspectionSignatures)
        {
            signature.Inspection = null;
        }

        foreach (var slot in payload.CertificateTemplateSignatures)
        {
            slot.CertificateTemplate = null;
        }

        // A department points at its reference standard and the standard points back at the
        // department, so they cannot be inserted in the same save. The department goes in without
        // its standard, the standards follow, and the link is set afterwards - same rows, same ids.
        var departmentStandards = payload.Departments.ToDictionary(d => d.Id, d => d.ReferenceStandardId);
        foreach (var department in payload.Departments)
        {
            department.ReferenceStandardId = null;
        }

        _db.Departments.AddRange(payload.Departments);
        _db.Users.AddRange(payload.Users);
        _db.Equipment.AddRange(payload.Equipment);
        _db.Inspections.AddRange(payload.Inspections);
        _db.FaultReports.AddRange(payload.FaultReports);
        _db.AuditEntries.AddRange(payload.AuditEntries);
        _db.AppSettings.AddRange(payload.AppSettings);
        _db.CertificateTemplates.AddRange(payload.CertificateTemplates);
        _db.DeviceTypeSettings.AddRange(payload.DeviceTypeSettings);
        _db.InspectionReadings.AddRange(payload.InspectionReadings);
        _db.InspectionSignatures.AddRange(payload.InspectionSignatures);
        _db.Set<Miyar.Domain.Entities.CertificateTemplateSignature>().AddRange(payload.CertificateTemplateSignatures);
        await _db.SaveChangesAsync(cancellationToken);

        _db.ReferenceStandards.AddRange(payload.ReferenceStandards);
        await _db.SaveChangesAsync(cancellationToken);

        foreach (var department in payload.Departments)
        {
            if (departmentStandards.TryGetValue(department.Id, out var standardId) && standardId is not null)
            {
                department.ReferenceStandardId = standardId;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        _db.SuppressAudit = false;

        return payload.Counts();
    }

    private void ApplyRetention()
    {
        var keep = _options.Retention < 1 ? 1 : _options.Retention;
        foreach (var file in Directory.GetFiles(_directory, "miyar-backup-*.json.gz")
                     .Select(f => new FileInfo(f))
                     .Where(f => !IsProtected(f.Name))
                     .OrderByDescending(f => f.LastWriteTimeUtc)
                     .Skip(keep))
        {
            try
            {
                file.Delete();
            }
            catch (IOException)
            {
                // A file in use is retried on the next run; it is not worth failing the backup.
            }
        }
    }
}

/// <summary>The nightly job. The solution has no scheduler, so this is the scheduler.</summary>
public class NightlyBackupService : BackgroundService
{
    /// <summary>
    /// How old the newest file may be before another is written. The same figure drives the check
    /// at startup and the hourly check in the loop, so there is one rule in the code rather than
    /// two: a backup is never much more than an hour older than this.
    /// </summary>
    private static readonly TimeSpan MaxAge = TimeSpan.FromHours(6);

    /// <summary>How often the loop asks whether a backup is due. Asking is not writing.</summary>
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopes;
    private readonly IOptions<BackupOptions> _options;
    private readonly ILogger<NightlyBackupService> _logger;

    public NightlyBackupService(IServiceScopeFactory scopes, IOptions<BackupOptions> options, ILogger<NightlyBackupService> logger)
    {
        _scopes = scopes;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Value.Enabled)
        {
            _logger.LogInformation("Nightly backup is disabled by configuration");
            return;
        }

        // A process that was unloaded overnight never fired the job. Catch up on the way up.
        try
        {
            using var catchUpScope = _scopes.CreateScope();
            var catchUp = catchUpScope.ServiceProvider.GetRequiredService<BackupService>();
            await catchUp.CreateIfDueAsync(MaxAge, stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Startup catch-up backup failed; the nightly loop continues");
        }

        // The backup heals itself on staleness instead of waiting for a clock time. A fixed hour is
        // a promise the process can silently break: restarted a minute after it - which is exactly
        // what happened on 23 December, when the host recycled the app at 01:50 - the old loop
        // worked out its next run as the same hour tomorrow and the night was gone. This loop asks
        // once an hour whether the newest file is older than MaxAge, and writes only when it is, so
        // any restart catches up on its first check and the file count stays where retention expects.
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(CheckInterval, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                return;
            }

            try
            {
                using var scope = _scopes.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<BackupService>();
                await service.CreateIfDueAsync(MaxAge, stoppingToken);
            }
            catch (Exception ex)
            {
                // Never let one failed check kill the job; log it and look again in an hour.
                _logger.LogError(ex, "Automatic backup check failed");
            }
        }
    }
}

public class BackupPayload
{
    public int FormatVersion { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public List<Miyar.Domain.Entities.Department> Departments { get; set; } = new();
    public List<Miyar.Domain.Entities.User> Users { get; set; } = new();
    public List<Miyar.Domain.Entities.Equipment> Equipment { get; set; } = new();
    public List<Miyar.Domain.Entities.Inspection> Inspections { get; set; } = new();
    public List<Miyar.Domain.Entities.FaultReport> FaultReports { get; set; } = new();
    public List<Miyar.Domain.Entities.AuditEntry> AuditEntries { get; set; } = new();
    public List<Miyar.Domain.Entities.AppSetting> AppSettings { get; set; } = new();

    // The measurements and the signatures are the certificate. A backup that carries the
    // inspection rows and not these restores a register of empty certificates, which is the worst
    // kind of complete-looking copy.
    public List<Miyar.Domain.Entities.InspectionReading> InspectionReadings { get; set; } = new();
    public List<Miyar.Domain.Entities.InspectionSignature> InspectionSignatures { get; set; } = new();
    public List<Miyar.Domain.Entities.CertificateTemplate> CertificateTemplates { get; set; } = new();
    public List<Miyar.Domain.Entities.CertificateTemplateSignature> CertificateTemplateSignatures { get; set; } = new();
    public List<Miyar.Domain.Entities.ReferenceStandard> ReferenceStandards { get; set; } = new();
    public List<Miyar.Domain.Entities.DeviceTypeSetting> DeviceTypeSettings { get; set; } = new();

    public Dictionary<string, int> Counts() => new(StringComparer.Ordinal)
    {
        ["Departments"] = Departments.Count,
        ["Users"] = Users.Count,
        ["Equipment"] = Equipment.Count,
        ["Inspections"] = Inspections.Count,
        ["FaultReports"] = FaultReports.Count,
        ["AuditEntries"] = AuditEntries.Count,
        ["AppSettings"] = AppSettings.Count,
        ["InspectionReadings"] = InspectionReadings.Count,
        ["InspectionSignatures"] = InspectionSignatures.Count,
        ["CertificateTemplates"] = CertificateTemplates.Count,
        ["CertificateTemplateSignatures"] = CertificateTemplateSignatures.Count,
        ["ReferenceStandards"] = ReferenceStandards.Count,
        ["DeviceTypeSettings"] = DeviceTypeSettings.Count
    };
}

/// <summary>Uncapped register export: a second copy of the devices that does not need the database.</summary>
public static class EquipmentCsv
{
    public static byte[] Build(IEnumerable<Miyar.Domain.Entities.Equipment> devices, IEnumerable<Miyar.Domain.Entities.Department> departments)
    {
        var byId = departments.ToDictionary(d => d.Id, d => d);
        var sb = new StringBuilder();

        sb.AppendLine(string.Join(',', new[]
        {
            "Id","DeviceCode","Label","PartNumber","SerialNumber","Department","DepartmentCode","ResponsibleName",
            "ResponsibleRegisterNumber","DeviceType","ClassificationCode","ActivityCode","RankCode","Unit","RangeFrom",
            "RangeTo","Accuracy","Resolution","AcceptanceCriteria","CalibrationLocation","IntervalMonths","PlanWeek",
            "PlanYear","CentreCode","LastCalibrationDate","LastReportDate","PurchaseDate","ServiceStartDate",
            "RepairState","RepairCode","CalibratingEngineer","NextDueAtUtc","IsOutOfService","SourcePage","SourceRow",
            "QrToken","CreatedAtUtc","UpdatedAtUtc"
        }));

        foreach (var e in devices.OrderBy(e => e.Id))
        {
            byId.TryGetValue(e.DepartmentId, out var department);
            sb.AppendLine(string.Join(',', new[]
            {
                e.Id.ToString(CultureInfo.InvariantCulture),
                Q(e.DeviceCode), Q(e.Label), Q(e.PartNumber), Q(e.SerialNumber),
                Q(department?.NameAr ?? ""), Q(department?.Code ?? ""),
                Q(e.ResponsibleName), Q(e.ResponsibleRegisterNumber), Q(e.DeviceType), Q(e.ClassificationCode),
                Q(e.ActivityCode), Q(e.RankCode), Q(e.Unit), N(e.RangeFrom), N(e.RangeTo), Q(e.Accuracy),
                Q(e.Resolution), Q(e.AcceptanceCriteria), Q(e.CalibrationLocation),
                e.IntervalMonths?.ToString(CultureInfo.InvariantCulture) ?? "",
                e.PlanWeek?.ToString(CultureInfo.InvariantCulture) ?? "",
                e.PlanYear?.ToString(CultureInfo.InvariantCulture) ?? "",
                Q(e.CentreCode),
                D(e.LastCalibrationDate), D(e.LastReportDate), D(e.PurchaseDate), D(e.ServiceStartDate),
                Q(e.RepairState), Q(e.RepairCode), Q(e.CalibratingEngineer),
                e.NextDueAtUtc?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                e.IsOutOfService ? "true" : "false",
                e.SourcePage?.ToString(CultureInfo.InvariantCulture) ?? "",
                e.SourceRow?.ToString(CultureInfo.InvariantCulture) ?? "",
                Q(e.QrToken),
                e.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                e.UpdatedAtUtc?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) ?? ""
            }));
        }

        // A BOM so Excel opens Arabic in the right encoding on a Windows machine.
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private static string D(DateTime? value) => value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";

    private static string N(decimal? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "";

    private static string Q(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "";
        }

        var needsQuotes = value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r');
        return needsQuotes ? '"' + value.Replace("\"", "\"\"") + '"' : value;
    }
}
