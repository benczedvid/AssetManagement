namespace AssetManagement.Application.Common.Interfaces.Mdm;

/// <summary>
/// A device as the MDM system knows it.
/// </summary>
/// <param name="DeviceId">The identifier of the device in the MDM system.</param>
/// <param name="DeviceName">The device name in the MDM system.</param>
/// <param name="SerialNumber">The serial number reported by the device.</param>
/// <param name="OperatingSystem">The operating system reported by the device.</param>
/// <param name="RingAvailability">Whether the device can be rung, and if not, why not.</param>
/// <param name="OperatingSystemVersion">The operating system version reported by the device.</param>
/// <param name="Imei">The IMEI reported by the device.</param>
/// <param name="LastSyncAtUtc">When the device last checked in with the MDM system.</param>
public sealed record MdmDevice(
    string DeviceId,
    string? DeviceName,
    string? SerialNumber,
    string? OperatingSystem,
    MdmRingAvailability RingAvailability,
    string? OperatingSystemVersion = null,
    string? Imei = null,
    DateTimeOffset? LastSyncAtUtc = null);

/// <summary>
/// The asset data used to find its device in the MDM system.
/// </summary>
/// <param name="SerialNumber">The serial number of the asset.</param>
/// <param name="Imei">The IMEI of the asset, used when no device matches the serial number.</param>
public sealed record MdmDeviceLookup(
    string SerialNumber,
    string? Imei);

/// <summary>
/// Whether a device can be rung through the MDM system.
/// </summary>
public enum MdmRingAvailability
{
    /// <summary>The device can be rung.</summary>
    Available = 0,

    /// <summary>The MDM system cannot ring devices of this platform (for example Windows).</summary>
    UnsupportedPlatform = 1,

    /// <summary>The device is personally owned; only corporate-owned devices can be rung.</summary>
    NotCorporateOwned = 2,

    /// <summary>The device is not supervised (iOS/iPadOS).</summary>
    NotSupervised = 3,

    /// <summary>Lost mode must be turned on first (iOS/iPadOS).</summary>
    LostModeRequired = 4
}
