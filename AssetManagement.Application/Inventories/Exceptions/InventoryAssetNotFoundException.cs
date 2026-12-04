namespace AssetManagement.Application.Inventories.Exceptions;

/// <summary>
/// Represents a scan whose code matches no asset by inventory number, serial number or RFID tag.
/// </summary>
public sealed class InventoryAssetNotFoundException : Exception
{
    public string Code { get; }

    public InventoryAssetNotFoundException(string code)
        : base($"No asset has the inventory number, serial number or RFID tag '{code}'.")
    {
        Code = code;
    }
}
