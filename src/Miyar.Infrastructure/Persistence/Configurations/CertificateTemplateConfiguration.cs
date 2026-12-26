using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Persistence.Configurations;

public sealed class CertificateTemplateConfiguration : IEntityTypeConfiguration<CertificateTemplate>
{
    public void Configure(EntityTypeBuilder<CertificateTemplate> builder)
    {
        builder.Property(t => t.Code).IsRequired().HasMaxLength(40);
        builder.Property(t => t.Name).IsRequired().HasMaxLength(160);
        builder.Property(t => t.AccreditationBody).HasMaxLength(60);
        builder.Property(t => t.AccreditationNumber).HasMaxLength(60);
        builder.Property(t => t.FooterText).HasMaxLength(1200);
        builder.Property(t => t.DefaultProcedure).HasMaxLength(60);
        builder.Property(t => t.ToleranceBasis).IsRequired().HasMaxLength(60);
        builder.HasIndex(t => t.Code).IsUnique();

        // The two forms the lab actually uses, seeded as data: their numbers, their accreditation
        // line, their default procedure and the fields each one requires. No name, date or job
        // value from the sample workbook is anywhere in here.
        var seeded = new DateTime(2026, 12, 21, 0, 0, 0, DateTimeKind.Utc);

        builder.HasData(
            new CertificateTemplate
            {
                Id = 1,
                Code = "F/AD.P/11/03",
                Name = "شهادة معايرة معتمدة (EGAC)",
                AccreditationBody = "EGAC",
                AccreditationNumber = "040513/1",
                FooterText = "This certificate is issued in accordance with the requirements of the Egyptian Accreditation Council (EGAC). It provides traceability of measurement to recognised national standards and to units of measurement realised at the national laboratories. This certificate may not be reproduced other than in full, except with the prior written approval of the issuing laboratory.",
                DefaultProcedure = "Tech.P/17",
                SignatureSlots = 3,
                RequiresTwoRuns = true,
                RequiresDrift = true,
                RequiresUncertaintyBudget = true,
                EnvironmentMode = 2,
                ToleranceBasis = "accuracy_class_fs",
                IsActive = true,
                CreatedAtUtc = seeded
            },
            new CertificateTemplate
            {
                Id = 2,
                Code = "F/AD.P/11/01",
                // The ISO suffix is not the lab's own: its sheet is titled "Certificate of Calibration".
                // DEBT: the seed still carries the historic name because this value is part of the model
                // snapshot, and changing it without a migration makes EF refuse to start ("pending model
                // changes"). StartupRepairs renames it on every start, a fresh database included. The day a
                // database is created with the startup repairs skipped, the suffix comes back - clear the
                // debt by folding the new name into a migration when the next schema change is made.
                Name = "شهادة معايرة غير معتمدة (ISO 17025)",
                AccreditationBody = "ISO 17025",
                AccreditationNumber = null,
                FooterText = "This certificate is issued in accordance with the requirements of ISO 17025. It provides traceability of measurement to recognised national standards and to units of measurement realised at the national laboratories. This certificate may not be reproduced other than in full, except with the prior written approval of the issuing laboratory.",
                DefaultProcedure = "Tech.P/20",
                SignatureSlots = 2,
                RequiresTwoRuns = false,
                RequiresDrift = false,
                RequiresUncertaintyBudget = false,
                EnvironmentMode = 1,
                ToleranceBasis = "accuracy_class_fs",
                IsActive = true,
                CreatedAtUtc = seeded
            },
            new CertificateTemplate
            {
                Id = 3,
                Code = "N/523/4-A",
                Name = "شهادة معايرة داخلية",
                AccreditationBody = null,
                AccreditationNumber = null,
                FooterText = null,
                DefaultProcedure = null,
                SignatureSlots = 1,
                RequiresTwoRuns = false,
                RequiresDrift = false,
                RequiresUncertaintyBudget = false,
                EnvironmentMode = 1,
                ToleranceBasis = "none",
                IsActive = true,
                CreatedAtUtc = seeded
            });

        builder.HasMany(t => t.Signatures)
            .WithOne(s => s.CertificateTemplate!)
            .HasForeignKey(s => s.CertificateTemplateId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CertificateTemplateSignatureConfiguration : IEntityTypeConfiguration<CertificateTemplateSignature>
{
    public void Configure(EntityTypeBuilder<CertificateTemplateSignature> builder)
    {
        var seeded = new DateTime(2026, 12, 21, 0, 0, 0, DateTimeKind.Utc);

        builder.HasData(
            new CertificateTemplateSignature { Id = 1, CertificateTemplateId = 1, Slot = 1, Role = "Calibrated by", Position = "Lab Technician", IsRequired = true, CreatedAtUtc = seeded },
            new CertificateTemplateSignature { Id = 2, CertificateTemplateId = 1, Slot = 2, Role = "Reviewed by", Position = "Lab Section Head", IsRequired = true, CreatedAtUtc = seeded },
            new CertificateTemplateSignature { Id = 3, CertificateTemplateId = 1, Slot = 3, Role = "Approved by", Position = "Lab Technical Manager", IsRequired = true, CreatedAtUtc = seeded },
            new CertificateTemplateSignature { Id = 4, CertificateTemplateId = 2, Slot = 1, Role = "Calibrated by", Position = "Lab Technician", IsRequired = true, CreatedAtUtc = seeded },
            new CertificateTemplateSignature { Id = 5, CertificateTemplateId = 2, Slot = 2, Role = "Approved by", Position = "Lab Section Head", IsRequired = true, CreatedAtUtc = seeded },
            new CertificateTemplateSignature { Id = 6, CertificateTemplateId = 3, Slot = 1, Role = "Calibrated by", Position = "Lab Technician", IsRequired = true, CreatedAtUtc = seeded });


        builder.Property(s => s.Role).IsRequired().HasMaxLength(60);
        builder.Property(s => s.Position).HasMaxLength(80);
    }
}
