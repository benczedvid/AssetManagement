using AssetManagement.Domain.Entities.Users;

namespace AssetManagement.Application.Users.GetApplicationUsers;

/// <summary>
/// Represents an application user in the user list and in user selection.
/// </summary>
/// <param name="Id">
/// The unique identifier of the application user.
/// </param>
/// <param name="DisplayName">
/// The display name of the application user.
/// </param>
/// <param name="Mail">The e-mail address of the user, when known.</param>
/// <param name="Role">The application role assigned to the user.</param>
/// <param name="StoreNumber">The number of the store assigned to the user, when applicable.</param>
/// <param name="Department">The department of the user, when known.</param>
/// <param name="JobTitle">The job title of the user, when known.</param>
/// <param name="MobilePhone">The mobile phone number of the user, when known.</param>
/// <param name="IsActive">Whether the user can sign in to the application (enabled account with a valid role).</param>
/// <param name="LastLoginAtUtc">The time of the user's last login in UTC, when the user has logged in.</param>
public sealed record GetApplicationUsersResponse(
    Guid Id,
    string DisplayName,
    string? Mail,
    ApplicationRole Role,
    string? StoreNumber,
    string? Department,
    string? JobTitle,
    string? MobilePhone,
    bool IsActive,
    DateTime? LastLoginAtUtc);