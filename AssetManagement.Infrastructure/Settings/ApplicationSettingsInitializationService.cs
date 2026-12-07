using AssetManagement.Application.Settings.Runtime;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AssetManagement.Infrastructure.Settings;

/// <summary>
/// Copies the editable settings to the database on first start and loads them,
/// before the other background services start.
/// </summary>
/// <remarks>
/// It must be registered before every hosted service that reads these settings,
/// because hosted services are started one after the other in registration order.
/// If the database is not reachable or not migrated, the application does not start.
/// </remarks>
public sealed class ApplicationSettingsInitializationService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public ApplicationSettingsInitializationService(IServiceScopeFactory scopeFactory)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);

        _scopeFactory = scopeFactory;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        await scope.ServiceProvider
            .GetRequiredService<ApplicationSettingsInitializer>()
            .InitializeAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
