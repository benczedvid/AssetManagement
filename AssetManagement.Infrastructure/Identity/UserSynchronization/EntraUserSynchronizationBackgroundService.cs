using AssetManagement.Application.Users.SynchronizeEntraUsers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManagement.Infrastructure.Identity.UserSynchronization;

/// <summary>
/// Runs the Entra ID user synchronization at startup and then periodically.
/// </summary>
public sealed class EntraUserSynchronizationBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<SynchronizeEntraUsersOptions> _options;
    private readonly ILogger<EntraUserSynchronizationBackgroundService> _logger;

    public EntraUserSynchronizationBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptions<SynchronizeEntraUsersOptions> options,
        ILogger<EntraUserSynchronizationBackgroundService> logger)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Value.Enabled)
        {
            _logger.LogInformation("Entra user synchronization is disabled.");
            return;
        }

        _logger.LogInformation("Entra user synchronization background service started.");

        using var timer = new PeriodicTimer(_options.Value.Interval);

        try
        {
            await RunOnceAsync(stoppingToken);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunOnceAsync(stoppingToken);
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
