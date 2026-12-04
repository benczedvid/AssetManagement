namespace AssetManagement.Domain.Entities.Inventories;

/// <summary>
/// What happened when an asset was scanned during an inventory.
/// </summary>
public enum InventoryScanOutcome
{
    Unknown = 0,

    /// <summary>
    /// An expected asset was marked as found.
    /// </summary>
    Found = 1,

    /// <summary>
    /// The expected asset had already been marked as found.
    /// </summary>
    AlreadyFound = 2,

    /// <summary>
    /// The asset was not expected and was recorded as an unexpected item.
    /// </summary>
    Unexpected = 3,

    /// <summary>
    /// The asset had already been recorded as an unexpected item.
    /// </summary>
    AlreadyUnexpected = 4
}
