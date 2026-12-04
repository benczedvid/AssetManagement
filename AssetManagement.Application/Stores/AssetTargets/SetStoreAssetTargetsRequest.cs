using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Application.Stores.AssetTargets;

/// <summary>
/// Sets the target counts of a store. Asset types not listed are left unchanged.
/// </summary>
/// <param name="Targets">The targets to set or remove.</param>
public sealed record SetStoreAssetTargetsRequest(IReadOnlyList<StoreAssetTargetItemRequest> Targets);

/// <summary>
/// The target of one asset type.
/// </summary>
/// <param name="AssetType">The asset type. Unknown is not allowed.</param>
/// <param name="TargetCount">A zero or positive count, or null to remove the target.</param>
public sealed record StoreAssetTargetItemRequest(AssetType AssetType, int? TargetCount);
