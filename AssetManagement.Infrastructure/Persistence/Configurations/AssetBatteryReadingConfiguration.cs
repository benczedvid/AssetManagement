using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.DeviceTelemetry;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Persistence.Configurations;

public sealed class AssetBatteryReadingConfiguration : IEntityTypeConfiguration<AssetBatteryReading>
{
    public void Configure(EntityTypeBuilder<AssetBatteryReading> builder)
    {
        builder.ToTable("AssetBatteryReadings");

        builder.HasKey(reading => reading.Id);
        builder.Property(reading => reading.Id).ValueGeneratedNever();

        builder.Property(reading => reading.ChargingState).HasConversion<string>().HasMaxLength(20);
        builder.Property(reading => reading.PowerSource).HasConversion<string>().HasMaxLength(20);
        builder.Property(reading => reading.Health).HasConversion<string>().HasMaxLength(20);
        builder.Property(reading => reading.CycleCountSource).HasConversion<string>().HasMaxLength(20);
        builder.Property(reading => reading.DecommissionStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(reading => reading.TemperatureCelsius).HasPrecision(4, 1);

        builder.Property(reading => reading.BatterySerialNumber).HasMaxLength(AssetBatteryReading.MaximumBatteryIdentifierLength);
        builder.Property(reading => reading.BatteryPartNumber).HasMaxLength(AssetBatteryReading.MaximumBatteryIdentifierLength);
        builder.Property(reading => reading.BatteryManufactureDate).HasMaxLength(AssetBatteryReading.MaximumBatteryIdentifierLength);
        builder.Property(reading => reading.DeviceManufacturer).HasMaxLength(AssetBatteryReading.MaximumTextLength);
        builder.Property(reading => reading.DeviceModel).HasMaxLength(AssetBatteryReading.MaximumTextLength);
        builder.Property(reading => reading.AgentVersion).HasMaxLength(AssetBatteryReading.MaximumTextLength);

        builder.HasOne<Asset>()
            .WithMany()
            .HasForeignKey(reading => reading.AssetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(reading => new { reading.AssetId, reading.RecordedAtUtc });
    }
}
