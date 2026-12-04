namespace AssetManagement.Application.Inventories.Exceptions;

/// <summary>
/// Represents an authorization failure for an inventory operation.
/// </summary>
public sealed class InventoryAccessDeniedException : Exception
{
    public InventoryAccessDeniedException(string message) : base(message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
    }
}
