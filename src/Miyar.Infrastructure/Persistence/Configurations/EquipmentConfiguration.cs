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
        // The register leaves model and serial empty for most devices, so neither is required
        // and neither is unique: an empty string repeated 400 times is not a duplicate device.
        builder.Property(e => e.PartNumber).HasMaxLength(80);
        builder.Property(e => e.SerialNumber).HasMaxLength(80);
        builder.Property(e => e.Range).HasMaxLength(60);
        builder.Property(e => e.Accuracy).HasMaxLength(60);
        builder.Property(e => e.DeviceCode).HasMaxLength(40);
        builder.Property(e => e.ResponsibleName).HasMaxLength(120);
        builder.Property(e => e.ResponsibleRegisterNumber).HasMaxLength(20);
        builder.Property(e => e.Unit).HasMaxLength(20);
        builder.Property(e => e.AcceptanceCriteria).HasMaxLength(60);
        builder.Property(e => e.Resolution).HasMaxLength(60);
        builder.Property(e => e.CentreCode).HasMaxLength(20);
        builder.Property(e => e.ClassificationCode).HasMaxLength(40);
        builder.Property(e => e.DeviceType).HasMaxLength(80);
        builder.Property(e => e.ActivityCode).HasMaxLength(40);
        builder.Property(e => e.RankCode).HasMaxLength(40);
        builder.Property(e => e.CalibrationLocation).HasMaxLength(120);
        builder.Property(e => e.RepairState).HasMaxLength(40);
        builder.Property(e => e.RepairCode).HasMaxLength(40);
        builder.Property(e => e.CalibratingEngineer).HasMaxLength(120);
        builder.Property(e => e.RangeFrom).HasPrecision(18, 6);
        builder.Property(e => e.RangeTo).HasPrecision(18, 6);
        builder.Property(e => e.ImagePath).HasMaxLength(300);
        builder.Property(e => e.QrToken).IsRequired().HasMaxLength(64);

        // The label is the device's own unique name, and the QR token resolves one device.
        // The serial is not unique any more: the register has none for most devices.
        builder.HasIndex(e => e.Label).IsUnique();
        builder.HasIndex(e => e.QrToken).IsUnique();

        // The register's business key. Not unique, because the register itself repeats it.
        builder.HasIndex(e => e.DeviceCode);

        // The "what needs calibration" screens filter and sort on these two columns.
        builder.HasIndex(e => new { e.DepartmentId, e.NextDueAtUtc });

        builder.HasOne(e => e.Department)
            .WithMany(d => d.Equipment)
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // The migration chain gave these two columns a database default of 0. The model declares
        // the same default so a database built from the model and one built from the migrations
        // carry the same schema - otherwise the two paths drift and only one of them is tested.
        builder.Property(e => e.Version).IsConcurrencyToken().HasDefaultValue(0);

        builder.Property(e => e.IsArchived).HasDefaultValue(false);

        // Every list, dashboard count and export filters on this, so it is indexed.
        builder.HasIndex(e => e.IsArchived);
    }
}
