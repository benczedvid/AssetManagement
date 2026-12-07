using System.Reflection;
using AssetManagement.Application.Settings.Definitions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AssetManagement.Application.Settings.Runtime;

/// <summary>
/// Reads the current values of a setting section and validates proposed values
/// with the same rules that are checked at application start.
/// </summary>
public interface ISettingsSectionAccessor
{
    SettingSectionDefinition Section { get; }

    /// <summary>
    /// The current effective values in stored form, keyed by setting key.
    /// </summary>
    IReadOnlyDictionary<string, string?> GetCurrentValues();

    /// <summary>
    /// Validates the section as it would be after applying <paramref name="proposedValues"/>.
    /// Returns the validation errors keyed by setting key (an empty key for section-level errors).
    /// </summary>
    IReadOnlyDictionary<string, string[]> Validate(IReadOnlyDictionary<string, string?> proposedValues);
}

public sealed class SettingsSectionAccessor<TOptions> : ISettingsSectionAccessor
    where TOptions : class, new()
{
    private readonly IOptionsMonitor<TOptions> _optionsMonitor;
    private readonly IServiceProvider _serviceProvider;

    public SettingsSectionAccessor(IOptionsMonitor<TOptions> optionsMonitor, IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(optionsMonitor);
        ArgumentNullException.ThrowIfNull(serviceProvider);

        _optionsMonitor = optionsMonitor;
        _serviceProvider = serviceProvider;
        Section = ApplicationSettingDefinitions.FindSection(typeof(TOptions))
            ?? throw new InvalidOperationException($"No setting section is defined for '{typeof(TOptions).Name}'.");
    }

    public SettingSectionDefinition Section { get; }

    public IReadOnlyDictionary<string, string?> GetCurrentValues()
    {
        var current = _optionsMonitor.CurrentValue;

        return Section.Fields.ToDictionary(
            field => field.Key,
            field => SettingValueConverter.Read(current, field),
            StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyDictionary<string, string[]> Validate(IReadOnlyDictionary<string, string?> proposedValues)
    {
        ArgumentNullException.ThrowIfNull(proposedValues);

        var candidate = Clone(_optionsMonitor.CurrentValue);

        foreach (var field in Section.Fields)
        {
            if (proposedValues.TryGetValue(field.Key, out var storedValue))
            {
                SettingValueConverter.Write(candidate, field, storedValue);
            }
        }

        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var validator in _serviceProvider.GetServices<IValidateOptions<TOptions>>())
        {
            var result = validator.Validate(Options.DefaultName, candidate);

            if (!result.Failed)
            {
                continue;
            }

            foreach (var failure in result.Failures ?? [result.FailureMessage])
            {
                var key = FindKeyInMessage(failure);

                if (!errors.TryGetValue(key, out var messages))
                {
                    messages = [];
                    errors[key] = messages;
                }

                messages.Add(failure);
            }
        }

        return errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The startup validation messages start with the setting key
    /// (for example "OverdueAssetReport:Subject is required ..."),
    /// which lets the UI show the error next to the right field.
    /// </summary>
    private string FindKeyInMessage(string message) =>
        Section.Fields
            .OrderByDescending(field => field.Key.Length)
            .FirstOrDefault(field => message.StartsWith(field.Key, StringComparison.OrdinalIgnoreCase))
            ?.Key
        ?? string.Empty;

    private static TOptions Clone(TOptions source)
    {
        var clone = new TOptions();

        foreach (var property in typeof(TOptions).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.CanRead && property.CanWrite && property.GetIndexParameters().Length == 0)
            {
                property.SetValue(clone, property.GetValue(source));
            }
        }

        return clone;
    }
}
