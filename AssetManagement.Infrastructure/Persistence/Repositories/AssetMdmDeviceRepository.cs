using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Domain.Entities.Mdm;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

public sealed class AssetMdmDeviceRepository : IAssetMdmDeviceRepository
{
    private readonly AppDbContext _dbContext;

    public AssetMdmDeviceRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public Task<AssetMdmDevice?> GetForUpdateAsync(Guid assetId, string provider, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);

        return _dbContext.AssetMdmDevices
            .SingleOrDefaultAsync(device => device.AssetId == assetId && device.Provider == provider, cancellationToken);
    }

    public async Task<IReadOnlyList<AssetMdmDevice>> GetAllForUpdateAsync(string provider, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);

        return await _dbContext.AssetMdmDevices
            .Where(device => device.Provider == provider)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(AssetMdmDevice device, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(device);

        await _dbContext.AssetMdmDevices.AddAsync(device, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
