namespace AssetManagement.Application.Settings.Definitions;

/// <summary>
/// The kind of settings page a section belongs to.
/// </summary>
public enum SettingSectionKind
{
    ScheduledEmail,
    UserSynchronization,
    MdmSynchronization,
}

/// <summary>
/// A group of editable settings that bind to one options class.
/// </summary>
public sealed class SettingSectionDefinition
{
    private readonly Dictionary<string, SettingFieldDefinition> _fieldsByKey;

    public SettingSectionDefinition(
        string name,
        Type optionsType,
        SettingSectionKind kind,
        string title,
        string description,
        string enabledProperty,
        string? scheduleProperty,
        string? timeZoneProperty,
        string? testModeProperty,
        string? intervalProperty,
        IReadOnlyList<(string Property, string Label, SettingValueType Type, string Group, string? Description)> fields)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(optionsType);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(enabledProperty);
        ArgumentNullException.ThrowIfNull(fields);

        Name = name;
        OptionsType = optionsType;
        Kind = kind;
        Title = title;
        Description = description;
        EnabledProperty = enabledProperty;
        ScheduleProperty = scheduleProperty;
        TimeZoneProperty = timeZoneProperty;
        TestModeProperty = testModeProperty;
        IntervalProperty = intervalProperty;
        Fields = fields
            .Select(field => new SettingFieldDefinition(name, field.Property, field.Label, field.Type, field.Group, field.Description))
            .ToArray();

        _fieldsByKey = Fields.ToDictionary(field => field.Key, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The configuration section name, for example <c>OverdueAssetReport</c>.
    /// </summary>
    public string Name { get; }

    public Type OptionsType { get; }

    public SettingSectionKind Kind { get; }

    public string Title { get; }

    public string Description { get; }

    public string EnabledProperty { get; }

    /// <summary>
    /// The property that holds the cron expression of the scheduled job, if the section has one.
    /// </summary>
    public string? ScheduleProperty { get; }

    public string? TimeZoneProperty { get; }

    public string? TestModeProperty { get; }

    public string? IntervalProperty { get; }

    public bool HasScheduledJob => ScheduleProperty is not null;

    public IReadOnlyList<SettingFieldDefinition> Fields { get; }

    public SettingFieldDefinition? FindField(string key) =>
        _fieldsByKey.GetValueOrDefault(key);
}
