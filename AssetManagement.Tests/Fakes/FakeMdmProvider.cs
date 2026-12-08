using AssetManagement.Application.Common.Interfaces.Mdm;

namespace AssetManagement.Tests.Fakes;

public sealed class FakeMdmProvider : IMdmProvider
{
    private readonly Dictionary<string, MdmDevice> _devices = new(StringComparer.Ordinal);

    public string Name { get; set; } = "FakeMdm";

    public bool IsEnabled { get; set; } = true;

    public Exception? FindException { get; set; }

    public Exception? RingException { get; set; }

    public List<MdmDeviceLookup> Lookups { get; } = [];

    public List<string> RungDeviceIds { get; } = [];

    public List<string> RequestedDeviceIds { get; } = [];

    public FakeMdmProvider WithDevice(MdmDevice device)
    {
        _devices[device.DeviceId] = device;
        return this;
    }

    public void RemoveDevice(string deviceId) => _devices.Remove(deviceId);

    public Task<MdmDevice?> GetDeviceAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        RequestedDeviceIds.Add(deviceId);

        return Task.FromResult(_devices.GetValueOrDefault(deviceId));
    }

    public Task<MdmDevice?> FindDeviceAsync(MdmDeviceLookup lookup, CancellationToken cancellationToken = default)
    {
        Lookups.Add(lookup);

        if (FindException is not null)
        {
            throw FindException;
        }

        var device = _devices.Values.FirstOrDefault(candidate =>
            string.Equals(candidate.SerialNumber, lookup.SerialNumber, StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(device);
    }

    public Exception? GetAllException { get; set; }

    public Task<IReadOnlyList<MdmDevice>> GetAllDevicesAsync(CancellationToken cancellationToken = default)
    {
        if (GetAllException is not null)
        {
            throw GetAllException;
        }

        return Task.FromResult<IReadOnlyList<MdmDevice>>(_devices.Values.ToList());
    }

    public Task RingDeviceAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        if (RingException is not null)
        {
            throw RingException;
        }

        RungDeviceIds.Add(deviceId);

        return Task.CompletedTask;
    }
}
