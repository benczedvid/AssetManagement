namespace AssetManagement.Domain.Entities.Settings;

/// <summary>
/// An append-only audit entry of a single setting change.
/// </summary>
/// <remarks>
/// Entries are never updated or deleted.
/// </remarks>
public sealed class ApplicationSettingChange
{
    public Guid Id { get; private set; }

    public string Key { get; private set; } = null!;

    public string? OldValue { get; private set; }

    public string? NewValue { get; private set; }

    public DateTime ChangedAtUtc { get; private set; }

    public Guid ChangedByUserId { get; private set; }

    public string ChangedByDisplayName { get; private set; } = null!;

    private ApplicationSettingChange()
    {
    }

    private ApplicationSettingChange(Guid id, string key, string? oldValue, string? newValue, DateTime changedAtUtc, Guid changedByUserId, string changedByDisplayName)
    {
        Id = id;
        Key = key;
        OldValue = oldValue;
        NewValue = newValue;
        ChangedAtUtc = changedAtUtc;
        ChangedByUserId = changedByUserId;
        ChangedByDisplayName = changedByDisplayName;
    }

    public static ApplicationSettingChange Create(string key, string? oldValue, string? newValue, DateTime changedAtUtc, Guid changedByUserId, string changedByDisplayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(changedByDisplayName);

        if (changedByUserId == Guid.Empty)
        {
            throw new ArgumentException("The user identifier cannot be empty.", nameof(changedByUserId));
        }

        return new ApplicationSettingChange(Guid.NewGuid(), key, oldValue, newValue, changedAtUtc, changedByUserId, changedByDisplayName);
    }
}
