using AssetManagement.Application.Common.Interfaces.Settings;

namespace AssetManagement.WebApi.BackgroundJobs;

/// <summary>
/// Creates the job triggers from the current settings at startup.
/// </summary>
/// <remarks>
/// Registered after the settings initialization service, so the triggers are built
/// from the values stored in the database. Later changes are applied by the
/// settings save handler through <see cref="IScheduleSynchronizer"/>.
/// </remarks>
public sealed class ScheduledJobSynchronizationService : IHostedService
{
    private readonly IScheduleSynchronizer _synchronizer;

    public ScheduledJobSynchronizationService(IScheduleSynchronizer synchronizer)
    {
        ArgumentNullException.ThrowIfNull(synchronizer);

        _synchronizer = synchronizer;
    }

    public Task StartAsync(CancellationToken cancellationToken) =>
        _synchronizer.ApplyAllAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
