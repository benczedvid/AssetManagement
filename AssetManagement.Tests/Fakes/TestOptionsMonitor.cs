using Microsoft.Extensions.Options;

namespace AssetManagement.Tests.Fakes;

/// <summary>
/// An options monitor with a fixed value that can be changed from a test.
/// </summary>
internal sealed class TestOptionsMonitor<TOptions>(TOptions value) : IOptionsMonitor<TOptions>
{
    private readonly List<Action<TOptions, string?>> _listeners = [];

    public TOptions CurrentValue { get; private set; } = value;

    public TOptions Get(string? name) => CurrentValue;

    public IDisposable OnChange(Action<TOptions, string?> listener)
    {
        _listeners.Add(listener);

        return new Subscription(() => _listeners.Remove(listener));
    }

    public void Set(TOptions value)
    {
        CurrentValue = value;

        foreach (var listener in _listeners.ToArray())
        {
            listener(value, Options.DefaultName);
        }
    }

    private sealed class Subscription(Action dispose) : IDisposable
    {
        public void Dispose() => dispose();
    }
}
