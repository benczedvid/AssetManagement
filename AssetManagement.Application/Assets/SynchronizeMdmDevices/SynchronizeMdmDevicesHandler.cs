using AssetManagement.Application.Common.Interfaces.AssetHistories;
using AssetManagement.Application.Common.Interfaces.Assets;
using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Domain.Entities.AssetHistories;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Mdm;
using Microsoft.Extensions.Logging;

namespace AssetManagement.Application.Assets.SynchronizeMdmDevices;

/// <summary>
/// Matches every active asset to its MDM device, and copies the operating system data
/// (name and version) and the last check-in time of the device to the asset.
/// </summary>
/// <remarks>
/// Assets are matched by serial number, then by IMEI. When several MDM records match
/// (re-enrolled devices), the last synchronized one wins. A link whose device is gone is cleared.
///
/// Operating system changes are recorded in the asset history under a system user named after
/// the provider, for example "Intune szinkron". Empty MDM values never clear the stored data.
///
/// The repositories share the same scoped persistence context, so one save stores everything.
///
/// The outcome of every run (time, counts, or the error) is stored in the synchronization state of
/// the provider, which the Intune settings page shows. Only one run can be in progress at a time.
/// </remarks>
public sealed class SynchronizeMdmDevicesHandler
{
    /// <summary>
    /// The history action of the changes made by the synchronization.
    /// </summary>
    public const string HistoryAction = "MdmSynchronized";

    /// <summary>
    /// The user identifier recorded in the asset history for the synchronization.
    /// </summary>
    public static readonly Guid SystemUserId = new("6d646d00-5359-4e43-0000-000000000001");

    private const int MaximumOperatingSystemLength = 100;

    private readonly IMdmProvider _mdmProvider;
    private readonly IAssetRepository _assetRepository;
    private readonly IAssetMdmDeviceRepository _assetMdmDeviceRepository;
    private readonly IAssetHistoryRepository _assetHistoryRepository;
    private readonly IMdmSynchronizationStateRepository _stateRepository;
    private readonly MdmSynchronizationLock _synchronizationLock;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SynchronizeMdmDevicesHandler> _logger;

