namespace AssetManagement.Application.Common.Models;

/// <summary>
/// A change of a single Microsoft Entra ID user.
/// </summary>
/// <param name="EntraObjectId">The object identifier of the user.</param>
/// <param name="IsRemoved">The user was deleted or is no longer visible in the directory.</param>
/// <param name="IsMember">The user is a member (not a guest) of the tenant.</param>
/// <param name="Profile">The current profile of the user; <c>null</c> when removed.</param>
public sealed record EntraUserChange(
    Guid EntraObjectId,
    bool IsRemoved,
    bool IsMember,
    EntraUserProfile? Profile);

/// <summary>
/// The user changes returned by a delta query, and the link to request the next changes with.
/// </summary>
/// <param name="Changes">The changed users, at most once per user.</param>
/// <param name="DeltaLink">The link to request the next changes with.</param>
/// <param name="IsFullSynchronization">The result contains every user, not only the changed ones.</param>
public sealed record EntraUserChangeSet(
    IReadOnlyList<EntraUserChange> Changes,
    string DeltaLink,
    bool IsFullSynchronization);
