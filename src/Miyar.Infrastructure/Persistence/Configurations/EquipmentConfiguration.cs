using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Persistence.Configurations;

public class EquipmentConfiguration : IEntityTypeConfiguration<Equipment>
{
    public void Configure(EntityTypeBuilder<Equipment> builder)
    {
        builder.ToTable("Equipment");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Label).IsRequired().HasMaxLength(40);
        builder.Property(e => e.PartNumber).IsRequired().HasMaxLength(80);
        builder.Property(e => e.SerialNumber).IsRequired().HasMaxLength(80);
        builder.Property(e => e.Range).IsRequired().HasMaxLength(60);
        builder.Property(e => e.Accuracy).IsRequired().HasMaxLength(60);
        builder.Property(e => e.ImagePath).HasMaxLength(300);
        builder.Property(e => e.QrToken).IsRequired().HasMaxLength(64);

        // Three natural keys. The QR token is unique too, because a scan must resolve one device.
        builder.HasIndex(e => e.Label).IsUnique();
        builder.HasIndex(e => e.SerialNumber).IsUnique();
        builder.HasIndex(e => e.QrToken).IsUnique();

        // The "what needs calibration" screens filter and sort on these two columns.
        builder.HasIndex(e => new { e.DepartmentId, e.NextDueAtUtc });

        builder.HasOne(e => e.Department)
            .WithMany(d => d.Equipment)
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
