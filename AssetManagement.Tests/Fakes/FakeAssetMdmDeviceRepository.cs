using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Domain.Entities.Mdm;

namespace AssetManagement.Tests.Fakes;

public sealed class FakeAssetMdmDeviceRepository : IAssetMdmDeviceRepository
{
    private readonly List<AssetMdmDevice> _devices = [];

    public IReadOnlyList<AssetMdmDevice> Devices => _devices;

    public int SaveChangesCallCount { get; private set; }

    public void Seed(AssetMdmDevice device) => _devices.Add(device);

    public Task<AssetMdmDevice?> GetForUpdateAsync(Guid assetId, string provider, CancellationToken cancellationToken = default) =>
        Task.FromResult(_devices.SingleOrDefault(device => device.AssetId == assetId && device.Provider == provider));

    public Task<IReadOnlyList<AssetMdmDevice>> GetAllForUpdateAsync(string provider, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AssetMdmDevice>>(_devices.Where(device => device.Provider == provider).ToList());

    public Task AddAsync(AssetMdmDevice device, CancellationToken cancellationToken = default)
    {
        _devices.Add(device);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        return Task.CompletedTask;
    }
}
