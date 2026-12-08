using AssetManagement.Application.Common.Authorization;
using AssetManagement.Application.Common.Interfaces.Assets;
using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Mdm;
using Microsoft.Extensions.Logging;

namespace AssetManagement.Application.Assets.RingAssetDevice;

/// <summary>
/// Rings the device of an asset through the configured MDM system, so that it can be found.
/// </summary>
/// <remarks>
/// Anyone who can see the asset can ring it: store-scoped users only the assets of their own store.
///
/// The device is looked up in the MDM system by the serial number of the asset, then by its IMEI,
/// and the link is stored so that later requests use the MDM device identifier directly.
/// When the linked device no longer exists in the MDM system, it is looked up again.
///
/// Every request is recorded on the device link (time, user, outcome, message), whatever its outcome.
/// Business outcomes (not configured, not found, not supported, MDM error) are returned in the
/// response instead of being thrown, so the client can show the message.
/// </remarks>
public sealed class RingAssetDeviceHandler
{
    private readonly IAssetRepository _assetRepository;
    private readonly IAssetMdmDeviceRepository _assetMdmDeviceRepository;
    private readonly IUserAccessScopeResolver _userAccessScopeResolver;
    private readonly ICurrentApplicationUserResolver _currentApplicationUserResolver;
    private readonly IMdmProvider _mdmProvider;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RingAssetDeviceHandler> _logger;

    public RingAssetDeviceHandler(
        IAssetRepository assetRepository,
        IAssetMdmDeviceRepository assetMdmDeviceRepository,
        IUserAccessScopeResolver userAccessScopeResolver,
        ICurrentApplicationUserResolver currentApplicationUserResolver,
        IMdmProvider mdmProvider,
        TimeProvider timeProvider,
        ILogger<RingAssetDeviceHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(assetRepository);
        ArgumentNullException.ThrowIfNull(assetMdmDeviceRepository);
        ArgumentNullException.ThrowIfNull(userAccessScopeResolver);
        ArgumentNullException.ThrowIfNull(currentApplicationUserResolver);
        ArgumentNullException.ThrowIfNull(mdmProvider);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _assetRepository = assetRepository;
        _assetMdmDeviceRepository = assetMdmDeviceRepository;
        _userAccessScopeResolver = userAccessScopeResolver;
        _currentApplicationUserResolver = currentApplicationUserResolver;
        _mdmProvider = mdmProvider;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    /// Rings the device of the asset.
    /// </summary>
    /// <exception cref="ArgumentException">The asset identifier is empty.</exception>
    /// <exception cref="AssetNotFoundException">
    /// The asset does not exist, or it is not in the store of a store-scoped user.
    /// </exception>
    public async Task<RingAssetDeviceResponse> HandleAsync(Guid assetId, CancellationToken cancellationToken = default)
    {
        if (assetId == Guid.Empty)
        {
            throw new ArgumentException("The asset identifier cannot be empty.", nameof(assetId));
        }

        var asset = await GetAccessibleAssetAsync(assetId, cancellationToken);
        var currentUser = await _currentApplicationUserResolver.ResolveAsync(cancellationToken);

        if (!_mdmProvider.IsEnabled)
        {
            return new RingAssetDeviceResponse(
                asset.Id,
                _mdmProvider.Name,
                MdmRingOutcome.NotConfigured,
                RingMessages.NotConfigured,
                DeviceName: null,
                OperatingSystem: null,
                _timeProvider.GetUtcNow().UtcDateTime);
        }

        var link = await _assetMdmDeviceRepository.GetForUpdateAsync(asset.Id, _mdmProvider.Name, cancellationToken);

        if (link is null)
        {
            link = AssetMdmDevice.Create(asset.Id, _mdmProvider.Name);
            await _assetMdmDeviceRepository.AddAsync(link, cancellationToken);
        }

        var (outcome, message, device) = await RingAsync(asset, link, cancellationToken);
        var requestedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

        link.RecordRing(outcome, message, currentUser.Id, currentUser.DisplayName, requestedAtUtc);
        await _assetMdmDeviceRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Ring request for asset {AssetId} through {Provider} by user {UserId}: {Outcome}.",
            asset.Id,
            _mdmProvider.Name,
            currentUser.Id,
            outcome);

        return new RingAssetDeviceResponse(
            asset.Id,
            _mdmProvider.Name,
            outcome,
            message,
            device?.DeviceName ?? link.DeviceName,
            device?.OperatingSystem ?? link.OperatingSystem,
            requestedAtUtc);
    }

    private async Task<(MdmRingOutcome Outcome, string Message, MdmDevice? Device)> RingAsync(
        Asset asset,
        AssetMdmDevice link,
        CancellationToken cancellationToken)
    {
        try
        {
            var device = await ResolveDeviceAsync(asset, link, cancellationToken);

            if (device is null)
            {
                return (MdmRingOutcome.DeviceNotFound, RingMessages.DeviceNotFound, null);
            }

            if (device.RingAvailability != MdmRingAvailability.Available)
            {
                return (MdmRingOutcome.NotSupported, RingMessages.NotSupported(device.RingAvailability), device);
            }

            try
            {
                await _mdmProvider.RingDeviceAsync(device.DeviceId, cancellationToken);
            }
            catch (MdmDeviceNotFoundException)
            {
                link.UnlinkDevice();

                return (MdmRingOutcome.DeviceNotFound, RingMessages.DeviceNotFound, null);
            }

            return (MdmRingOutcome.Sent, RingMessages.Sent(device.DeviceName), device);
        }
        catch (MdmProviderException exception)
        {
            _logger.LogWarning(
                exception,
                "The MDM provider {Provider} failed to ring asset {AssetId} (status {StatusCode}).",
                _mdmProvider.Name,
                asset.Id,
                exception.StatusCode);

            return (MdmRingOutcome.Failed, RingMessages.Failed(exception.StatusCode), null);
        }
    }

    /// <summary>
    /// Returns the linked device, or looks it up again when there is no link or the linked device is gone.
    /// </summary>
    private async Task<MdmDevice?> ResolveDeviceAsync(Asset asset, AssetMdmDevice link, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        MdmDevice? device = null;

        if (link.DeviceId is not null)
        {
            device = await _mdmProvider.GetDeviceAsync(link.DeviceId, cancellationToken);
        }

        device ??= await _mdmProvider.FindDeviceAsync(new MdmDeviceLookup(asset.SerialNumber, asset.Imei), cancellationToken);

        if (device is null)
        {
            link.UnlinkDevice();

            return null;
        }

        link.LinkDevice(device.DeviceId, device.DeviceName, device.OperatingSystem, now);

        return device;
    }

    private async Task<Asset> GetAccessibleAssetAsync(Guid assetId, CancellationToken cancellationToken)
    {
        var accessScope = await _userAccessScopeResolver.ResolveAsync(cancellationToken);

        Asset? asset;

        if (accessScope.CanAccessAllStores)
        {
            asset = await _assetRepository.GetByIdAsync(assetId, cancellationToken);
        }
        else
        {
            if (!accessScope.StoreId.HasValue)
            {
                throw new InvalidOperationException("The current user does not have a valid store assignment.");
            }

            asset = await _assetRepository.GetByIdAndStoreIdAsync(assetId, accessScope.StoreId.Value, cancellationToken);
        }

        return asset ?? throw new AssetNotFoundException(assetId);
    }
}
