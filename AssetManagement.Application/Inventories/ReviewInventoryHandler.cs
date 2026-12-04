using AssetManagement.Application.Common.Interfaces.Inventories;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Application.Inventories.Exceptions;
using AssetManagement.Application.Inventories.Notifications;
using AssetManagement.Domain.Entities.Inventories;
using AssetManagement.Domain.Entities.Users;

namespace AssetManagement.Application.Inventories;

/// <summary>
/// The operations of IT on an open inventory: approve, send back for counting, cancel.
/// </summary>
public sealed class ReviewInventoryHandler
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly ICurrentApplicationUserResolver _currentUserResolver;
    private readonly IInventoryNotificationService _notificationService;
    private readonly InventoryDetailsBuilder _detailsBuilder;
    private readonly TimeProvider _timeProvider;

    public ReviewInventoryHandler(
        IInventoryRepository inventoryRepository,
        ICurrentApplicationUserResolver currentUserResolver,
        IInventoryNotificationService notificationService,
        InventoryDetailsBuilder detailsBuilder,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(inventoryRepository);
        ArgumentNullException.ThrowIfNull(currentUserResolver);
        ArgumentNullException.ThrowIfNull(notificationService);
        ArgumentNullException.ThrowIfNull(detailsBuilder);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _inventoryRepository = inventoryRepository;
        _currentUserResolver = currentUserResolver;
        _notificationService = notificationService;
        _detailsBuilder = detailsBuilder;
        _timeProvider = timeProvider;
    }

    public async Task<InventoryDetailsResponse> ApproveAsync(Guid inventoryId, CancellationToken cancellationToken = default)
    {
        var (inventory, currentUser) = await LoadAsync(inventoryId, cancellationToken);

        inventory.Approve(currentUser.Id, currentUser.DisplayName, _timeProvider.GetUtcNow().UtcDateTime);
        await _inventoryRepository.SaveChangesAsync(cancellationToken);

        await _notificationService.NotifyClosedAsync(inventory, cancellationToken);

        return await _detailsBuilder.BuildAsync(inventory, currentUser, cancellationToken);
    }

    public async Task<InventoryDetailsResponse> ReopenAsync(Guid inventoryId, CancellationToken cancellationToken = default)
    {
        var (inventory, currentUser) = await LoadAsync(inventoryId, cancellationToken);

        inventory.Reopen();
        await _inventoryRepository.SaveChangesAsync(cancellationToken);

        return await _detailsBuilder.BuildAsync(inventory, currentUser, cancellationToken);
    }

    public async Task<InventoryDetailsResponse> CancelAsync(Guid inventoryId, CancellationToken cancellationToken = default)
    {
        var (inventory, currentUser) = await LoadAsync(inventoryId, cancellationToken);

        inventory.Cancel(currentUser.Id, currentUser.DisplayName, _timeProvider.GetUtcNow().UtcDateTime);
        await _inventoryRepository.SaveChangesAsync(cancellationToken);

        await _notificationService.NotifyClosedAsync(inventory, cancellationToken);

        return await _detailsBuilder.BuildAsync(inventory, currentUser, cancellationToken);
    }

    private async Task<(Inventory Inventory, ApplicationUser CurrentUser)> LoadAsync(Guid inventoryId, CancellationToken cancellationToken)
    {
        var currentUser = await _currentUserResolver.ResolveAsync(cancellationToken);
        InventoryAuthorization.EnsureCanManage(currentUser);

        var inventory = await _inventoryRepository.GetForUpdateByIdAsync(inventoryId, cancellationToken)
            ?? throw new InventoryNotFoundException(inventoryId);

        return (inventory, currentUser);
    }
}
