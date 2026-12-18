namespace AssetManagement.Application.Assets.AssignAssetUser;

/// <summary>
/// Represents a request to assign an asset to an application user,
/// or to remove its current user assignment.
/// </summary>
/// <param name="UserId">
/// The identifier of the application user to assign the asset to,
/// or <see langword="null"/> to remove the current assignment.
/// </param>
/// <param name="Recapture">
/// Only with a <see langword="null"/> <paramref name="UserId"/>: the assignment is removed
/// because the recapture document was printed, so an asset in central or store use goes
/// back to headquarters. A plain removal keeps the status.
/// </param>
public sealed record AssignAssetUserRequest(Guid? UserId, bool Recapture = false);
