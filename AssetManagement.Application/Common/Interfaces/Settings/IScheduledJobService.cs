namespace AssetManagement.Application.Common.Interfaces.Settings;

/// <summary>
/// Access to the background job scheduler for setting sections that drive a scheduled job.
/// </summary>
public interface IScheduledJobService
{
    /// <summary>
    /// The next time the job of the section runs, or <see langword="null"/> if it is not scheduled.
    /// </summary>
    Task<DateTimeOffset?> GetNextRunTimeAsync(string sectionName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the job of the section once, now, with its current settings.
    /// </summary>
    Task TriggerNowAsync(string sectionName, CancellationToken cancellationToken = default);
}
