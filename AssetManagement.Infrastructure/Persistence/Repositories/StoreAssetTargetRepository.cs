using AssetManagement.Application.Common.Interfaces.Stores;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Stores;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

public sealed class StoreAssetTargetRepository : IStoreAssetTargetRepository
{
    private readonly AppDbContext _dbContext;

    public StoreAssetTargetRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<StoreAssetTarget>> GetForUpdateByStoreIdAsync(Guid storeId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.StoreAssetTargets
            .Where(target => target.StoreId == storeId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StoreAssetTarget>> GetByStoreIdAsync(Guid storeId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.StoreAssetTargets
            .AsNoTracking()
            .Where(target => target.StoreId == storeId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StoreAssetTarget>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.StoreAssetTargets
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StoreAssetCount>> GetAssetCountsAsync(Guid? storeId, CancellationToken cancellationToken = default)
    {
        var assets = _dbContext.Assets
            .AsNoTracking()
            .Where(asset => asset.AssetStatus != AssetStatus.Disposed);

        if (storeId is not null)
        {
            assets = assets.Where(asset => asset.AssignedStoreId == storeId.Value);
        }

        var rows = await assets
            .GroupBy(asset => new { asset.AssignedStoreId, asset.AssetType })
            .Select(group => new
            {
                group.Key.AssignedStoreId,
                group.Key.AssetType,
                Active = group.Count(asset =>
                    asset.AssetStatus == AssetStatus.In_Store ||
                    asset.AssetStatus == AssetStatus.Used_In_Store),
                Total = group.Count()
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new StoreAssetCount(
                StoreId: row.AssignedStoreId,
                AssetType: row.AssetType,
                ActiveCount: row.Active,
                InactiveCount: row.Total - row.Active))
            .ToArray();
    }

    public async Task AddAsync(StoreAssetTarget target, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        await _dbContext.StoreAssetTargets.AddAsync(target, cancellationToken);
    }

    public void Remove(StoreAssetTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        _dbContext.StoreAssetTargets.Remove(target);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
