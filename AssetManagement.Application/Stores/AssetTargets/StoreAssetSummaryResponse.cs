using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Application.Stores.AssetTargets;

/// <summary>
/// The assets of a store per asset type, compared with the target counts.
/// </summary>
/// <param name="StoreId">The unique identifier of the store.</param>
/// <param name="Rows">One row per asset type that has assets at the store or a target.</param>
public sealed record StoreAssetSummaryResponse(
    Guid StoreId,
    IReadOnlyList<StoreAssetSummaryRowResponse> Rows);

/// <summary>
/// One asset type of a store.
/// </summary>
/// <param name="AssetType">The asset type.</param>
/// <param name="ActiveCount">Assets in the In_Store or Used_In_Store status.</param>
/// <param name="InactiveCount">Assets in any other status, except Disposed.</param>
/// <param name="TotalCount">ActiveCount + InactiveCount.</param>
/// <param name="TargetCount">The target count, or null when no target is set.</param>
/// <param name="Discrepancy">TotalCount - TargetCount, or null when no target is set.</param>
public sealed record StoreAssetSummaryRowResponse(
    AssetType AssetType,
    int ActiveCount,
    int InactiveCount,
    int TotalCount,
    int? TargetCount,
    int? Discrepancy);
