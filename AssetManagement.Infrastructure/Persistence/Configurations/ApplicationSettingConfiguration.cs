using AssetManagement.Domain.Entities.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Persistence.Configurations;

public sealed class ApplicationSettingConfiguration : IEntityTypeConfiguration<ApplicationSetting>
{
    public void Configure(EntityTypeBuilder<ApplicationSetting> builder)
    {
        builder.ToTable("ApplicationSettings");

        builder.HasKey(setting => setting.Key);

        builder.Property(setting => setting.Key)
            .HasMaxLength(ApplicationSetting.MaxKeyLength)
            .ValueGeneratedNever();

        builder.Property(setting => setting.Value);

        builder.Property(setting => setting.UpdatedAtUtc)
            .IsRequired();

        builder.Property(setting => setting.UpdatedByDisplayName)
            .HasMaxLength(200);
    }
}
