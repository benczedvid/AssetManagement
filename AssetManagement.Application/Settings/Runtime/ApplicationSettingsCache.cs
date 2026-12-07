using Microsoft.Extensions.Primitives;

namespace AssetManagement.Application.Settings.Runtime;

/// <summary>
/// Holds the setting values loaded from the database and signals when they change.
/// </summary>
/// <remarks>
/// Registered as a singleton. Options classes listed in
/// <see cref="Definitions.ApplicationSettingDefinitions"/> are post-configured
/// from this cache, and <see cref="Microsoft.Extensions.Options.IOptionsMonitor{TOptions}"/>
/// recomputes them whenever <see cref="Replace"/> is called.
/// </remarks>
public sealed class ApplicationSettingsCache
{
    private readonly object _lock = new();
    private IReadOnlyDictionary<string, string?> _values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource _changeTokenSource = new();

    public bool IsLoaded { get; private set; }

    public bool TryGetValue(string key, out string? value) =>
        _values.TryGetValue(key, out value);

    public void Replace(IEnumerable<KeyValuePair<string, string?>> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        CancellationTokenSource previousTokenSource;

        lock (_lock)
        {
            _values = new Dictionary<string, string?>(values, StringComparer.OrdinalIgnoreCase);
            IsLoaded = true;
            previousTokenSource = _changeTokenSource;
            _changeTokenSource = new CancellationTokenSource();
        }

        previousTokenSource.Cancel();
        previousTokenSource.Dispose();
    }

    public IChangeToken GetChangeToken()
    {
        lock (_lock)
        {
            return new CancellationChangeToken(_changeTokenSource.Token);
        }
    }
}
