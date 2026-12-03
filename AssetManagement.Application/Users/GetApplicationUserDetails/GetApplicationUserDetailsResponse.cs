using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Users;

namespace AssetManagement.Application.Users.GetApplicationUserDetails;

/// <summary>
/// Represents an application user with the assets assigned to the user.
/// </summary>
public sealed record GetApplicationUserDetailsResponse(
    Guid Id,
    string DisplayName,
    string? FirstName,
    string? LastName,
    string? Mail,
    ApplicationRole Role,
    string? StoreNumber,
    string? StoreName,
    string? Department,
    string? JobTitle,
    string? MobilePhone,
    bool IsActive,
    DateTime? LastLoginAtUtc,
    IReadOnlyList<ApplicationUserAssetResponse> Assets);

/// <summary>
/// Represents an asset assigned to an application user.
/// </summary>
public sealed record ApplicationUserAssetResponse(
    Guid AssetId,
    int InventoryNumber,
    string AssetName,
    AssetType AssetType,
    AssetStatus AssetStatus,
    string Manufacturer,
    string Model,
    string SerialNumber,
    string? StoreNumber,
    string? StoreName,
    string? MacAddress,
    string? WiFiMacAddress);
