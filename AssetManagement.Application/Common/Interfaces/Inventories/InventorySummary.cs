using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Inventories;

namespace AssetManagement.Application.Common.Interfaces.Inventories;

/// <summary>
/// An inventory with the counts of its items, for lists.
/// </summary>
public sealed record InventorySummary(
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
    int ExpectedCount,
    int PendingCount,
    int FoundCount,
    int MissingCount,
    int UnexpectedCount);

/// <summary>
/// Filters of the inventory list. Null means no filter.
/// </summary>
public sealed record InventoryListFilter(
    Guid? StoreId = null,
    InventoryStatus? Status = null,
    InventoryType? Type = null);

/// <summary>
/// A store that can be selected on the launch screen.
/// </summary>
public sealed record InventoryStoreOption(
    Guid Id,
    string StoreNumber,
    string Name);
