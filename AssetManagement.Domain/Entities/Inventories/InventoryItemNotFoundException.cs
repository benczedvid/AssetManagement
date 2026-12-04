namespace AssetManagement.Domain.Entities.Inventories;

/// <summary>
/// Represents an error that occurs when an inventory item cannot be found.
/// </summary>
public sealed class InventoryItemNotFoundException : Exception
{
    public Guid InventoryId { get; }

    public Guid ItemId { get; }

    public InventoryItemNotFoundException(Guid inventoryId, Guid itemId)
        : base($"The item '{itemId}' of the inventory '{inventoryId}' could not be found.")
    {
        InventoryId = inventoryId;
        ItemId = itemId;
    }
}