    public SynchronizeMdmDevicesHandler(
        IMdmProvider mdmProvider,
        IAssetRepository assetRepository,
        IAssetMdmDeviceRepository assetMdmDeviceRepository,
        IAssetHistoryRepository assetHistoryRepository,
        IMdmSynchronizationStateRepository stateRepository,
        MdmSynchronizationLock synchronizationLock,
        TimeProvider timeProvider,
        ILogger<SynchronizeMdmDevicesHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(mdmProvider);
        ArgumentNullException.ThrowIfNull(assetRepository);
        ArgumentNullException.ThrowIfNull(assetMdmDeviceRepository);
        ArgumentNullException.ThrowIfNull(assetHistoryRepository);
        ArgumentNullException.ThrowIfNull(stateRepository);
        ArgumentNullException.ThrowIfNull(synchronizationLock);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _mdmProvider = mdmProvider;
        _assetRepository = assetRepository;
        _assetMdmDeviceRepository = assetMdmDeviceRepository;
        _assetHistoryRepository = assetHistoryRepository;
        _stateRepository = stateRepository;
        _synchronizationLock = synchronizationLock;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <param name="startedBy">The name of the user who started the run, or null for the scheduled run.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="MdmProviderException">The MDM system could not be reached or refused the request.</exception>
    /// <exception cref="MdmSynchronizationAlreadyRunningException">Another synchronization is running.</exception>
    public async Task<SynchronizeMdmDevicesResult> HandleAsync(
        string? startedBy = null,
        CancellationToken cancellationToken = default)
    {
        if (!_mdmProvider.IsEnabled)
        {
            return new SynchronizeMdmDevicesResult(true, 0, 0, 0, 0);
        }

        using var runLock = _synchronizationLock.TryAcquire()
            ?? throw new MdmSynchronizationAlreadyRunningException();

        var state = await _stateRepository.GetForUpdateAsync(_mdmProvider.Name, cancellationToken);

        if (state is null)
        {
            state = MdmSynchronizationState.Create(_mdmProvider.Name);
            await _stateRepository.AddAsync(state, cancellationToken);
        }

        IReadOnlyList<MdmDevice> devices;

        try
        {
            devices = await _mdmProvider.GetAllDevicesAsync(cancellationToken);
        }
        catch (MdmProviderException exception)
        {
            // Nothing else has changed yet, so only the failure is saved.
            state.RegisterFailure(_timeProvider.GetUtcNow().UtcDateTime, startedBy, DescribeFailure(exception));
            await _stateRepository.SaveChangesAsync(cancellationToken);

            throw;
        }
        var devicesBySerialNumber = IndexLatest(devices, device => device.SerialNumber);
        var devicesByImei = IndexLatest(devices, device => device.Imei);

        var assets = await _assetRepository.GetAllActiveForUpdateAsync(cancellationToken);
        var links = (await _assetMdmDeviceRepository.GetAllForUpdateAsync(_mdmProvider.Name, cancellationToken))
            .ToDictionary(link => link.AssetId);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var userName = $"{_mdmProvider.Name} szinkron";
        var histories = new List<AssetHistory>();
        int linked = 0, unlinked = 0, updated = 0;

        foreach (var asset in assets)
        {
            var device = devicesBySerialNumber.GetValueOrDefault(Normalize(asset.SerialNumber)!)
                ?? (Normalize(asset.Imei) is { } imei ? devicesByImei.GetValueOrDefault(imei) : null);

            links.TryGetValue(asset.Id, out var link);

            if (device is null)
            {
                if (link?.DeviceId is not null)
                {
                    link.UnlinkDevice();
                    unlinked++;
                }

                continue;
            }

            if (link is null)
            {
                link = AssetMdmDevice.Create(asset.Id, _mdmProvider.Name);
                links[asset.Id] = link;
                await _assetMdmDeviceRepository.AddAsync(link, cancellationToken);
            }

            link.LinkDevice(device.DeviceId, device.DeviceName, device.OperatingSystem, now);
            linked++;

            // The check-in time changes on almost every run, so it is not recorded in the asset history.
            asset.UpdateLastCheckInTime(device.LastSyncAtUtc?.UtcDateTime);

            var previousOperatingSystem = asset.OperatingSystem;
            var previousVersion = asset.OperatingSystemVersion;

            if (!asset.UpdateOperatingSystem(
                    Truncate(device.OperatingSystem),
                    Truncate(device.OperatingSystemVersion)))
            {
                continue;
            }

            updated++;
            AddHistory(histories, asset, nameof(Asset.OperatingSystem), previousOperatingSystem, asset.OperatingSystem, userName, now);
            AddHistory(histories, asset, nameof(Asset.OperatingSystemVersion), previousVersion, asset.OperatingSystemVersion, userName, now);
        }

        if (histories.Count > 0)
        {
            await _assetHistoryRepository.AddRangeAsync(histories, cancellationToken);
        }

        var result = new SynchronizeMdmDevicesResult(false, devices.Count, linked, unlinked, updated);

        state.RegisterSuccess(
            _timeProvider.GetUtcNow().UtcDateTime,
            startedBy,
            result.MdmDeviceCount,
            result.LinkedAssetCount,
            result.UnlinkedAssetCount,
            result.UpdatedAssetCount);

        await _assetRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "MDM device synchronization through {Provider}: {DeviceCount} devices, {Linked} assets linked, {Unlinked} unlinked, {Updated} updated.",
            _mdmProvider.Name,
            result.MdmDeviceCount,
            result.LinkedAssetCount,
            result.UnlinkedAssetCount,
            result.UpdatedAssetCount);

        return result;
    }

    private string DescribeFailure(MdmProviderException exception) =>
        exception.StatusCode is { } statusCode
            ? $"A(z) {_mdmProvider.Name} elutasította a kérést (HTTP {statusCode})."
            : $"A(z) {_mdmProvider.Name} nem érhető el.";

    private static Dictionary<string, MdmDevice> IndexLatest(IEnumerable<MdmDevice> devices, Func<MdmDevice, string?> key) =>
        devices
            .Select(device => (Key: Normalize(key(device)), Device: device))
            .Where(entry => entry.Key is not null)
            .GroupBy(entry => entry.Key!, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderByDescending(entry => entry.Device.LastSyncAtUtc ?? DateTimeOffset.MinValue)
                    .First().Device,
                StringComparer.Ordinal);

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    private static string? Truncate(string? value)
    {
        var trimmed = value?.Trim();

        return trimmed is { Length: > MaximumOperatingSystemLength } ? trimmed[..MaximumOperatingSystemLength] : trimmed;
    }

    private static void AddHistory(
        List<AssetHistory> histories,
        Asset asset,
        string propertyName,
        string? oldValue,
        string? newValue,
        string userName,
        DateTime now)
    {
        if (string.Equals(oldValue, newValue, StringComparison.Ordinal))
        {
            return;
        }

        histories.Add(new AssetHistory(
            assetId: asset.Id,
            action: HistoryAction,
            propertyName: propertyName,
            oldValue: oldValue,
            newValue: newValue,
            changedByUserId: SystemUserId,
            changedByUserName: userName,
            changedAtUtc: now));
    }
}
