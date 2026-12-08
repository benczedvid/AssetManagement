namespace AssetManagement.Application.Common.Interfaces.Mdm;

/// <summary>
/// A mobile device management (MDM) system, such as Microsoft Intune.
/// </summary>
/// <remarks>
/// The callers only depend on this interface, so another MDM system (for example SOTI MobiControl)
/// can be added as a new implementation and selected in the configuration (<c>Mdm:Provider</c>).
/// </remarks>
public interface IMdmProvider
{
    /// <summary>
    /// Gets the name of the provider. It is stored with each device link.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets a value indicating whether the provider is configured and can be called.
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Gets a device by its MDM identifier.
    /// </summary>
    /// <returns>The device, or null when the MDM system no longer has it.</returns>
    /// <exception cref="MdmProviderException">The MDM system could not be reached or refused the request.</exception>
    Task<MdmDevice?> GetDeviceAsync(string deviceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds the device of an asset by its serial number, then by its IMEI.
    /// </summary>
    /// <returns>The device, or null when no device matches.</returns>
    /// <exception cref="MdmProviderException">The MDM system could not be reached or refused the request.</exception>
    Task<MdmDevice?> FindDeviceAsync(MdmDeviceLookup lookup, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets every device of the MDM system, for the daily synchronization.
    /// </summary>
    /// <exception cref="MdmProviderException">The MDM system could not be reached or refused the request.</exception>
    Task<IReadOnlyList<MdmDevice>> GetAllDevicesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends the command that makes the device play a sound so that it can be found.
    /// </summary>
    /// <exception cref="MdmDeviceNotFoundException">The MDM system no longer has the device.</exception>
    /// <exception cref="MdmProviderException">The MDM system could not be reached or refused the request.</exception>
    Task RingDeviceAsync(string deviceId, CancellationToken cancellationToken = default);
}
