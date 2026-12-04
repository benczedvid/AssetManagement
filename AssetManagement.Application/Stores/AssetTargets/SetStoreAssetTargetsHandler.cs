using AssetManagement.Application.Common.Interfaces.Stores;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Stores;

namespace AssetManagement.Application.Stores.AssetTargets;

public sealed class SetStoreAssetTargetsHandler
{
    private readonly IStoreRepository _storeRepository;
    private readonly IStoreAssetTargetRepository _targetRepository;

    public SetStoreAssetTargetsHandler(IStoreRepository storeRepository, IStoreAssetTargetRepository targetRepository)
    {
        ArgumentNullException.ThrowIfNull(storeRepository);
        ArgumentNullException.ThrowIfNull(targetRepository);

        _storeRepository = storeRepository;
        _targetRepository = targetRepository;
    }

    public async Task<StoreAssetSummaryResponse> HandleAsync(
        Guid storeId,
        SetStoreAssetTargetsRequest request,
        CancellationToken cancellationToken = default)
    {
        if (storeId == Guid.Empty)
        {
            throw new ArgumentException("The store identifier cannot be empty.", nameof(storeId));
        }

        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(request);

        _ = await _storeRepository.GetByIdAsync(storeId, cancellationToken)
            ?? throw new StoreNotFoundException(storeId);

        var existingTargets = (await _targetRepository.GetForUpdateByStoreIdAsync(storeId, cancellationToken))
            .ToDictionary(target => target.AssetType);

        foreach (var item in request.Targets)
        {
            existingTargets.TryGetValue(item.AssetType, out var existing);

            if (item.TargetCount is null)
            {
                if (existing is not null)
                {
                    _targetRepository.Remove(existing);
                    existingTargets.Remove(item.AssetType);
                }

                continue;
            }

            if (existing is null)
            {
                var created = StoreAssetTarget.Create(storeId, item.AssetType, item.TargetCount.Value);
                await _targetRepository.AddAsync(created, cancellationToken);
                existingTargets[item.AssetType] = created;
            }
            else
            {
                existing.UpdateTargetCount(item.TargetCount.Value);
            }
        }

        await _targetRepository.SaveChangesAsync(cancellationToken);

        var counts = await _targetRepository.GetAssetCountsAsync(storeId, cancellationToken);

        return new StoreAssetSummaryResponse(
            storeId,
            StoreAssetSummaryCalculator.BuildRows(counts, existingTargets.Values));
    }

    private static void ValidateRequest(SetStoreAssetTargetsRequest request)
    {
        if (request.Targets is null)
        {
            throw new ArgumentException("The target list is required.", nameof(request));
        }

        var seen = new HashSet<AssetType>();

        foreach (var item in request.Targets)
        {
            if (item is null)
            {
                throw new ArgumentException("The target list cannot contain empty items.", nameof(request));
            }

            if (!Enum.IsDefined(item.AssetType) || item.AssetType == AssetType.Unknown)
            {
                throw new ArgumentException("A target can be set only for a known asset type.", nameof(request));
            }

            if (item.TargetCount < 0)
            {
                throw new ArgumentException("The target count cannot be negative.", nameof(request));
            }

            if (!seen.Add(item.AssetType))
            {
                throw new ArgumentException($"The asset type '{item.AssetType}' is listed more than once.", nameof(request));
            }
        }
    }
}
