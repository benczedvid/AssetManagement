using AssetManagement.Domain.Entities.DeviceTelemetry;

namespace AssetManagement.Application.DeviceTelemetry.GetAssetBattery;

/// <summary>
/// The battery data of an asset: the latest reading and a daily series for the charts.
/// </summary>
/// <param name="Latest">The latest reading, or null when the device has not reported yet.</param>
/// <param name="Days">One point per day of the requested period that has readings, oldest first.</param>
public sealed record GetAssetBatteryResponse(
    Guid AssetId,
    AssetBatteryReadingResponse? Latest,
    IReadOnlyList<AssetBatteryDayResponse> Days);

public sealed record AssetBatteryReadingResponse(
    DateTime RecordedAtUtc,
    DateTime ReceivedAtUtc,
    int? LevelPercent,
    BatteryChargingState ChargingState,
    BatteryPowerSource PowerSource,
    BatteryHealth Health,
    decimal? TemperatureCelsius,
    int? VoltageMillivolts,
    int? HealthPercent,
    int? CycleCount,
    BatteryCycleCountSource? CycleCountSource,
    int? RatedCapacityMah,
    int? PresentCapacityMah,
    int? PresentChargeMah,
    BatteryDecommissionStatus? DecommissionStatus,
    string? BatterySerialNumber,
    string? BatteryPartNumber,
    string? BatteryManufactureDate,
    string? DeviceManufacturer,
    string? DeviceModel,
    string? AgentVersion);

/// <summary>
/// The battery data of one day (in the configured time zone).
/// </summary>
/// <param name="HealthPercent">The last health percentage of the day, if the battery reports it.</param>
/// <param name="CycleCount">The last cycle count of the day, if known.</param>
public sealed record AssetBatteryDayResponse(
    DateOnly Date,
    int ReadingCount,
    int? MinimumLevelPercent,
    int? MaximumLevelPercent,
    int? HealthPercent,
    int? CycleCount,
    decimal? MaximumTemperatureCelsius);
