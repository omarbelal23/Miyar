using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Persistence.Configurations;

public class InspectionConfiguration : IEntityTypeConfiguration<Inspection>
{
    public void Configure(EntityTypeBuilder<Inspection> builder)
    {
        builder.ToTable("Inspections");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.InspectorName).IsRequired().HasMaxLength(120);
        builder.Property(i => i.CertificateNumber).IsRequired().HasMaxLength(40);
        builder.Property(i => i.Notes).HasMaxLength(2000);

        // The certificate number is what a client quotes; it has to resolve exactly one row.
        builder.HasIndex(i => i.CertificateNumber).IsUnique();

        // The history of a device, newest first, is the most-read query in the app.
        builder.HasIndex(i => new { i.EquipmentId, i.InspectedAtUtc });
        builder.HasIndex(i => new { i.DepartmentId, i.InspectedAtUtc });

        // A certificate must never disappear because someone deleted the device. Deleting a
        // device that has history is refused in EquipmentService; the database refuses it too.
        builder.HasOne(i => i.Equipment)
            .WithMany(e => e.Inspections)
            .HasForeignKey(i => i.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Department)
            .WithMany()
            .HasForeignKey(i => i.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Inspector)
            .WithMany()
            .HasForeignKey(i => i.InspectorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // A computed convenience, not a column: the cancellation is the date.
        builder.Ignore(i => i.IsVoided);

        // Who cancelled it, kept as a link for the trail and as a frozen name for the paper.
        builder.Property(i => i.VoidedByName).HasMaxLength(120);
        builder.Property(i => i.VoidReason).HasMaxLength(500);
    }
}
