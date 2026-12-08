using AssetManagement.Application.Common.Interfaces.Mdm;
using Microsoft.Extensions.Options;

namespace AssetManagement.Application.Assets.SynchronizeMdmDevices;

/// <summary>
/// Returns the state of the MDM integration and the outcome of its last device synchronization.
/// </summary>
public sealed class GetMdmSynchronizationStatusHandler
{
    private readonly IMdmProvider _mdmProvider;
    private readonly IMdmSynchronizationStateRepository _stateRepository;
    private readonly MdmSynchronizationLock _synchronizationLock;
    private readonly IOptionsMonitor<SynchronizeMdmDevicesOptions> _options;

    public GetMdmSynchronizationStatusHandler(
        IMdmProvider mdmProvider,
        IMdmSynchronizationStateRepository stateRepository,
        MdmSynchronizationLock synchronizationLock,
        IOptionsMonitor<SynchronizeMdmDevicesOptions> options)
    {
        ArgumentNullException.ThrowIfNull(mdmProvider);
        ArgumentNullException.ThrowIfNull(stateRepository);
        ArgumentNullException.ThrowIfNull(synchronizationLock);
        ArgumentNullException.ThrowIfNull(options);

        _mdmProvider = mdmProvider;
        _stateRepository = stateRepository;
        _synchronizationLock = synchronizationLock;
        _options = options;
    }

    public async Task<MdmSynchronizationStatusResponse> HandleAsync(CancellationToken cancellationToken = default)
    {
        var options = _options.CurrentValue;
        var state = _mdmProvider.IsEnabled
            ? await _stateRepository.GetAsync(_mdmProvider.Name, cancellationToken)
            : null;

        return new MdmSynchronizationStatusResponse(
            _mdmProvider.Name,
            _mdmProvider.IsEnabled,
            _mdmProvider.IsEnabled && options.Enabled,
            (int)options.Interval.TotalMinutes,
            _synchronizationLock.IsRunning,
            AsUtc(state?.LastRunAtUtc),
            state?.LastRunSucceeded,
            state?.LastRunStartedBy,
            state?.LastErrorMessage,
            AsUtc(state?.LastSuccessfulRunAtUtc),
            state?.DeviceCount ?? 0,
            state?.LinkedAssetCount ?? 0,
            state?.UnlinkedAssetCount ?? 0,
            state?.UpdatedAssetCount ?? 0);
    }

    // The database returns unspecified DateTime values; they are stored in UTC.
    private static DateTimeOffset? AsUtc(DateTime? value) =>
        value is { } utc ? new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)) : null;
}
