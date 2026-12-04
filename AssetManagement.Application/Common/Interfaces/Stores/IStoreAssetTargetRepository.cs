using AssetManagement.Domain.Entities.Stores;

namespace AssetManagement.Application.Common.Interfaces.Stores;

public interface IStoreAssetTargetRepository
{
    /// <summary>
    /// Returns the targets of a store as tracked entities, so that they can be changed.
    /// </summary>
    Task<IReadOnlyList<StoreAssetTarget>> GetForUpdateByStoreIdAsync(Guid storeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StoreAssetTarget>> GetByStoreIdAsync(Guid storeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StoreAssetTarget>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts the non-disposed assets per store and asset type.
    /// </summary>
    /// <param name="storeId">When set, only the assets of this store are counted.</param>
    Task<IReadOnlyList<StoreAssetCount>> GetAssetCountsAsync(Guid? storeId, CancellationToken cancellationToken = default);

    Task AddAsync(StoreAssetTarget target, CancellationToken cancellationToken = default);

    void Remove(StoreAssetTarget target);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
