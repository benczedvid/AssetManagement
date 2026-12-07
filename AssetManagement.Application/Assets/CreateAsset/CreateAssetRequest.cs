using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Application.Assets.CreateAsset
{
    /// <summary>
    /// Represents a request to create a new asset.
    /// </summary>
    /// <param name="AssetName">The name of the asset.</param>
    /// <param name="AssetType">The type of the asset.</param>
    /// <param name="AssetStatus">The initial status of the asset.</param>
    /// <param name="AssetModelId">
    /// The catalog model of the asset. It must be active and belong to <paramref name="AssetType"/>;
    /// the manufacturer and model names are taken from it.
    /// </param>
    /// <param name="SerialNumber">The unique serial number of the asset.</param>
    /// <param name="MacAddress">The MAC address of the asset, when available.</param>
    /// <param name="WifimacAddress">The Wi-Fi MAC address of the asset, when available.</param>
    /// <param name="Imei">The IMEI number of the asset, when available.</param>
    /// <param name="OperatingSystem">The operating system installed on the asset, when available.</param>
    /// <param name="OperatingSystemVersion">The version of the installed operating system, when available.</param>
    /// <param name="AssignedEmployeeNumber">The employee number of the employee assigned to the asset, when applicable.</param>
    /// <param name="AssignedStoreId">The unique identifier of the store to which the asset is assigned.</param>
    /// <param name="AssignedUserId">The unique identifier of the application user assigned to the asset, when applicable.</param>
    /// <param name="AssignedVendorId">The unique identifier of the vendor associated with the asset, when applicable.</param>
    /// <param name="RfidTagId">The RFID tag identifier assigned to the asset, when available.</param>
    /// <param name="WarrantyEndDate">The date on which the asset warranty expires, when available.</param>
    public sealed record CreateAssetRequest(
        string AssetName,
        AssetType AssetType,
        AssetStatus AssetStatus,
        Guid AssetModelId,
        string SerialNumber,
        string? MacAddress,
        string? WifimacAddress,
        string? Imei,
        string? OperatingSystem,
        string? OperatingSystemVersion,
        string? AssignedEmployeeNumber,
        Guid AssignedStoreId,
        Guid? AssignedUserId,
        Guid? AssignedVendorId,
        string? RfidTagId,
        DateOnly? WarrantyEndDate
    );
}
