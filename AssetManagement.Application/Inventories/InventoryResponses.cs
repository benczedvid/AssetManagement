using AssetManagement.Application.Common.Interfaces.Inventories;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Inventories;

namespace AssetManagement.Application.Inventories;

/// <summary>
/// The number of items per result.
/// </summary>
/// <param name="ExpectedCount">Items from the snapshot taken when the inventory started.</param>
/// <param name="PendingCount">Expected items not checked yet.</param>
/// <param name="FoundCount">Expected items found.</param>
/// <param name="MissingCount">Expected items missing.</param>
/// <param name="UnexpectedCount">Assets found but not expected.</param>
public sealed record InventoryCountsResponse(
    int ExpectedCount,
    int PendingCount,
    int FoundCount,
    int MissingCount,
    int UnexpectedCount);

public sealed record InventoryListItemResponse(
    Guid Id,
    string Code,
    InventoryType Type,
    InventoryStatus Status,
    Guid StoreId,
    string StoreNumber,
    string StoreName,
    IReadOnlyList<AssetType> AssetTypes,
    DateOnly DueDate,
    DateTime CreatedAtUtc,
    string CreatedByUserName,
    DateTime? SubmittedAtUtc,
    DateTime? ClosedAtUtc,
    InventoryCountsResponse Counts)
{
    internal static InventoryListItemResponse From(InventorySummary summary) => new(
        summary.Id,
        summary.Code,
        summary.Type,
        summary.Status,
        summary.StoreId,
        summary.StoreNumber,
        summary.StoreName,
        summary.AssetTypes,
        summary.DueDate,
        summary.CreatedAtUtc,
        summary.CreatedByUserName,
        summary.SubmittedAtUtc,
        summary.ClosedAtUtc,
        new InventoryCountsResponse(
            summary.ExpectedCount,
            summary.PendingCount,
            summary.FoundCount,
            summary.MissingCount,
            summary.UnexpectedCount));
}

public sealed record GetInventoriesResponse(IReadOnlyList<InventoryListItemResponse> Items);

/// <summary>
/// One item of an inventory.
/// </summary>
/// <param name="Id">The ID of the inventory item.</param>
/// <param name="AssetId">The ID of the asset.</param>
/// <param name="InventoryNumber">The inventory number; returned only on IT inventories to central users, otherwise null.</param>
/// <param name="AssetName">The name of the asset.</param>
/// <param name="AssetType">The type of the asset.</param>
/// <param name="Manufacturer">The manufacturer of the asset.</param>
/// <param name="Model">The model of the asset.</param>
/// <param name="SerialNumber">The serial number of the asset.</param>
/// <param name="RfidTagId">The RFID tag ID of the asset.</param>
/// <param name="AssetStatusAtStart">The status of the asset at the start of the inventory.</param>
/// <param name="IsExpected">True if the asset is expected in the inventory.</param>
/// <param name="Result">The result of the inventory item.</param>
/// <param name="MissingBySubmission">True when the item became missing because it was still pending when the counting was submitted.</param>
/// <param name="CheckedByUserName">The username of the user who checked the item.</param>
/// <param name="CheckedAtUtc">The UTC timestamp when the item was checked.</param>
/// <param name="Note">A note about the inventory item.</param>
/// <param name="ResponsibleStoreNumber">The responsible store of the asset when the item was created, when it differs from the inventory's store.</param>
/// <param name="ResponsibleStoreName">The name of the responsible store.</param>
/// <param name="CurrentAssetStatus">The current status of the asset.</param>
/// <param name="CurrentStoreNumber">The number of the current store.</param>
/// <param name="CurrentStoreName">The name of the current store.</param>
/// <param name="ChangedSinceStart">True when the status or the responsible store of the asset changed since the item was created.</param>
public sealed record InventoryItemResponse(
    Guid Id,
    Guid AssetId,
    int? InventoryNumber,
    string AssetName,
    AssetType AssetType,
    string Manufacturer,
    string Model,
    string SerialNumber,
    string? RfidTagId,
    AssetStatus AssetStatusAtStart,
    bool IsExpected,
    InventoryItemResult Result,
    bool MissingBySubmission,
    string? CheckedByUserName,
    DateTime? CheckedAtUtc,
    string? Note,
    string? ResponsibleStoreNumber,
    string? ResponsibleStoreName,
    AssetStatus? CurrentAssetStatus,
    string? CurrentStoreNumber,
    string? CurrentStoreName,
    bool ChangedSinceStart);

public sealed record InventoryDetailsResponse(
    Guid Id,
    string Code,
    InventoryType Type,
    InventoryStatus Status,
    Guid StoreId,
    string StoreNumber,
    string StoreName,
    IReadOnlyList<AssetType> AssetTypes,
    DateOnly DueDate,
    string? Note,
    string CreatedByUserName,
    DateTime CreatedAtUtc,
    string? SubmittedByUserName,
    DateTime? SubmittedAtUtc,
    string? ClosedByUserName,
    DateTime? ClosedAtUtc,
    InventoryCountsResponse Counts,
    IReadOnlyList<InventoryItemResponse> Items,
    IReadOnlyList<InventoryInactiveAssetResponse> InactiveAssets,
    bool CanCount,
    bool CanManage);

/// <summary>
/// An asset of the store in the inventory's categories that is in service, on the way or at the
/// headquarters. It is shown for information only while the inventory is open, and cannot be counted.
/// The inventory number is returned only on IT inventories to central users, otherwise null.
/// </summary>
public sealed record InventoryInactiveAssetResponse(
    Guid AssetId,
    int? InventoryNumber,
    string AssetName,
    AssetType AssetType,
    string Manufacturer,
    string Model,
    string SerialNumber,
    string? RfidTagId,
    AssetStatus AssetStatus);

public sealed record ScanInventoryItemResponse(
    InventoryScanOutcome Outcome,
    InventoryItemResponse Item,
    InventoryCountsResponse Counts);

public sealed record InventoryPreviewRowResponse(
    AssetType AssetType,
    int ExpectedCount,
    int OtherCount,
    DateTime? LastInventoryAtUtc,
    InventoryType? LastInventoryType);

/// <summary>
/// What the launch screen shows for a store.
/// </summary>
/// <param name="StoreId">The ID of the store.</param>
/// <param name="StoreNumber">The number of the store.</param>
/// <param name="StoreName">The name of the store.</param>
/// <param name="Rows">One row per countable asset type. ExpectedCount: active assets (In_Store, Used_In_Store). OtherCount: other non-disposed assets, for information.</param>
/// <param name="OpenInventory">The open inventory of the store, if there is one; a new one cannot be started until it is closed.</param>
public sealed record InventoryPreviewResponse(
    Guid StoreId,
    string StoreNumber,
    string StoreName,
    IReadOnlyList<InventoryPreviewRowResponse> Rows,
    InventoryListItemResponse? OpenInventory);

public sealed record CreateInventoryRequest(
    Guid StoreId,
    InventoryType Type,
    IReadOnlyList<AssetType>? AssetTypes,
    DateOnly DueDate,
    string? Note);

public sealed record MarkInventoryItemRequest(
    InventoryItemResult Result,
    string? Note);

public sealed record ScanInventoryItemRequest(string Code);
