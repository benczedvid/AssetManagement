namespace AssetManagement.Application.Users.SynchronizeEntraUsers;

public sealed class SynchronizeEntraUsersOptions
{
    public const string SectionName = "EntraUserSynchronization";

    /// <summary>
    /// Runs the periodic synchronization in the background.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// The time between two synchronization runs.
    /// </summary>
    public TimeSpan Interval { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Also creates guest (B2B) users. Off by default.
    /// </summary>
    public bool IncludeGuestUsers { get; init; }
}
