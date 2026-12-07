using AssetManagement.Application.Common.Interfaces.Assets;
using AssetManagement.Application.Common.Interfaces.CaseNumbers;
using AssetManagement.Application.Common.Interfaces.Inventories;
using AssetManagement.Application.Common.Interfaces.Stores;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Application.Inventories.Notifications;
using AssetManagement.Application.Stores;
using AssetManagement.Domain.Entities.Inventories;
using Microsoft.Extensions.Options;

namespace AssetManagement.Application.Inventories;

/// <summary>
/// Returns the stores that can be selected on the launch screen.
/// </summary>
public sealed class GetInventoryStoresHandler
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly ICurrentApplicationUserResolver _currentUserResolver;

    public GetInventoryStoresHandler(IInventoryRepository inventoryRepository, ICurrentApplicationUserResolver currentUserResolver)
    {
        ArgumentNullException.ThrowIfNull(inventoryRepository);
        ArgumentNullException.ThrowIfNull(currentUserResolver);

        _inventoryRepository = inventoryRepository;
        _currentUserResolver = currentUserResolver;
    }

    public async Task<IReadOnlyList<InventoryStoreOption>> HandleAsync(CancellationToken cancellationToken = default)
    {
        var currentUser = await _currentUserResolver.ResolveAsync(cancellationToken);
        InventoryAuthorization.EnsureCanManage(currentUser);

        return await _inventoryRepository.GetStoreOptionsAsync(cancellationToken);
    }
}

/// <summary>
/// Returns what the launch screen shows for a store: the counts per category and the open inventory.
/// </summary>
public sealed class GetInventoryPreviewHandler
{
    private readonly IStoreRepository _storeRepository;
    private readonly IStoreAssetTargetRepository _storeAssetRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly ICurrentApplicationUserResolver _currentUserResolver;

    public GetInventoryPreviewHandler(
        IStoreRepository storeRepository,
        IStoreAssetTargetRepository storeAssetRepository,
        IInventoryRepository inventoryRepository,
        ICurrentApplicationUserResolver currentUserResolver)
    {
        ArgumentNullException.ThrowIfNull(storeRepository);
        ArgumentNullException.ThrowIfNull(storeAssetRepository);
        ArgumentNullException.ThrowIfNull(inventoryRepository);
        ArgumentNullException.ThrowIfNull(currentUserResolver);

        _storeRepository = storeRepository;
        _storeAssetRepository = storeAssetRepository;
        _inventoryRepository = inventoryRepository;
        _currentUserResolver = currentUserResolver;
    }

    public async Task<InventoryPreviewResponse> HandleAsync(Guid storeId, CancellationToken cancellationToken = default)
    {
        if (storeId == Guid.Empty)
        {
            throw new ArgumentException("The store identifier cannot be empty.", nameof(storeId));
        }

        var currentUser = await _currentUserResolver.ResolveAsync(cancellationToken);
        InventoryAuthorization.EnsureCanManage(currentUser);

        var store = await _storeRepository.GetByIdAsync(storeId, cancellationToken)
            ?? throw new StoreNotFoundException(storeId);

        var counts = (await _storeAssetRepository.GetAssetCountsAsync(storeId, cancellationToken))
            .ToDictionary(count => count.AssetType);

        var approved = await _inventoryRepository.GetApprovedByStoreIdAsync(storeId, cancellationToken);
        var open = await _inventoryRepository.GetOpenSummaryByStoreIdAsync(storeId, cancellationToken);

        var rows = Inventory.CountableAssetTypes
            .Select(assetType =>
            {
                counts.TryGetValue(assetType, out var count);

                var last = approved
                    .Where(inventory => inventory.AssetTypes.Contains(assetType))
                    .MaxBy(inventory => inventory.ClosedAtUtc);

                return new InventoryPreviewRowResponse(
                    assetType,
                    ExpectedCount: count?.ActiveCount ?? 0,
                    OtherCount: count?.InactiveCount ?? 0,
                    LastInventoryAtUtc: last?.ClosedAtUtc,
                    LastInventoryType: last?.Type);
            })
            .ToArray();

        return new InventoryPreviewResponse(
            store.Id,
            store.StoreNumber,
            store.Name,
            rows,
            open is null ? null : InventoryListItemResponse.From(open));
    }
}

