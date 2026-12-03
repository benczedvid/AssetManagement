namespace AssetManagement.Application.Assets.AssignAssetUser;

/// <summary>
/// Represents a request to assign an asset to an application user,
/// or to remove its current user assignment.
/// </summary>
/// <param name="UserId">
/// The identifier of the application user to assign the asset to,
/// or <see langword="null"/> to remove the current assignment.
/// </param>
public sealed record AssignAssetUserRequest(Guid? UserId);
