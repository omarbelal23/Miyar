using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Persistence.Configurations;

public class FaultReportConfiguration : IEntityTypeConfiguration<FaultReport>
{
    public void Configure(EntityTypeBuilder<FaultReport> builder)
    {
        builder.ToTable("FaultReports");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.ReportedByName).IsRequired().HasMaxLength(120);
        builder.Property(f => f.Description).IsRequired().HasMaxLength(2000);
        builder.Property(f => f.Severity).IsRequired().HasMaxLength(20);
        builder.Property(f => f.ClosedByName).HasMaxLength(120);
        builder.Property(f => f.Resolution).HasMaxLength(2000);

        builder.HasIndex(f => new { f.DepartmentId, f.IsClosed, f.ReportedAtUtc });
        builder.HasIndex(f => f.EquipmentId);

        // Same rule as inspections: a fault report is a record, not a child of the device.
        builder.HasOne(f => f.Equipment)
            .WithMany()
            .HasForeignKey(f => f.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.Department)
            .WithMany()
            .HasForeignKey(f => f.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.ReportedBy)
            .WithMany()
            .HasForeignKey(f => f.ReportedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.ClosedBy)
            .WithMany()
            .HasForeignKey(f => f.ClosedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
