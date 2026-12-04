using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Domain.Entities.Stores;

/// <summary>
/// The number of assets of a given type that a store is expected to have.
/// </summary>
/// <remarks>
/// The discrepancy against the actual asset count is never stored;
/// it is always calculated from the current assets of the store.
/// </remarks>
public sealed class StoreAssetTarget
{
    public Guid Id { get; private set; }

    public Guid StoreId { get; private set; }

    public Store Store { get; private set; } = null!;

    public AssetType AssetType { get; private set; }

    public int TargetCount { get; private set; }

    private StoreAssetTarget()
    {
    }

    private StoreAssetTarget(Guid id, Guid storeId, AssetType assetType, int targetCount)
    {
        Id = id;
        StoreId = storeId;
        AssetType = assetType;
        TargetCount = targetCount;
    }

    public static StoreAssetTarget Create(Guid storeId, AssetType assetType, int targetCount)
    {
        if (storeId == Guid.Empty)
        {
            throw new ArgumentException("Store identifier cannot be empty.", nameof(storeId));
        }

        ValidateAssetType(assetType);
        ValidateTargetCount(targetCount);

        return new StoreAssetTarget(Guid.NewGuid(), storeId, assetType, targetCount);
    }

    public void UpdateTargetCount(int targetCount)
    {
        ValidateTargetCount(targetCount);

        TargetCount = targetCount;
    }

    private static void ValidateAssetType(AssetType assetType)
    {
        if (!Enum.IsDefined(assetType) || assetType == AssetType.Unknown)
        {
            throw new ArgumentException("A target can be set only for a known asset type.", nameof(assetType));
        }
    }

    private static void ValidateTargetCount(int targetCount)
    {
        if (targetCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetCount), "The target count cannot be negative.");
        }
    }
}
