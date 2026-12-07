namespace AssetManagement.Application.Common.Interfaces.Settings;

/// <summary>
/// Applies the current schedule settings to the background job scheduler.
/// </summary>
public interface IScheduleSynchronizer
{
    Task ApplyAsync(string sectionName, CancellationToken cancellationToken = default);

    Task ApplyAllAsync(CancellationToken cancellationToken = default);
}
