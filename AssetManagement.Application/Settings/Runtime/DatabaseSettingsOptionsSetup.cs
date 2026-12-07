using AssetManagement.Application.Settings.Definitions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace AssetManagement.Application.Settings.Runtime;

/// <summary>
/// Overrides the values bound from the configuration files with the values stored in the database.
/// </summary>
/// <remarks>
/// Runs after configuration binding, so the database always wins over appsettings and
/// environment variables for the allow-listed keys. Keys missing from the database keep
/// their configuration value. Lists are replaced as a whole, never merged.
/// </remarks>
public sealed class DatabaseSettingsOptionsSetup<TOptions> :
    IPostConfigureOptions<TOptions>,
    IOptionsChangeTokenSource<TOptions>
    where TOptions : class
{
    private readonly ApplicationSettingsCache _cache;
    private readonly SettingSectionDefinition _section;

    public DatabaseSettingsOptionsSetup(ApplicationSettingsCache cache)
    {
        ArgumentNullException.ThrowIfNull(cache);

        _cache = cache;
        _section = ApplicationSettingDefinitions.FindSection(typeof(TOptions))
            ?? throw new InvalidOperationException($"No setting section is defined for '{typeof(TOptions).Name}'.");
    }

    public string? Name => Options.DefaultName;

    public void PostConfigure(string? name, TOptions options)
    {
        if (name != Options.DefaultName)
        {
            return;
        }

        foreach (var field in _section.Fields)
        {
            if (_cache.TryGetValue(field.Key, out var storedValue))
            {
                SettingValueConverter.Write(options, field, storedValue);
            }
        }
    }

    public IChangeToken GetChangeToken() => _cache.GetChangeToken();
}
