using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Inventories;

namespace AssetManagement.Application.Common.Interfaces.Inventories;

public interface IInventoryRepository
{
    /// <summary>
    /// Returns the inventory with its store and items as a tracked entity, so that it can be changed.
    /// </summary>
    Task<Inventory?> GetForUpdateByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the inventory with its store and items, without tracking.
    /// </summary>
    Task<Inventory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventorySummary>> GetSummariesAsync(InventoryListFilter filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the open (in progress or submitted) inventory of the store, if there is one.
    /// </summary>
    Task<InventorySummary?> GetOpenSummaryByStoreIdAsync(Guid storeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the approved inventories of a store, without items.
    /// </summary>
    Task<IReadOnlyList<Inventory>> GetApprovedByStoreIdAsync(Guid storeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the inventories in progress whose due date is between the two dates, as tracked entities with their store and items.
    /// </summary>
    Task<IReadOnlyList<Inventory>> GetInProgressDueBetweenForUpdateAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds the assets whose inventory number, serial number or RFID tag equals the code.
    /// </summary>
    Task<IReadOnlyList<Asset>> FindAssetsByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns every store, ordered by store number, for the launch screen.
    /// </summary>
    Task<IReadOnlyList<InventoryStoreOption>> GetStoreOptionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the assets of the store in the given categories that are neither active
    /// (In_Store, Used_In_Store) nor disposed: in service, on the way or at the headquarters.
    /// </summary>
    Task<IReadOnlyList<Asset>> GetInactiveStoreAssetsAsync(Guid storeId, IReadOnlyCollection<AssetType> assetTypes, CancellationToken cancellationToken = default);

    Task AddAsync(Inventory inventory, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
