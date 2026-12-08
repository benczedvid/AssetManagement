using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Application.Common.Interfaces.Users;
using Microsoft.Extensions.Logging;

namespace AssetManagement.Application.Assets.SynchronizeMdmDevices;

/// <summary>
/// Runs the MDM device synchronization now, on request of the current user ("Szinkronizálás most").
/// It is the same synchronization as the daily one.
/// </summary>
/// <remarks>
/// An MDM error does not fail the request: it is stored as the outcome of the run and returned
/// in the status, so that the page can show it.
/// </remarks>
public sealed class SynchronizeMdmDevicesNowHandler
{
    private readonly IMdmProvider _mdmProvider;
    private readonly SynchronizeMdmDevicesHandler _synchronizeHandler;
    private readonly GetMdmSynchronizationStatusHandler _statusHandler;
    private readonly ICurrentApplicationUserResolver _currentUserResolver;
    private readonly ILogger<SynchronizeMdmDevicesNowHandler> _logger;

    public SynchronizeMdmDevicesNowHandler(
        IMdmProvider mdmProvider,
        SynchronizeMdmDevicesHandler synchronizeHandler,
        GetMdmSynchronizationStatusHandler statusHandler,
        ICurrentApplicationUserResolver currentUserResolver,
        ILogger<SynchronizeMdmDevicesNowHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(mdmProvider);
        ArgumentNullException.ThrowIfNull(synchronizeHandler);
        ArgumentNullException.ThrowIfNull(statusHandler);
        ArgumentNullException.ThrowIfNull(currentUserResolver);
        ArgumentNullException.ThrowIfNull(logger);

        _mdmProvider = mdmProvider;
        _synchronizeHandler = synchronizeHandler;
        _statusHandler = statusHandler;
        _currentUserResolver = currentUserResolver;
        _logger = logger;
    }

    /// <exception cref="MdmIntegrationDisabledException">No MDM provider is configured.</exception>
    /// <exception cref="MdmSynchronizationAlreadyRunningException">Another synchronization is running.</exception>
    public async Task<MdmSynchronizationStatusResponse> HandleAsync(CancellationToken cancellationToken = default)
    {
        if (!_mdmProvider.IsEnabled)
        {
            throw new MdmIntegrationDisabledException();
        }

        var user = await _currentUserResolver.ResolveAsync(cancellationToken);

        _logger.LogInformation("User {UserId} started the MDM device synchronization manually.", user.Id);

        try
        {
            await _synchronizeHandler.HandleAsync(user.DisplayName, cancellationToken);
        }
        catch (MdmProviderException exception)
        {
            _logger.LogWarning(exception, "The manually started MDM device synchronization failed.");
        }

        return await _statusHandler.HandleAsync(cancellationToken);
    }
}
