using AssetManagement.Application.Common.Interfaces.Mdm;

namespace AssetManagement.Infrastructure.Mdm;

/// <summary>
/// Used when no MDM system is configured (<c>Mdm:Provider</c> is <c>None</c>).
/// </summary>
internal sealed class DisabledMdmProvider : IMdmProvider
{
    public string Name => MdmOptions.NoneProvider;

    public bool IsEnabled => false;

    public Task<MdmDevice?> GetDeviceAsync(string deviceId, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("No MDM provider is configured.");

    public Task<MdmDevice?> FindDeviceAsync(MdmDeviceLookup lookup, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("No MDM provider is configured.");

    public Task<IReadOnlyList<MdmDevice>> GetAllDevicesAsync(CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("No MDM provider is configured.");

    public Task RingDeviceAsync(string deviceId, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("No MDM provider is configured.");
}
