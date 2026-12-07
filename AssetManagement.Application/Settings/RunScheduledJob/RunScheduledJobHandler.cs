using AssetManagement.Application.Common.Interfaces.Settings;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Application.Settings.Definitions;
using AssetManagement.Application.Settings.Exceptions;
using Microsoft.Extensions.Logging;

namespace AssetManagement.Application.Settings.RunScheduledJob;

/// <summary>
/// Runs the scheduled job of a setting section once, now, with its current settings
/// (including test mode).
/// </summary>
public sealed class RunScheduledJobHandler
{
    private readonly IScheduledJobService _scheduledJobService;
    private readonly ICurrentApplicationUserResolver _currentUserResolver;
    private readonly ILogger<RunScheduledJobHandler> _logger;

    public RunScheduledJobHandler(
        IScheduledJobService scheduledJobService,
        ICurrentApplicationUserResolver currentUserResolver,
        ILogger<RunScheduledJobHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(scheduledJobService);
        ArgumentNullException.ThrowIfNull(currentUserResolver);
        ArgumentNullException.ThrowIfNull(logger);

        _scheduledJobService = scheduledJobService;
        _currentUserResolver = currentUserResolver;
        _logger = logger;
    }

    public async Task HandleAsync(string sectionName, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

        var section = ApplicationSettingDefinitions.FindSection(sectionName)
            ?? throw new SettingSectionNotFoundException(sectionName);

        if (!section.HasScheduledJob)
        {
            throw new SettingSectionHasNoJobException(section.Name);
        }

        var user = await _currentUserResolver.ResolveAsync(cancellationToken);

        await _scheduledJobService.TriggerNowAsync(section.Name, cancellationToken);

        _logger.LogInformation("User {UserId} started the job of section {SectionName} manually.", user.Id, section.Name);
    }
}