/// <summary>
/// Starts an inventory: takes the snapshot of the expected assets and sends the start e-mail.
/// </summary>
public sealed class StartInventoryHandler
{
    private const string CodePrefix = "LT";

    private readonly IStoreRepository _storeRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly ICaseNumberGenerator _caseNumberGenerator;
    private readonly ICurrentApplicationUserResolver _currentUserResolver;
    private readonly IInventoryNotificationService _notificationService;
    private readonly InventoryDetailsBuilder _detailsBuilder;
    private readonly InventoryOptions _options;
    private readonly TimeProvider _timeProvider;

    public StartInventoryHandler(
        IStoreRepository storeRepository,
        IAssetRepository assetRepository,
        IInventoryRepository inventoryRepository,
        ICaseNumberGenerator caseNumberGenerator,
        ICurrentApplicationUserResolver currentUserResolver,
        IInventoryNotificationService notificationService,
        InventoryDetailsBuilder detailsBuilder,
        IOptionsMonitor<InventoryOptions> options,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(storeRepository);
        ArgumentNullException.ThrowIfNull(assetRepository);
        ArgumentNullException.ThrowIfNull(inventoryRepository);
        ArgumentNullException.ThrowIfNull(caseNumberGenerator);
        ArgumentNullException.ThrowIfNull(currentUserResolver);
        ArgumentNullException.ThrowIfNull(notificationService);
        ArgumentNullException.ThrowIfNull(detailsBuilder);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _storeRepository = storeRepository;
        _assetRepository = assetRepository;
        _inventoryRepository = inventoryRepository;
        _caseNumberGenerator = caseNumberGenerator;
        _currentUserResolver = currentUserResolver;
        _notificationService = notificationService;
        _detailsBuilder = detailsBuilder;
        _options = options.CurrentValue;
        _timeProvider = timeProvider;
    }

    public async Task<InventoryDetailsResponse> HandleAsync(CreateInventoryRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.StoreId == Guid.Empty)
        {
            throw new ArgumentException("The store identifier cannot be empty.", nameof(request));
        }

        if (request.Type is not (InventoryType.It or InventoryType.Store))
        {
            throw new ArgumentException("The inventory type must be IT or Store.", nameof(request));
        }

        if (request.Type == InventoryType.Store && (request.AssetTypes is null || request.AssetTypes.Count == 0))
        {
            throw new ArgumentException("At least one asset category must be selected.", nameof(request));
        }

        var currentUser = await _currentUserResolver.ResolveAsync(cancellationToken);
        InventoryAuthorization.EnsureCanManage(currentUser);

        var store = await _storeRepository.GetByIdAsync(request.StoreId, cancellationToken)
            ?? throw new StoreNotFoundException(request.StoreId);

        var open = await _inventoryRepository.GetOpenSummaryByStoreIdAsync(store.Id, cancellationToken);

        if (open is not null)
        {
            throw new InventoryStateConflictException(
                $"The store already has an open inventory ({open.Code}). Close it before starting a new one.");
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var today = InventoryClock.Today(nowUtc, _options.TimeZoneId);

        if (request.DueDate < today)
        {
            throw new ArgumentException("The due date cannot be in the past.", nameof(request));
        }

        var storeAssets = await _assetRepository.GetAllByStoreIdAsync(store.Id, cancellationToken);
        var code = await _caseNumberGenerator.GenerateAsync(CodePrefix, nowUtc, cancellationToken);

        var inventory = Inventory.Start(
            code,
            request.Type,
            store.Id,
            request.AssetTypes ?? [],
            request.DueDate,
            today,
            request.Note,
            storeAssets,
            currentUser.Id,
            currentUser.DisplayName,
            nowUtc);

        await _inventoryRepository.AddAsync(inventory, cancellationToken);
        await _inventoryRepository.SaveChangesAsync(cancellationToken);

        var saved = await _inventoryRepository.GetByIdAsync(inventory.Id, cancellationToken)
            ?? throw new InvalidOperationException("The started inventory could not be loaded.");

        await _notificationService.NotifyStartedAsync(saved, cancellationToken);

        return await _detailsBuilder.BuildAsync(saved, currentUser, cancellationToken);
    }
}
