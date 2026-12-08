using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Mdm;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Persistence.Configurations;

public sealed class AssetMdmDeviceConfiguration : IEntityTypeConfiguration<AssetMdmDevice>
{
    public void Configure(EntityTypeBuilder<AssetMdmDevice> builder)
    {
        builder.ToTable("AssetMdmDevices");

        builder.HasKey(device => device.Id);
        builder.Property(device => device.Id).ValueGeneratedNever();

        builder.Property(device => device.Provider).HasMaxLength(AssetMdmDevice.MaximumProviderLength).IsRequired();
        builder.Property(device => device.DeviceId).HasMaxLength(AssetMdmDevice.MaximumDeviceIdLength);
        builder.Property(device => device.DeviceName).HasMaxLength(AssetMdmDevice.MaximumDeviceNameLength);
        builder.Property(device => device.OperatingSystem).HasMaxLength(AssetMdmDevice.MaximumOperatingSystemLength);
        builder.Property(device => device.LastRingRequestedByUserName).HasMaxLength(AssetMdmDevice.MaximumUserNameLength);
        builder.Property(device => device.LastRingMessage).HasMaxLength(AssetMdmDevice.MaximumMessageLength);
        builder.Property(device => device.LastRingOutcome).HasConversion<string>().HasMaxLength(50);

        builder.HasOne<Asset>()
            .WithMany()
            .HasForeignKey(device => device.AssetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(device => new { device.AssetId, device.Provider }).IsUnique();
    }
}
