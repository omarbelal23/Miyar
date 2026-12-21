using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Persistence.Configurations;

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("Departments");

        // The standard as a record of its own. The typed columns above stay untouched: this is an
        // additional pointer, and it goes null if the record is removed rather than deleting a lab.
        builder.HasOne(d => d.ReferenceStandard)
            .WithMany()
            .HasForeignKey(d => d.ReferenceStandardId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasKey(d => d.Id);

        builder.Property(d => d.NameAr).IsRequired().HasMaxLength(120);
        builder.Property(d => d.NameEn).IsRequired().HasMaxLength(120);
        builder.Property(d => d.Code).IsRequired().HasMaxLength(12);

        // The code is the business key used on labels and in reports, so it must be unique.
        builder.HasIndex(d => d.Code).IsUnique();
    }
}
