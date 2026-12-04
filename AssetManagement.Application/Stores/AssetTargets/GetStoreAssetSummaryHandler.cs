using AssetManagement.Application.Common.Interfaces.Stores;

namespace AssetManagement.Application.Stores.AssetTargets;

public sealed class GetStoreAssetSummaryHandler
{
    private readonly IStoreRepository _storeRepository;
    private readonly IStoreAssetTargetRepository _targetRepository;

    public GetStoreAssetSummaryHandler(IStoreRepository storeRepository, IStoreAssetTargetRepository targetRepository)
    {
        ArgumentNullException.ThrowIfNull(storeRepository);
        ArgumentNullException.ThrowIfNull(targetRepository);

        _storeRepository = storeRepository;
        _targetRepository = targetRepository;
    }

    public async Task<StoreAssetSummaryResponse> HandleAsync(Guid storeId, CancellationToken cancellationToken = default)
    {
        if (storeId == Guid.Empty)
        {
            throw new ArgumentException("The store identifier cannot be empty.", nameof(storeId));
        }

        _ = await _storeRepository.GetByIdAsync(storeId, cancellationToken)
            ?? throw new StoreNotFoundException(storeId);

        var counts = await _targetRepository.GetAssetCountsAsync(storeId, cancellationToken);
        var targets = await _targetRepository.GetByStoreIdAsync(storeId, cancellationToken);

        return new StoreAssetSummaryResponse(storeId, StoreAssetSummaryCalculator.BuildRows(counts, targets));
    }
}
