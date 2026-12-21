using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Persistence.Configurations;

public class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AuditEntries");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.UserEmail).HasMaxLength(200);
        builder.Property(a => a.Entity).IsRequired().HasMaxLength(60);
        builder.Property(a => a.EntityId).HasMaxLength(40);
        builder.Property(a => a.Action).IsRequired().HasMaxLength(20);
        builder.Property(a => a.Summary).IsRequired().HasMaxLength(1000);
        builder.Property(a => a.CorrelationId).HasMaxLength(64);
        builder.Property(a => a.BatchId).HasMaxLength(60);
        builder.Property(a => a.BatchTitle).HasMaxLength(300);
        builder.HasIndex(a => a.BatchId);

        builder.HasIndex(a => a.AtUtc);
        builder.HasIndex(a => new { a.Entity, a.EntityId });
    }
}
