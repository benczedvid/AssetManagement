namespace AssetManagement.Application.Settings.Exceptions;

public sealed class SettingSectionNotFoundException(string sectionName)
    : Exception($"The setting section '{sectionName}' does not exist.");

/// <summary>
/// Thrown when the settings were changed by someone else since the client loaded them.
/// </summary>
public sealed class SettingsVersionConflictException()
    : Exception("The settings were changed by someone else in the meantime.");

/// <summary>
/// Thrown when a job cannot be started for the section (it has no scheduled job).
/// </summary>
public sealed class SettingSectionHasNoJobException(string sectionName)
    : Exception($"The setting section '{sectionName}' has no scheduled job.");

/// <summary>
/// Thrown when proposed setting values are invalid. The errors are keyed by setting key.
/// </summary>
public sealed class SettingsValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("One or more setting values are invalid.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
