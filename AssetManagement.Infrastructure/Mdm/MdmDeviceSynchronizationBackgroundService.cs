using AssetManagement.Application.Assets.SynchronizeMdmDevices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManagement.Infrastructure.Mdm;

/// <summary>
/// Runs the MDM device synchronization at startup and then once per interval (daily by default).
/// </summary>
/// <remarks>
/// The settings can be changed on the Intune settings page while the application runs: switching
/// the synchronization on or off and changing the interval take effect immediately, without a
/// restart. The next run is always the last automatic run plus the current interval.
/// </remarks>
public sealed class MdmDeviceSynchronizationBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<SynchronizeMdmDevicesOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MdmDeviceSynchronizationBackgroundService> _logger;
    private TaskCompletionSource _settingsChanged = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public MdmDeviceSynchronizationBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptionsMonitor<SynchronizeMdmDevicesOptions> options,
        TimeProvider timeProvider,
        ILogger<MdmDeviceSynchronizationBackgroundService> logger)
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
        using var changeRegistration = _options.OnChange(_ => Interlocked.Exchange(
            ref _settingsChanged,
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)).TrySetResult());

        DateTimeOffset? lastRunAt = null;

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                // Captured before reading the settings, so that a change made meanwhile is never missed.
                var settingsChanged = Volatile.Read(ref _settingsChanged).Task;
                var options = _options.CurrentValue;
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

            var handler = scope.ServiceProvider.GetRequiredService<SynchronizeMdmDevicesHandler>();

            await handler.HandleAsync(startedBy: null, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (MdmSynchronizationAlreadyRunningException)
        {
            _logger.LogInformation("The scheduled MDM device synchronization was skipped, because a manual run is in progress.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The MDM device synchronization failed.");
        }
    }
}
