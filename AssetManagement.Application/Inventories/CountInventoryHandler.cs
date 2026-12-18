using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Application.Common.Interfaces.Inventories;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Application.Inventories.Exceptions;
using AssetManagement.Domain.Entities.Inventories;
using AssetManagement.Domain.Entities.Users;

namespace AssetManagement.Application.Inventories;

/// <summary>
/// The counting operations: marking and scanning items, removing a mistaken unexpected item, and submitting.
/// </summary>
/// <remarks>
/// IT can count any inventory; the store management and store administrators of
/// the store can count its store inventories (áruházi leltár).
/// </remarks>
public sealed class CountInventoryHandler
{
    private const int CodeMaxLength = 200;

    private readonly IInventoryRepository _inventoryRepository;
    private readonly ICurrentApplicationUserResolver _currentUserResolver;
    private readonly InventoryDetailsBuilder _detailsBuilder;
    private readonly TimeProvider _timeProvider;

    public CountInventoryHandler(
        IInventoryRepository inventoryRepository,
        ICurrentApplicationUserResolver currentUserResolver,
        InventoryDetailsBuilder detailsBuilder,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(inventoryRepository);
        ArgumentNullException.ThrowIfNull(currentUserResolver);
        ArgumentNullException.ThrowIfNull(detailsBuilder);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _inventoryRepository = inventoryRepository;
        _currentUserResolver = currentUserResolver;
        _detailsBuilder = detailsBuilder;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Sets an expected item to found, missing or back to pending.
    /// </summary>
    public async Task<InventoryItemResponse> MarkItemAsync(
        Guid inventoryId,
        Guid itemId,
        MarkInventoryItemRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Result is not (InventoryItemResult.Pending or InventoryItemResult.Found or InventoryItemResult.Missing))
        {
            throw new ArgumentException("The result must be Pending, Found or Missing.", nameof(request));
        }

        var (inventory, currentUser) = await LoadForCountingAsync(inventoryId, cancellationToken);

        var item = inventory.MarkItem(
            itemId,
            request.Result,
            request.Note,
            currentUser.Id,
            currentUser.DisplayName,
            _timeProvider.GetUtcNow().UtcDateTime);

        await _inventoryRepository.SaveChangesAsync(cancellationToken);

        return await _detailsBuilder.BuildItemAsync(inventory, item, currentUser, cancellationToken);
    }

    /// <summary>
    /// Finds the asset by inventory number, serial number or RFID tag, and marks it as found
    /// or records it as unexpected.
    /// </summary>
    public async Task<ScanInventoryItemResponse> ScanAsync(
        Guid inventoryId,
        ScanInventoryItemRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Code))
        {
            throw new ArgumentException("The code is required.", nameof(request));
        }

        var code = request.Code.Trim();

        if (code.Length > CodeMaxLength)
        {
            throw new ArgumentException($"The code cannot be longer than {CodeMaxLength} characters.", nameof(request));
        }

        var (inventory, currentUser) = await LoadForCountingAsync(inventoryId, cancellationToken);

        if (inventory.Status != InventoryStatus.InProgress)
        {
            throw new InventoryStateConflictException("Assets can only be scanned while the inventory is in progress.");
        }

        var assets = await _inventoryRepository.FindAssetsByCodeAsync(code, cancellationToken);

        if (assets.Count == 0)
        {
            throw new InventoryAssetNotFoundException(code);
        }

        if (assets.Count > 1)
        {
            // The same code is, for example, the inventory number of one asset and the serial number of another.
            // Prefer the asset on this inventory; otherwise ask for a more specific code.
            var onSheet = assets.Where(asset => inventory.Items.Any(item => item.AssetId == asset.Id)).ToArray();

            if (onSheet.Length != 1)
            {
                throw new InventoryStateConflictException(
                    $"The code '{code}' matches more than one asset. Use the serial number or the RFID tag.");
            }

            assets = onSheet;
        }

        var asset = assets[0];

        // Assets of the store that are in service, on the way or at the headquarters are only listed.
        if (asset.AssignedStoreId == inventory.StoreId
            && inventory.AssetTypes.Contains(asset.AssetType)
            && !Inventory.IsExpectedStatus(asset.AssetStatus)
            && asset.AssetStatus != AssetStatus.Disposed
            && inventory.Items.All(existing => existing.AssetId != asset.Id))
        {
            throw new InventoryStateConflictException(
                $"A(z) {asset.SerialNumber} gyári számú eszköz jelenleg nem az áruházban van nyilvántartva " +
                "(szervizben, úton vagy a központban), ezért csak tájékoztatásul szerepel a listában, nem leltározható.");
        }

        var (item, outcome) = inventory.RegisterScan(
            asset,
            currentUser.Id,
            currentUser.DisplayName,
            _timeProvider.GetUtcNow().UtcDateTime);

        if (outcome is InventoryScanOutcome.Found or InventoryScanOutcome.Unexpected)
        {
            await _inventoryRepository.SaveChangesAsync(cancellationToken);
        }

        return new ScanInventoryItemResponse(
            outcome,
            await _detailsBuilder.BuildItemAsync(inventory, item, currentUser, cancellationToken),
            InventoryDetailsBuilder.CountItems(inventory));
    }

    /// <summary>
    /// Removes an unexpected item recorded by mistake.
    /// </summary>
    public async Task RemoveUnexpectedItemAsync(Guid inventoryId, Guid itemId, CancellationToken cancellationToken = default)
    {
        var (inventory, _) = await LoadForCountingAsync(inventoryId, cancellationToken);

        inventory.RemoveUnexpectedItem(itemId);

        await _inventoryRepository.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Finishes the counting. Items still pending become missing.
    /// </summary>
    public async Task<InventoryDetailsResponse> SubmitAsync(Guid inventoryId, CancellationToken cancellationToken = default)
    {
        var (inventory, currentUser) = await LoadForCountingAsync(inventoryId, cancellationToken);

        inventory.Submit(currentUser.Id, currentUser.DisplayName, _timeProvider.GetUtcNow().UtcDateTime);

        await _inventoryRepository.SaveChangesAsync(cancellationToken);

        return await _detailsBuilder.BuildAsync(inventory, currentUser, cancellationToken);
    }

    private async Task<(Inventory Inventory, ApplicationUser CurrentUser)> LoadForCountingAsync(
        Guid inventoryId,
        CancellationToken cancellationToken)
    {
        var currentUser = await _currentUserResolver.ResolveAsync(cancellationToken);

        var inventory = await _inventoryRepository.GetForUpdateByIdAsync(inventoryId, cancellationToken)
            ?? throw new InventoryNotFoundException(inventoryId);

        InventoryAuthorization.EnsureCanRead(currentUser, inventory.StoreId);
        InventoryAuthorization.EnsureCanCount(currentUser, inventory);

        return (inventory, currentUser);
    }
}
