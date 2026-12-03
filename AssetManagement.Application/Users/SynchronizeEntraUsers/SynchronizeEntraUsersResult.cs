namespace AssetManagement.Application.Users.SynchronizeEntraUsers;

public sealed record SynchronizeEntraUsersResult(
    bool WasFullSynchronization,
    int ReceivedChanges,
    int Created,
    int Updated,
    int Activated,
    int Deactivated,
    int Skipped);
