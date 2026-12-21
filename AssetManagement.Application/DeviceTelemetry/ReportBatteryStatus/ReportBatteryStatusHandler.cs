using AssetManagement.Application.Assets;
using AssetManagement.Application.Common.Interfaces.Assets;
using AssetManagement.Application.Common.Interfaces.DeviceTelemetry;
using AssetManagement.Domain.Entities.DeviceTelemetry;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManagement.Application.DeviceTelemetry.ReportBatteryStatus;

/// <summary>
/// Stores a battery status report of the device agent app as a new reading of the asset
/// with the same serial number, and deletes the readings older than the retention period.
/// </summary>
public sealed class ReportBatteryStatusHandler
{
    private const int MaximumSerialNumberLength = 200;

    private readonly IAssetRepository _assetRepository;
    private readonly IAssetBatteryReadingRepository _readingRepository;
    private readonly IOptionsMonitor<DeviceTelemetryOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ReportBatteryStatusHandler> _logger;

    public ReportBatteryStatusHandler(
        IAssetRepository assetRepository,
        IAssetBatteryReadingRepository readingRepository,
        IOptionsMonitor<DeviceTelemetryOptions> options,
        TimeProvider timeProvider,
        ILogger<ReportBatteryStatusHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(assetRepository);
        ArgumentNullException.ThrowIfNull(readingRepository);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _assetRepository = assetRepository;
        _readingRepository = readingRepository;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <exception cref="ArgumentException">The serial number is missing, or a value is out of its valid range.</exception>
    /// <exception cref="AssetNotFoundException">No asset has the serial number.</exception>
    public async Task<ReportBatteryStatusResponse> HandleAsync(ReportBatteryStatusRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.SerialNumber))
        {
            throw new ArgumentException("The serial number is required.", nameof(request));
        }

        var serialNumber = request.SerialNumber.Trim();

        if (serialNumber.Length > MaximumSerialNumberLength)
        {
            throw new ArgumentException("The serial number is too long.", nameof(request));
        }

        var asset = await _assetRepository.GetBySerialNumberAsync(serialNumber, cancellationToken);

        if (asset is null)
        {
            _logger.LogWarning("Battery report for unknown serial number {SerialNumber}.", serialNumber);
            throw new AssetNotFoundException(serialNumber);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var reading = AssetBatteryReading.Create(asset.Id, request.RecordedAt?.UtcDateTime, now, ToValues(request));

        await _readingRepository.AddAsync(reading, cancellationToken);
        await _readingRepository.SaveChangesAsync(cancellationToken);

        var retentionDays = _options.CurrentValue.BatteryReadingRetentionDays;

        if (retentionDays > 0)
        {
            await _readingRepository.DeleteRecordedBeforeAsync(asset.Id, now.AddDays(-retentionDays), cancellationToken);
        }

        return new ReportBatteryStatusResponse(reading.Id, asset.Id, reading.RecordedAtUtc);
    }

    private static AssetBatteryReadingValues ToValues(ReportBatteryStatusRequest request) => new()
    {
        LevelPercent = request.LevelPercent,
        ChargingState = request.ChargingState ?? BatteryChargingState.Unknown,
        PowerSource = request.PowerSource ?? BatteryPowerSource.Unknown,
        Health = request.Health ?? BatteryHealth.Unknown,
        TemperatureCelsius = request.TemperatureCelsius,
        VoltageMillivolts = request.VoltageMillivolts,
        HealthPercent = request.HealthPercent,
        CycleCount = request.CycleCount,
        CycleCountSource = request.CycleCountSource,
        RatedCapacityMah = request.RatedCapacityMah,
        PresentCapacityMah = request.PresentCapacityMah,
        PresentChargeMah = request.PresentChargeMah,
        TotalCumulativeChargeMah = request.TotalCumulativeChargeMah,
        DecommissionStatus = request.DecommissionStatus,
        BatterySerialNumber = request.BatterySerialNumber,
        BatteryPartNumber = request.BatteryPartNumber,
        BatteryManufactureDate = request.BatteryManufactureDate,
        DeviceManufacturer = request.DeviceManufacturer,
        DeviceModel = request.DeviceModel,
        AgentVersion = request.AgentVersion
    };
}
