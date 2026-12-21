using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Persistence.Configurations;

public class EmployeeComplaintConfiguration : IEntityTypeConfiguration<EmployeeComplaint>
{
    public void Configure(EntityTypeBuilder<EmployeeComplaint> builder)
    {
        builder.ToTable("EmployeeComplaints");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Title).IsRequired().HasMaxLength(200);
        builder.Property(c => c.Details).IsRequired().HasMaxLength(2000);
        builder.Property(c => c.Resolution).HasMaxLength(2000);

        builder.HasIndex(c => new { c.UserId, c.ReportedAtUtc });

        // A complaint is a record about a person: deleting the person must not delete it silently.
        builder.HasOne(c => c.User)
            .WithMany(u => u.Complaints)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.ReportedBy)
            .WithMany()
            .HasForeignKey(c => c.ReportedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
