using System.Globalization;
using AssetManagement.Application.Common.Interfaces.Inventories;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Inventories;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

public sealed class InventoryRepository : IInventoryRepository
{
    private readonly AppDbContext _dbContext;

    public InventoryRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task<Inventory?> GetForUpdateByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Inventories
            .Include(inventory => inventory.Store)
            .Include(inventory => inventory.Items)
            .AsSplitQuery()
            .SingleOrDefaultAsync(inventory => inventory.Id == id, cancellationToken);
    }

    public async Task<Inventory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Inventories
            .AsNoTracking()
            .Include(inventory => inventory.Store)
            .Include(inventory => inventory.Items)
            .AsSplitQuery()
            .SingleOrDefaultAsync(inventory => inventory.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<InventorySummary>> GetSummariesAsync(InventoryListFilter filter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var inventories = _dbContext.Inventories.AsNoTracking();

        if (filter.StoreId is not null)
        {
            inventories = inventories.Where(inventory => inventory.StoreId == filter.StoreId.Value);
        }

        if (filter.Status is not null)
        {
            inventories = inventories.Where(inventory => inventory.Status == filter.Status.Value);
        }

        if (filter.Type is not null)
        {
            inventories = inventories.Where(inventory => inventory.Type == filter.Type.Value);
        }

        var summaries = await ProjectSummaries(inventories).ToListAsync(cancellationToken);

        return summaries
            .OrderByDescending(summary => summary.CreatedAtUtc)
            .ToArray();
    }

    public async Task<InventorySummary?> GetOpenSummaryByStoreIdAsync(Guid storeId, CancellationToken cancellationToken = default)
    {
        var inventories = _dbContext.Inventories
            .AsNoTracking()
            .Where(inventory => inventory.StoreId == storeId)
            .Where(inventory => inventory.Status == InventoryStatus.InProgress || inventory.Status == InventoryStatus.Submitted);

        return await ProjectSummaries(inventories).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Inventory>> GetApprovedByStoreIdAsync(Guid storeId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Inventories
            .AsNoTracking()
            .Where(inventory => inventory.StoreId == storeId && inventory.Status == InventoryStatus.Approved)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Inventory>> GetInProgressDueBetweenForUpdateAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Inventories
            .Include(inventory => inventory.Store)
            .Include(inventory => inventory.Items)
            .AsSplitQuery()
            .Where(inventory => inventory.Status == InventoryStatus.InProgress)
            .Where(inventory => inventory.DueDate >= from && inventory.DueDate <= to)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Asset>> FindAssetsByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        var normalized = code.Trim();

        var hasInventoryNumber = int.TryParse(normalized, NumberStyles.None, CultureInfo.InvariantCulture, out var inventoryNumber)
            && inventoryNumber > 0;

        return await _dbContext.Assets
            .AsNoTracking()
            .Where(asset =>
                asset.SerialNumber == normalized ||
                asset.RfidTagId == normalized ||
                (hasInventoryNumber && asset.InventoryNumber == inventoryNumber))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Asset>> GetInactiveStoreAssetsAsync(
        Guid storeId,
        IReadOnlyCollection<AssetType> assetTypes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assetTypes);

        if (assetTypes.Count == 0)
        {
            return [];
        }

        var types = assetTypes.ToArray();

        return await _dbContext.Assets
            .AsNoTracking()
            .Where(asset => asset.AssignedStoreId == storeId)
            .Where(asset => types.Contains(asset.AssetType))
            .Where(asset =>
                asset.AssetStatus != AssetStatus.In_Store &&
                asset.AssetStatus != AssetStatus.Used_In_Store &&
                asset.AssetStatus != AssetStatus.Disposed)
            .OrderBy(asset => asset.InventoryNumber)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<InventoryStoreOption>> GetStoreOptionsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Stores
            .AsNoTracking()
            .OrderBy(store => store.StoreNumber)
            .Select(store => new InventoryStoreOption(store.Id, store.StoreNumber, store.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Inventory inventory, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        await _dbContext.Inventories.AddAsync(inventory, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new InventoryStateConflictException(
                "The inventory was changed by someone else in the meantime. Reload it and try again.",
                exception);
        }
    }

    private static IQueryable<InventorySummary> ProjectSummaries(IQueryable<Inventory> inventories)
    {
        return inventories.Select(inventory => new InventorySummary(
            inventory.Id,
            inventory.Code,
            inventory.Type,
            inventory.Status,
            inventory.StoreId,
            inventory.Store.StoreNumber,
            inventory.Store.Name,
            inventory.AssetTypes,
            inventory.DueDate,
            inventory.CreatedAtUtc,
            inventory.CreatedByUserName,
            inventory.SubmittedAtUtc,
            inventory.ClosedAtUtc,
            inventory.Items.Count(item => item.IsExpected),
            inventory.Items.Count(item => item.Result == InventoryItemResult.Pending),
            inventory.Items.Count(item => item.Result == InventoryItemResult.Found),
            inventory.Items.Count(item => item.Result == InventoryItemResult.Missing),
            inventory.Items.Count(item => item.Result == InventoryItemResult.Unexpected)));
    }
}
