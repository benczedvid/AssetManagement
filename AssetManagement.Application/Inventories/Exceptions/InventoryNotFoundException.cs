namespace AssetManagement.Application.Inventories.Exceptions;

/// <summary>
/// Represents an error that occurs when an inventory cannot be found.
/// </summary>
public sealed class InventoryNotFoundException : Exception
{
    public Guid InventoryId { get; }

    public InventoryNotFoundException(Guid inventoryId)
        : base($"The inventory with identifier '{inventoryId}' could not be found.")
    {
        InventoryId = inventoryId;
    }
}
