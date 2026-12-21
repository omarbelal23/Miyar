using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Persistence.Configurations;

public class InspectionReadingConfiguration : IEntityTypeConfiguration<InspectionReading>
{
    public void Configure(EntityTypeBuilder<InspectionReading> builder)
    {
        builder.ToTable("InspectionReadings");
        builder.Property(r => r.Point).IsRequired().HasMaxLength(60);
        builder.Property(r => r.Unit).HasMaxLength(20);

        builder.HasOne(r => r.Inspection)
            .WithMany(i => i.Readings)
            .HasForeignKey(r => r.InspectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(r => r.InspectionId);
    }
}
