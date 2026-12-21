using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Persistence.Configurations;

public class ReferenceStandardConfiguration : IEntityTypeConfiguration<ReferenceStandard>
{
    public void Configure(EntityTypeBuilder<ReferenceStandard> builder)
    {
        builder.ToTable("ReferenceStandards");
        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(300);
        builder.Property(s => s.ModelType).HasMaxLength(200);
        builder.Property(s => s.SerialNumber).HasMaxLength(120);
        builder.Property(s => s.Range).HasMaxLength(120);
        builder.Property(s => s.Resolution).HasMaxLength(120);
        builder.Property(s => s.Uncertainty).HasPrecision(18, 6);
        builder.Property(s => s.UncertaintyUnit).HasMaxLength(40);
        builder.Property(s => s.Accuracy).HasPrecision(18, 6);
        builder.Property(s => s.AccuracyUnit).HasMaxLength(40);
        builder.Property(s => s.CertificateNumber).HasMaxLength(120);
        builder.Property(s => s.CalibratedBy).HasMaxLength(200);
        builder.Property(s => s.CalibratorAccreditation).HasMaxLength(120);

        // A standard is not deleted when its device leaves the register, and a lab is not deleted
        // when it changes hands: both links go null and the record keeps its own history.
        builder.HasOne(s => s.Equipment)
            .WithMany()
            .HasForeignKey(s => s.EquipmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(s => s.Department)
            .WithMany()
            .HasForeignKey(s => s.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
