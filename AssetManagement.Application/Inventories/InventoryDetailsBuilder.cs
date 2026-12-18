using AssetManagement.Application.Common.Authorization;
using AssetManagement.Application.Common.Interfaces.Assets;
using AssetManagement.Application.Common.Interfaces.Inventories;
using AssetManagement.Application.Common.Interfaces.Stores;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Inventories;
using AssetManagement.Domain.Entities.Stores;
using AssetManagement.Domain.Entities.Users;

namespace AssetManagement.Application.Inventories;

/// <summary>
/// Builds the detailed responses of inventories, with the current state of the assets.
/// </summary>
public sealed class InventoryDetailsBuilder
{
    private readonly IAssetRepository _assetRepository;
    private readonly IStoreRepository _storeRepository;
    private readonly IInventoryRepository _inventoryRepository;

    public InventoryDetailsBuilder(
        IAssetRepository assetRepository,
        IStoreRepository storeRepository,
        IInventoryRepository inventoryRepository)
    {
        ArgumentNullException.ThrowIfNull(assetRepository);
        ArgumentNullException.ThrowIfNull(storeRepository);
        ArgumentNullException.ThrowIfNull(inventoryRepository);

        _assetRepository = assetRepository;
        _storeRepository = storeRepository;
        _inventoryRepository = inventoryRepository;
    }

    public async Task<InventoryDetailsResponse> BuildAsync(
        Inventory inventory,
        ApplicationUser currentUser,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(currentUser);

        var lookup = await LoadLookupAsync(inventory, inventory.Items, cancellationToken);
        var showInventoryNumber = InventoryNumberVisibility.IsVisibleOnInventory(currentUser, inventory);

        var items = inventory.Items
            .OrderBy(item => item.IsExpected ? 1 : 0)
            .ThenBy(item => item.AssetType)
            .ThenBy(item => item.InventoryNumber)
            .Select(item => MapItem(inventory, item, lookup, showInventoryNumber))
            .ToArray();

        // The current state, so only while the inventory is open.
        var onSheet = inventory.Items.Select(item => item.AssetId).ToHashSet();
        var inactiveAssets = inventory.IsOpen
            ? (await _inventoryRepository.GetInactiveStoreAssetsAsync(inventory.StoreId, inventory.AssetTypes, cancellationToken))
                .Where(asset => !onSheet.Contains(asset.Id))
                .Select(asset => new InventoryInactiveAssetResponse(
                    asset.Id,
                    showInventoryNumber ? asset.InventoryNumber : null,
                    asset.AssetName,
                    asset.AssetType,
                    asset.Manufacturer,
                    asset.Model,
                    asset.SerialNumber,
                    asset.RfidTagId,
                    asset.AssetStatus))
                .ToArray()
            : [];

        return new InventoryDetailsResponse(
            inventory.Id,
            inventory.Code,
            inventory.Type,
            inventory.Status,
            inventory.StoreId,
            inventory.Store.StoreNumber,
            inventory.Store.Name,
            inventory.AssetTypes,
            inventory.DueDate,
            inventory.Note,
            inventory.CreatedByUserName,
            inventory.CreatedAtUtc,
            inventory.SubmittedByUserName,
            inventory.SubmittedAtUtc,
            inventory.ClosedByUserName,
            inventory.ClosedAtUtc,
            CountItems(inventory),
            items,
            inactiveAssets,
            CanCount: inventory.Status == InventoryStatus.InProgress && InventoryAuthorization.CanCount(currentUser, inventory),
            CanManage: inventory.IsOpen && InventoryAuthorization.CanManage(currentUser));
    }

    public async Task<InventoryItemResponse> BuildItemAsync(
        Inventory inventory,
        InventoryItem item,
        ApplicationUser currentUser,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(currentUser);

        var lookup = await LoadLookupAsync(inventory, [item], cancellationToken);

        return MapItem(inventory, item, lookup, InventoryNumberVisibility.IsVisibleOnInventory(currentUser, inventory));
    }

    public static InventoryCountsResponse CountItems(Inventory inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);

        return new InventoryCountsResponse(
            ExpectedCount: inventory.Items.Count(item => item.IsExpected),
            PendingCount: inventory.Items.Count(item => item.Result == InventoryItemResult.Pending),
            FoundCount: inventory.Items.Count(item => item.Result == InventoryItemResult.Found),
            MissingCount: inventory.Items.Count(item => item.Result == InventoryItemResult.Missing),
            UnexpectedCount: inventory.Items.Count(item => item.Result == InventoryItemResult.Unexpected));
    }

    private async Task<Lookup> LoadLookupAsync(
        Inventory inventory,
        IReadOnlyCollection<InventoryItem> items,
        CancellationToken cancellationToken)
    {
        var assetIds = items.Select(item => item.AssetId).Distinct().ToArray();

        var assets = assetIds.Length == 0
            ? []
            : await _assetRepository.GetByIdsAsync(assetIds, cancellationToken);

        var assetsById = assets.ToDictionary(asset => asset.Id);

        var storeIds = items.Select(item => item.AssignedStoreIdAtStart)
            .Concat(assets.Select(asset => asset.AssignedStoreId))
            .Where(storeId => storeId != inventory.StoreId)
            .Distinct()
            .ToArray();

        var stores = storeIds.Length == 0
            ? []
            : await _storeRepository.GetByIdsAsync(storeIds, cancellationToken);

        var storesById = stores.ToDictionary(store => store.Id);
        storesById[inventory.StoreId] = inventory.Store;

        return new Lookup(assetsById, storesById);
    }

    private static InventoryItemResponse MapItem(Inventory inventory, InventoryItem item, Lookup lookup, bool showInventoryNumber)
    {
        lookup.Assets.TryGetValue(item.AssetId, out var asset);

        var responsibleStore = item.AssignedStoreIdAtStart != inventory.StoreId
            ? lookup.Stores.GetValueOrDefault(item.AssignedStoreIdAtStart)
            : null;

        var changedSinceStart = asset is not null
            && (asset.AssetStatus != item.AssetStatusAtStart || asset.AssignedStoreId != item.AssignedStoreIdAtStart);

        var currentStore = asset is not null && asset.AssignedStoreId != item.AssignedStoreIdAtStart
            ? lookup.Stores.GetValueOrDefault(asset.AssignedStoreId)
            : null;

        return new InventoryItemResponse(
            item.Id,
            item.AssetId,
            showInventoryNumber ? item.InventoryNumber : null,
            item.AssetName,
            item.AssetType,
            item.Manufacturer,
            item.Model,
            item.SerialNumber,
            item.RfidTagId,
            item.AssetStatusAtStart,
            item.IsExpected,
            item.Result,
            item.IsMissingBySubmission,
            item.CheckedByUserName,
            item.CheckedAtUtc,
            item.Note,
            responsibleStore?.StoreNumber,
            responsibleStore?.Name,
            asset?.AssetStatus,
            currentStore?.StoreNumber,
            currentStore?.Name,
            changedSinceStart);
    }

    private sealed record Lookup(
        IReadOnlyDictionary<Guid, Asset> Assets,
        IReadOnlyDictionary<Guid, Store> Stores);
}
