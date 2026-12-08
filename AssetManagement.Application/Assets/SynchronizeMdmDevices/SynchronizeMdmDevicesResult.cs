namespace AssetManagement.Application.Assets.SynchronizeMdmDevices;

/// <summary>
/// The counts of one MDM device synchronization run.
/// </summary>
/// <param name="Skipped">True when no MDM provider is configured and nothing was done.</param>
/// <param name="MdmDeviceCount">The devices read from the MDM system.</param>
/// <param name="LinkedAssetCount">The assets matched to an MDM device.</param>
/// <param name="UnlinkedAssetCount">The assets whose earlier MDM device is gone.</param>
/// <param name="UpdatedAssetCount">The assets whose operating system data changed.</param>
public sealed record SynchronizeMdmDevicesResult(
    bool Skipped,
    int MdmDeviceCount,
    int LinkedAssetCount,
    int UnlinkedAssetCount,
    int UpdatedAssetCount);
