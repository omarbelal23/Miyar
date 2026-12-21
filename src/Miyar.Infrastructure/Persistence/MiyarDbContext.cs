using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Miyar.Application.Abstractions;
using Miyar.Application.Audit;
using Miyar.Domain.Common;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Persistence;

/// <summary>
/// The EF Core context. It implements the application's IApplicationDbContext, so the layers
/// above never reference EF Core types. It also writes the audit trail itself: logging lives
/// next to the only code that knows what actually changed, instead of in every service.
/// </summary>
public class MiyarDbContext : DbContext, IApplicationDbContext
{
    private readonly ICurrentUser? _currentUser;
    private bool _writingAudit;

    public MiyarDbContext(DbContextOptions<MiyarDbContext> options, ICurrentUser? currentUser = null)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<ReferenceStandard> ReferenceStandards => Set<ReferenceStandard>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Equipment> Equipment => Set<Equipment>();

    /// <summary>The SQL Server schema Miyar owns. Kept in one place so code and migrations agree.</summary>
    public const string SqlServerSchema = "miyar";

    public DbSet<Inspection> Inspections => Set<Inspection>();

    public DbSet<InspectionReading> InspectionReadings => Set<InspectionReading>();

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public DbSet<FaultReport> FaultReports => Set<FaultReport>();

    public DbSet<EmployeeComplaint> EmployeeComplaints => Set<EmployeeComplaint>();

    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

    /// <summary>One row per device type, holding the acceptance percentage that type inherits.</summary>
    public DbSet<DeviceTypeSetting> DeviceTypeSettings => Set<DeviceTypeSetting>();

    /// <summary>The printable certificate forms the lab uses, with the fields each one requires.</summary>
    public DbSet<CertificateTemplate> CertificateTemplates => Set<CertificateTemplate>();

    /// <summary>The signature blocks on one inspection, in the order the form prints them.</summary>
    public DbSet<InspectionSignature> InspectionSignatures => Set<InspectionSignature>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // SQL Server: Miyar's tables live in their own schema. The shared database also holds
        // another application's tables in dbo, so Miyar must not claim dbo. SQLite has no schemas.
        // Checked through the provider name, not Database.IsSqlServer(): the model is built
        // before a connection exists, and this must agree with the generated migration or EF
        // looks for its history table in dbo while the tables live in the miyar schema.
        if (Database.ProviderName?.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) == true)
        {
            modelBuilder.HasDefaultSchema(SqlServerSchema);
        }

        // Every IEntityTypeConfiguration in this assembly is applied automatically,
        // so a new entity is configured in its own file, not in this growing method.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MiyarDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    /// <summary>
    /// Set while a backup is being restored: the backup carries its own audit trail, and writing a
    /// fresh "added" row for every restored entity would both bury that trail and collide with the
    /// identifiers the backup already uses.
    /// </summary>
    public bool SuppressAudit { get; set; }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampAuditFields();

        var pending = _writingAudit || SuppressAudit
            ? new List<(EntityEntry Entry, AuditEntry Audit)>()
            : CollectAuditEntries();

        if (pending.Count == 0)
        {
            return await base.SaveChangesAsync(cancellationToken);
        }

        // The change and the audit row that records it are written inside one transaction, so a
        // crash between the two cannot leave a changed row with no trace of who changed it.
        // An added row only has its identity after the first save, hence the second pass.
        var ownsTransaction = Database.CurrentTransaction is null;
        var transaction = ownsTransaction ? await Database.BeginTransactionAsync(cancellationToken) : null;

        try
        {
            var affected = await base.SaveChangesAsync(cancellationToken);

            _writingAudit = true;
            try
            {
                foreach (var (entry, audit) in pending)
                {
                    audit.EntityId ??= (entry.Entity as BaseEntity)?.Id.ToString();
                    AuditEntries.Add(audit);
                }

                await base.SaveChangesAsync(cancellationToken);
            }
            finally
            {
                _writingAudit = false;
            }

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return affected;
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    private void StampAuditFields()
    {
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = now;
            }
        }
    }

    private List<(EntityEntry Entry, AuditEntry Audit)> CollectAuditEntries()
    {
        var now = DateTime.UtcNow;
        var result = new List<(EntityEntry, AuditEntry)>();

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is not BaseEntity entity || entry.State is EntityState.Unchanged or EntityState.Detached)
            {
                continue;
            }

            var action = entry.State switch
            {
                EntityState.Added => "Added",
                EntityState.Modified => "Modified",
                EntityState.Deleted => "Deleted",
                _ => null
            };

            if (action is null)
            {
                continue;
            }

            // A sign-in stamps LastLoginAtUtc on the user row. Logging that would bury the real
            // changes under one line per login, so a change that touches nothing else is skipped.
            if (entry.State == EntityState.Modified && OnlyLoginStampChanged(entry))
            {
                continue;
            }

            var summary = entry.State == EntityState.Modified
                ? DescribeChanges(entry)
                : DescribeEntity(entity);

            result.Add((entry, new AuditEntry
            {
                AtUtc = now,
                UserId = _currentUser?.UserId,
                UserEmail = _currentUser?.Username ?? _currentUser?.Email,
                Entity = entry.Metadata.ClrType.Name,
                EntityId = entry.State == EntityState.Added ? null : entity.Id.ToString(),
                Action = action,
                Summary = Truncate(summary, 1000)
            }));
        }

        return result;
    }

    /// <summary>Reads the name an entity is known by, so an audit line is readable on its own.</summary>
    private static string DescribeEntity(BaseEntity entity) => entity switch
    {
        Equipment e => string.IsNullOrWhiteSpace(e.SerialNumber) ? e.Label : $"{e.Label} · {e.SerialNumber}",
        Inspection i => $"{i.CertificateNumber} · جهاز {i.EquipmentId}",
        User u => u.Username,
        Department d => d.Code,
        _ => entity.GetType().Name
    };

    private static bool OnlyLoginStampChanged(EntityEntry entry) =>
        entry.Properties
            .Where(p => p.IsModified && !Equals(p.OriginalValue, p.CurrentValue))
            .All(p => p.Metadata.Name is "LastLoginAtUtc" or "UpdatedAtUtc");

    private static string DescribeChanges(EntityEntry entry)
    {
        // Archiving a department is one decision, so it is one sentence: the field-by-field diff
        // would print a timestamp, a flag and an "updated" stamp and read as machinery.
        if (entry.Entity is Department department && entry.State == EntityState.Modified)
        {
            var archived = entry.Property(nameof(Department.IsArchived));

            if (archived.IsModified && archived.CurrentValue is true)
            {
                return AuditText.Archived(department.NameAr, department.ArchivedAtUtc);
            }
        }

        var changes = new List<string>();

        foreach (var property in entry.Properties)
        {
            if (!property.IsModified || Equals(property.OriginalValue, property.CurrentValue))
            {
                continue;
            }

            // A password hash is not a readable change and has no business sitting in a log that
            // administrators read: record that it changed, never its value.
            if (property.Metadata.Name.Contains("Password", StringComparison.OrdinalIgnoreCase))
            {
                changes.Add($"{AuditText.Field(property.Metadata.Name)}: تغيّرت");
                continue;
            }

            changes.Add(AuditText.Change(property.Metadata.Name, property.OriginalValue, property.CurrentValue));
        }

        return changes.Count == 0 ? "لم يتغير أي حقل ظاهر" : string.Join("؛ ", changes);
    }

    private static string Truncate(string? text, int max)
    {
        text ??= string.Empty;
        return text.Length <= max ? text : text[..max];
    }
}
