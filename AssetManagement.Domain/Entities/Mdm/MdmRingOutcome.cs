namespace AssetManagement.Domain.Entities.Mdm;

/// <summary>
/// The result of a request to ring a device through the MDM system.
/// </summary>
public enum MdmRingOutcome
{
    /// <summary>
    /// The MDM system accepted the ring command. The device plays the sound when it receives it.
    /// </summary>
    Sent = 0,

    /// <summary>
    /// No MDM integration is configured.
    /// </summary>
    NotConfigured = 1,

    /// <summary>
    /// The MDM system has no device matching the asset.
    /// </summary>
    DeviceNotFound = 2,

    /// <summary>
    /// The device was found, but it cannot be rung (platform, ownership or state).
    /// </summary>
    NotSupported = 3,

    /// <summary>
    /// The MDM system could not be reached or refused the request.
    /// </summary>
    Failed = 4
}
