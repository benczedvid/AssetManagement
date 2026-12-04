using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Application.Common.Interfaces.Stores;

/// <summary>
/// The number of non-disposed assets of one type assigned to one store.
/// </summary>
/// <param name="StoreId">The store the assets are assigned to.</param>
/// <param name="AssetType">The asset type.</param>
/// <param name="ActiveCount">Assets in the In_Store or Used_In_Store status.</param>
/// <param name="InactiveCount">Assets in any other status, except Disposed.</param>
public sealed record StoreAssetCount(
    Guid StoreId,
    AssetType AssetType,
    int ActiveCount,
    int InactiveCount);
