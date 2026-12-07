namespace AssetManagement.Application.Settings.Definitions;

/// <summary>
/// A single editable setting: one property of an options class.
/// </summary>
public sealed class SettingFieldDefinition
{
    public SettingFieldDefinition(
        string sectionName,
        string propertyName,
        string label,
        SettingValueType type,
        string group,
        string? description = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentException.ThrowIfNullOrWhiteSpace(group);

        SectionName = sectionName;
        PropertyName = propertyName;
        Label = label;
        Type = type;
        Group = group;
        Description = description;
    }

    public string SectionName { get; }

    public string PropertyName { get; }

    /// <summary>
    /// The configuration key, for example <c>OverdueAssetReport:Subject</c>.
    /// </summary>
    public string Key => $"{SectionName}:{PropertyName}";

    public string Label { get; }

    public SettingValueType Type { get; }

    /// <summary>
    /// The heading under which the field is shown on the edit page.
    /// </summary>
    public string Group { get; }

    public string? Description { get; }
}
