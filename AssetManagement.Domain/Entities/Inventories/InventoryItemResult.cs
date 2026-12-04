namespace AssetManagement.Domain.Entities.Inventories;

/// <summary>
/// The counting result of an inventory item.
/// </summary>
public enum InventoryItemResult
{
    Unknown = 0,

    /// <summary>
    /// An expected asset that has not been checked yet.
    /// </summary>
    Pending = 1,

    /// <summary>
    /// The asset was found at the store.
    /// </summary>
    Found = 2,

    /// <summary>
    /// The asset was not found at the store.
    /// </summary>
    Missing = 3,

    /// <summary>
    /// An asset that was found at the store, but was not expected there:
    /// it belongs to another store, to a category that is not counted,
    /// or it was not in an active status when the inventory started.
    /// </summary>
    Unexpected = 4
}
