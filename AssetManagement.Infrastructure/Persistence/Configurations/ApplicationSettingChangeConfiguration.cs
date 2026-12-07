using AssetManagement.Domain.Entities.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Persistence.Configurations;

public sealed class ApplicationSettingChangeConfiguration : IEntityTypeConfiguration<ApplicationSettingChange>
{
    public void Configure(EntityTypeBuilder<ApplicationSettingChange> builder)
    {
        builder.ToTable("ApplicationSettingChanges");

        builder.HasKey(change => change.Id);

        builder.Property(change => change.Id)
            .ValueGeneratedNever();

        builder.Property(change => change.Key)
            .HasMaxLength(ApplicationSetting.MaxKeyLength)
            .IsRequired();

        builder.Property(change => change.ChangedAtUtc)
            .IsRequired();

        builder.Property(change => change.ChangedByUserId)
            .IsRequired();

        builder.Property(change => change.ChangedByDisplayName)
            .HasMaxLength(200)
            .IsRequired();

        builder.HasIndex(change => change.ChangedAtUtc);

        builder.HasIndex(change => new { change.Key, change.ChangedAtUtc });
    }
}
