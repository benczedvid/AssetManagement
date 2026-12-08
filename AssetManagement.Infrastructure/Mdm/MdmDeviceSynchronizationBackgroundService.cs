using AssetManagement.Application.Assets.SynchronizeMdmDevices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManagement.Infrastructure.Mdm;

/// <summary>
/// Runs the MDM device synchronization at startup and then once per interval (daily by default).
/// </summary>
public sealed class MdmDeviceSynchronizationBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<SynchronizeMdmDevicesOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MdmDeviceSynchronizationBackgroundService> _logger;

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
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var options = _options.CurrentValue;

                if (options.Enabled)
                {
                    await RunOnceAsync(stoppingToken);
                }

                await Task.Delay(options.Interval, _timeProvider, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected during application shutdown.
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();

            var handler = scope.ServiceProvider.GetRequiredService<SynchronizeMdmDevicesHandler>();

            await handler.HandleAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The MDM device synchronization failed.");
        }
    }
}
