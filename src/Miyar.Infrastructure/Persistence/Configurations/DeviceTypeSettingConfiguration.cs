using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Persistence.Configurations;

public sealed class DeviceTypeSettingConfiguration : IEntityTypeConfiguration<DeviceTypeSetting>
{
    public void Configure(EntityTypeBuilder<DeviceTypeSetting> builder)
    {
        builder.Property(t => t.Name).IsRequired().HasMaxLength(200);
        builder.Property(t => t.DisplayName).IsRequired().HasMaxLength(200);
        builder.Property(t => t.EnglishName).HasMaxLength(200);

        // One row per type: the normalized name is the key the register's own wording resolves to.
        builder.HasIndex(t => t.Name).IsUnique();
    }
}
