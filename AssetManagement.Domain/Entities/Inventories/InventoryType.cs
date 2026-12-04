namespace AssetManagement.Domain.Entities.Inventories;

/// <summary>
/// The kind of an inventory, which decides who counts it and which categories it covers.
/// </summary>
public enum InventoryType
{
    Unknown = 0,

    /// <summary>
    /// IT leltár: the IT department counts every asset category of the store.
    /// </summary>
    It = 1,

    /// <summary>
    /// Áruházi leltár: the store counts the selected asset categories.
    /// </summary>
    Store = 2
}
