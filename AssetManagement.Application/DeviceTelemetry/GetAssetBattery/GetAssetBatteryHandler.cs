using AssetManagement.Application.Assets;
using AssetManagement.Application.Common.Authorization;
using AssetManagement.Application.Common.Interfaces.Assets;
using AssetManagement.Application.Common.Interfaces.DeviceTelemetry;
using AssetManagement.Domain.Entities.DeviceTelemetry;
using Microsoft.Extensions.Options;

namespace AssetManagement.Application.DeviceTelemetry.GetAssetBattery;

/// <summary>
/// Returns the battery data of an asset for the asset details page.
/// </summary>
/// <remarks>
/// Only the central roles (application administrator, hotline, central user) can see it; the
/// endpoint policy checks the role, and store-scoped users are rejected here as well.
/// </remarks>
public sealed class GetAssetBatteryHandler
{
    public const int DefaultDays = 90;
    public const int MaximumDays = 730;

    private readonly IAssetRepository _assetRepository;
    private readonly IAssetBatteryReadingRepository _readingRepository;
    private readonly IUserAccessScopeResolver _userAccessScopeResolver;
    private readonly IOptionsMonitor<DeviceTelemetryOptions> _options;
    private readonly TimeProvider _timeProvider;

    public GetAssetBatteryHandler(
        IAssetRepository assetRepository,
        IAssetBatteryReadingRepository readingRepository,
        IUserAccessScopeResolver userAccessScopeResolver,
        IOptionsMonitor<DeviceTelemetryOptions> options,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(assetRepository);
        ArgumentNullException.ThrowIfNull(readingRepository);
        ArgumentNullException.ThrowIfNull(userAccessScopeResolver);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _assetRepository = assetRepository;
        _readingRepository = readingRepository;
        _userAccessScopeResolver = userAccessScopeResolver;
        _options = options;
        _timeProvider = timeProvider;
    }

    /// <param name="days">The length of the daily series, 1–730 days back from today.</param>
    /// <exception cref="ArgumentException">The asset identifier is empty, or the number of days is out of range.</exception>
    /// <exception cref="AssetNotFoundException">The asset does not exist, or the user is store-scoped.</exception>
    public async Task<GetAssetBatteryResponse> HandleAsync(Guid assetId, int days = DefaultDays, CancellationToken cancellationToken = default)
    {
        if (assetId == Guid.Empty)
        {
            throw new ArgumentException("The asset identifier cannot be empty.", nameof(assetId));
        }

        if (days is < 1 or > MaximumDays)
        {
            throw new ArgumentException($"The number of days must be between 1 and {MaximumDays}.", nameof(days));
        }

        var accessScope = await _userAccessScopeResolver.ResolveAsync(cancellationToken);

        if (!accessScope.CanAccessAllStores)
        {
            throw new AssetNotFoundException(assetId);
        }

        var asset = await _assetRepository.GetByIdAsync(assetId, cancellationToken)
            ?? throw new AssetNotFoundException(assetId);

        var timeZone = ResolveTimeZone(_options.CurrentValue.TimeZoneId);
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, timeZone));
        var firstDay = today.AddDays(-(days - 1));
        var fromUtc = TimeZoneInfo.ConvertTimeToUtc(firstDay.ToDateTime(TimeOnly.MinValue), timeZone);

        var latest = await _readingRepository.GetLatestAsync(asset.Id, cancellationToken);
        var readings = await _readingRepository.GetRecordedSinceAsync(asset.Id, fromUtc, cancellationToken);

        var series = readings
            .GroupBy(reading => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(reading.RecordedAtUtc, timeZone)))
            .OrderBy(group => group.Key)
            .Select(ToDay)
            .ToList();

        return new GetAssetBatteryResponse(asset.Id, latest is null ? null : ToResponse(latest), series);
    }

    private static AssetBatteryDayResponse ToDay(IGrouping<DateOnly, AssetBatteryReading> day)
    {
        var ordered = day.OrderBy(reading => reading.RecordedAtUtc).ToList();
        var levels = ordered.Where(reading => reading.LevelPercent.HasValue).Select(reading => reading.LevelPercent!.Value).ToList();
        var temperatures = ordered.Where(reading => reading.TemperatureCelsius.HasValue).Select(reading => reading.TemperatureCelsius!.Value).ToList();

        return new AssetBatteryDayResponse(
            day.Key,
            ordered.Count,
            levels.Count > 0 ? levels.Min() : null,
            levels.Count > 0 ? levels.Max() : null,
            ordered.LastOrDefault(reading => reading.HealthPercent.HasValue)?.HealthPercent,
            ordered.LastOrDefault(reading => reading.CycleCount.HasValue)?.CycleCount,
            temperatures.Count > 0 ? temperatures.Max() : null);
    }

    private static AssetBatteryReadingResponse ToResponse(AssetBatteryReading reading) => new(
        reading.RecordedAtUtc,
        reading.ReceivedAtUtc,
        reading.LevelPercent,
        reading.ChargingState,
        reading.PowerSource,
        reading.Health,
        reading.TemperatureCelsius,
        reading.VoltageMillivolts,
        reading.HealthPercent,
        reading.CycleCount,
        reading.CycleCountSource,
        reading.RatedCapacityMah,
        reading.PresentCapacityMah,
        reading.PresentChargeMah,
        reading.DecommissionStatus,
        reading.BatterySerialNumber,
        reading.BatteryPartNumber,
        reading.BatteryManufactureDate,
        reading.DeviceManufacturer,
        reading.DeviceModel,
        reading.AgentVersion);

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return TimeZoneInfo.Utc;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
