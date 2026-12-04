using AssetManagement.Application.Common.Interfaces.Inventories;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Application.Inventories.Exceptions;

namespace AssetManagement.Application.Inventories;

/// <summary>
/// Lists the inventories the current user can see, newest first.
/// </summary>
public sealed class GetInventoriesHandler
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly ICurrentApplicationUserResolver _currentUserResolver;

    public GetInventoriesHandler(IInventoryRepository inventoryRepository, ICurrentApplicationUserResolver currentUserResolver)
    {
        ArgumentNullException.ThrowIfNull(inventoryRepository);
        ArgumentNullException.ThrowIfNull(currentUserResolver);

        _inventoryRepository = inventoryRepository;
        _currentUserResolver = currentUserResolver;
    }

    public async Task<GetInventoriesResponse> HandleAsync(InventoryListFilter filter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var currentUser = await _currentUserResolver.ResolveAsync(cancellationToken);
        var scopeStoreId = InventoryAuthorization.ResolveReadScope(currentUser);

        if (scopeStoreId is not null)
        {
            if (filter.StoreId is not null && filter.StoreId != scopeStoreId)
            {
                return new GetInventoriesResponse([]);
            }

            filter = filter with { StoreId = scopeStoreId };
        }

        var summaries = await _inventoryRepository.GetSummariesAsync(filter, cancellationToken);

        return new GetInventoriesResponse(summaries.Select(InventoryListItemResponse.From).ToArray());
    }
}

/// <summary>
/// Returns an inventory with its items.
/// </summary>
public sealed class GetInventoryByIdHandler
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly ICurrentApplicationUserResolver _currentUserResolver;
    private readonly InventoryDetailsBuilder _detailsBuilder;

    public GetInventoryByIdHandler(
        IInventoryRepository inventoryRepository,
        ICurrentApplicationUserResolver currentUserResolver,
        InventoryDetailsBuilder detailsBuilder)
    {
        ArgumentNullException.ThrowIfNull(inventoryRepository);
        ArgumentNullException.ThrowIfNull(currentUserResolver);
        ArgumentNullException.ThrowIfNull(detailsBuilder);

        _inventoryRepository = inventoryRepository;
        _currentUserResolver = currentUserResolver;
        _detailsBuilder = detailsBuilder;
    }

    public async Task<InventoryDetailsResponse> HandleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var currentUser = await _currentUserResolver.ResolveAsync(cancellationToken);

        var inventory = await _inventoryRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new InventoryNotFoundException(id);

        InventoryAuthorization.EnsureCanRead(currentUser, inventory.StoreId);

        return await _detailsBuilder.BuildAsync(inventory, currentUser, cancellationToken);
    }
}
