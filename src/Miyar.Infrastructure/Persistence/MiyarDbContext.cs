using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Domain.Common;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Persistence;

/// <summary>
/// The EF Core context. It implements the application's IApplicationDbContext,
/// so the layers above never reference EF Core types.
/// </summary>
public class MiyarDbContext : DbContext, IApplicationDbContext
{
    public MiyarDbContext(DbContextOptions<MiyarDbContext> options) : base(options)
    {
    }

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Equipment> Equipment => Set<Equipment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Every IEntityTypeConfiguration in this assembly is applied automatically,
        // so a new entity is configured in its own file, not in this growing method.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MiyarDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampAuditFields();
        return base.SaveChangesAsync(cancellationToken);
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
}
