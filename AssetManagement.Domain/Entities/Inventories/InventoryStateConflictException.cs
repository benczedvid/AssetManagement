namespace AssetManagement.Domain.Entities.Inventories;

/// <summary>
/// Represents an inventory operation that is not allowed in the current state of the inventory or item.
/// </summary>
public sealed class InventoryStateConflictException : Exception
{
    public InventoryStateConflictException(string message) : base(message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
    }

    public InventoryStateConflictException(string message, Exception innerException) : base(message, innerException)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
    }
}
