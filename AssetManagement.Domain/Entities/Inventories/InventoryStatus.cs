namespace AssetManagement.Domain.Entities.Inventories;

/// <summary>
/// The lifecycle status of an inventory.
/// </summary>
public enum InventoryStatus
{
    Unknown = 0,

    /// <summary>
    /// The inventory was started and the items are being counted.
    /// </summary>
    InProgress = 1,

    /// <summary>
    /// The counting was finished and waits for the approval of IT.
    /// </summary>
    Submitted = 2,

    /// <summary>
    /// IT approved the result. The inventory is closed and read-only.
    /// </summary>
    Approved = 3,

    /// <summary>
    /// IT cancelled the inventory before approval. The inventory is closed and read-only.
    /// </summary>
    Cancelled = 4
}
