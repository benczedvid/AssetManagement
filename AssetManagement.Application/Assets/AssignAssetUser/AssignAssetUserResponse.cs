namespace AssetManagement.Application.Assets.AssignAssetUser;

/// <summary>
/// Represents the user assignment of an asset after the operation.
/// </summary>
/// <param name="AssetId">The identifier of the asset.</param>
/// <param name="AssignedUserId">The identifier of the assigned application user, when assigned.</param>
/// <param name="AssignedUserName">The display name of the assigned application user, when assigned.</param>
public sealed record AssignAssetUserResponse(
    Guid AssetId,
    Guid? AssignedUserId,
    string? AssignedUserName);
