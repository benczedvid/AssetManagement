using AssetManagement.Domain.Entities.DeviceTelemetry;

namespace AssetManagement.Application.DeviceTelemetry.ReportBatteryStatus;

/// <summary>
/// A battery status report of the device agent app.
/// </summary>
/// <remarks>
/// The device is identified by its serial number, which the app receives from Intune
/// (managed app configuration, "Serial number" variable), because Android apps cannot read it themselves.
/// Every value except the serial number is optional: the app sends what the device reports.
/// </remarks>
/// <param name="SerialNumber">The serial number of the device; it must match the serial number of an asset.</param>
/// <param name="RecordedAt">When the device read the values. Missing or future values are replaced by the receive time.</param>
public sealed record ReportBatteryStatusRequest(
    string SerialNumber,
    DateTimeOffset? RecordedAt,
    int? LevelPercent,
    BatteryChargingState? ChargingState,
    BatteryPowerSource? PowerSource,
    BatteryHealth? Health,
    decimal? TemperatureCelsius,
    int? VoltageMillivolts,
    int? HealthPercent,
    int? CycleCount,
    BatteryCycleCountSource? CycleCountSource,
    int? RatedCapacityMah,
    int? PresentCapacityMah,
    int? PresentChargeMah,
    int? TotalCumulativeChargeMah,
    BatteryDecommissionStatus? DecommissionStatus,
    string? BatterySerialNumber,
    string? BatteryPartNumber,
    string? BatteryManufactureDate,
    string? DeviceManufacturer,
    string? DeviceModel,
    string? AgentVersion);
