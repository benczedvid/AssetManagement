namespace AssetManagement.Application.Assets.SynchronizeMdmDevices;

/// <summary>
/// Settings of the MDM device synchronization (<c>Mdm:Synchronization</c> configuration section).
/// </summary>
public sealed class SynchronizeMdmDevicesOptions
{
    public const string SectionName = "Mdm:Synchronization";

    /// <summary>
    /// Runs the synchronization in the background.
    /// </summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// The time between two runs. The first run is at application start.
    /// </summary>
    public TimeSpan Interval { get; init; } = TimeSpan.FromDays(1);
}
