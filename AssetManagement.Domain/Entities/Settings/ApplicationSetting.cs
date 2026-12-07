namespace AssetManagement.Domain.Entities.Settings;

/// <summary>
/// A runtime-editable application setting, stored by its configuration key
/// (for example <c>OverdueAssetReport:Subject</c>).
/// </summary>
/// <remarks>
/// Only keys listed in the application's setting definitions are ever read or written.
/// Secrets (connection strings, client secrets, API keys) are never stored here.
/// </remarks>
public sealed class ApplicationSetting
{
    public const int MaxKeyLength = 200;

    public string Key { get; private set; } = null!;

    /// <summary>
    /// The value in its serialized form. Lists are stored as a JSON array.
    /// </summary>
    public string? Value { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public Guid? UpdatedByUserId { get; private set; }

    public string? UpdatedByDisplayName { get; private set; }

    private ApplicationSetting()
    {
    }

    private ApplicationSetting(string key, string? value, DateTime updatedAtUtc, Guid? updatedByUserId, string? updatedByDisplayName)
    {
        Key = key;
        Value = value;
        UpdatedAtUtc = updatedAtUtc;
        UpdatedByUserId = updatedByUserId;
        UpdatedByDisplayName = updatedByDisplayName;
    }

    /// <summary>
    /// Creates the initial value of a setting, copied from the configuration files.
    /// </summary>
    public static ApplicationSetting CreateInitial(string key, string? value, DateTime createdAtUtc)
    {
        ValidateKey(key);

        return new ApplicationSetting(key, value, createdAtUtc, null, null);
    }

    public static ApplicationSetting Create(string key, string? value, DateTime updatedAtUtc, Guid updatedByUserId, string updatedByDisplayName)
    {
        ValidateKey(key);
        ValidateUser(updatedByUserId, updatedByDisplayName);

        return new ApplicationSetting(key, value, updatedAtUtc, updatedByUserId, updatedByDisplayName);
    }

    public void Update(string? value, DateTime updatedAtUtc, Guid updatedByUserId, string updatedByDisplayName)
    {
        ValidateUser(updatedByUserId, updatedByDisplayName);

        Value = value;
        UpdatedAtUtc = updatedAtUtc;
        UpdatedByUserId = updatedByUserId;
        UpdatedByDisplayName = updatedByDisplayName;
    }

    private static void ValidateKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (key.Length > MaxKeyLength)
        {
            throw new ArgumentException($"The setting key cannot be longer than {MaxKeyLength} characters.", nameof(key));
        }
    }

    private static void ValidateUser(Guid userId, string displayName)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("The user identifier cannot be empty.", nameof(userId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
    }
}
