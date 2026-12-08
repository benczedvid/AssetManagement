namespace AssetManagement.Application.Assets.SynchronizeMdmDevices;

/// <summary>
/// The state of the MDM integration and of its last device synchronization, for the settings page.
/// </summary>
/// <param name="Provider">The configured MDM provider (<c>Intune</c>, or <c>None</c> when it is off).</param>
/// <param name="IntegrationEnabled">True when an MDM provider is configured.</param>
/// <param name="ScheduledSynchronizationEnabled">True when the automatic (daily) synchronization is on.</param>
/// <param name="IntervalMinutes">The time between two automatic runs, in minutes.</param>
/// <param name="IsRunning">True while a synchronization is in progress.</param>
/// <param name="LastRunAtUtc">When the last run finished (successful or not), with a UTC offset.</param>
/// <param name="LastRunSucceeded">The outcome of the last run, or null if it never ran.</param>
/// <param name="LastRunStartedBy">Who started the last run, or null for the automatic run.</param>
/// <param name="LastErrorMessage">The error of the last run, if it failed.</param>
/// <param name="LastSuccessfulRunAtUtc">When the last successful run finished, with a UTC offset.</param>
/// <param name="DeviceCount">The devices read from the MDM system in the last successful run.</param>
/// <param name="LinkedAssetCount">The assets matched to a device in the last successful run.</param>
/// <param name="UnlinkedAssetCount">The assets whose device was gone in the last successful run.</param>
/// <param name="UpdatedAssetCount">The assets whose operating system data changed in the last successful run.</param>
public sealed record MdmSynchronizationStatusResponse(
    string Provider,
    bool IntegrationEnabled,
    bool ScheduledSynchronizationEnabled,
    int IntervalMinutes,
    bool IsRunning,
    DateTimeOffset? LastRunAtUtc,
    bool? LastRunSucceeded,
    string? LastRunStartedBy,
    string? LastErrorMessage,
    DateTimeOffset? LastSuccessfulRunAtUtc,
    int DeviceCount,
    int LinkedAssetCount,
    int UnlinkedAssetCount,
    int UpdatedAssetCount);
