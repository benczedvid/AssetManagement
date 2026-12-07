using AssetManagement.Application.Users.SynchronizeEntraUsers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManagement.Infrastructure.Identity.UserSynchronization;

/// <summary>
/// Runs the Entra ID user synchronization at startup and then periodically.
/// </summary>
/// <remarks>
/// The settings can be changed while the application runs: switching the
/// synchronization on or off and changing the interval take effect immediately,
/// without a restart. The next run is always the last run plus the current interval.
/// </remarks>
public sealed class EntraUserSynchronizationBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<SynchronizeEntraUsersOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<EntraUserSynchronizationBackgroundService> _logger;
    private TaskCompletionSource _settingsChanged = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public EntraUserSynchronizationBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptionsMonitor<SynchronizeEntraUsersOptions> options,
        TimeProvider timeProvider,
        ILogger<EntraUserSynchronizationBackgroundService> logger)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _scopeFactory = scopeFactory;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Entra user synchronization background service started.");

        using var changeRegistration = _options.OnChange(_ => Interlocked.Exchange(
            ref _settingsChanged,
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)).TrySetResult());

        DateTimeOffset? lastRunAt = null;
        bool? wasEnabled = null;

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                // Captured before reading the settings, so that a change made meanwhile is never missed.
                var settingsChanged = Volatile.Read(ref _settingsChanged).Task;
                var options = _options.CurrentValue;

                if (wasEnabled != options.Enabled)
                {
                    _logger.LogInformation(
                        options.Enabled
                            ? "Entra user synchronization is enabled. Interval: {Interval}"
                            : "Entra user synchronization is disabled.",
                        options.Interval);

                    wasEnabled = options.Enabled;
                }

                var waitTime = Timeout.InfiniteTimeSpan;

                if (options.Enabled)
                {
                    var now = _timeProvider.GetUtcNow();

                    if (lastRunAt is null || now >= lastRunAt.Value + options.Interval)
                    {
                        lastRunAt = now;
                        await RunOnceAsync(stoppingToken);
                    }

                    waitTime = lastRunAt.Value + options.Interval - _timeProvider.GetUtcNow();

                    if (waitTime < TimeSpan.Zero)
                    {
                        waitTime = TimeSpan.Zero;
                    }
                }

                await WaitForNextRunOrSettingsChangeAsync(waitTime, settingsChanged, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected during application shutdown.
        }
        finally
        {
            _logger.LogInformation("Entra user synchronization background service stopped.");
        }
    }

    private async Task WaitForNextRunOrSettingsChangeAsync(TimeSpan waitTime, Task settingsChanged, CancellationToken stoppingToken)
    {
        using var delayCancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var delay = Task.Delay(waitTime, _timeProvider, delayCancellation.Token);

        await Task.WhenAny(delay, settingsChanged);
        await delayCancellation.CancelAsync();

        stoppingToken.ThrowIfCancellationRequested();
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();

            var handler = scope.ServiceProvider.GetRequiredService<SynchronizeEntraUsersHandler>();

            await handler.HandleAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The Entra user synchronization failed.");
        }
    }
}
