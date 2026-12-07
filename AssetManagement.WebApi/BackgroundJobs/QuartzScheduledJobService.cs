using AssetManagement.Application.Common.Interfaces.Settings;
using AssetManagement.Application.Settings.Definitions;
using AssetManagement.Application.Settings.Runtime;
using Quartz;

namespace AssetManagement.WebApi.BackgroundJobs;

/// <summary>
/// Keeps the Quartz triggers in line with the current settings and exposes
/// next run times and manual runs to the settings pages.
/// </summary>
public sealed class QuartzScheduledJobService : IScheduledJobService, IScheduleSynchronizer
{
    private readonly ISchedulerFactory _schedulerFactory;
    private readonly IReadOnlyDictionary<string, ISettingsSectionAccessor> _accessors;
    private readonly ILogger<QuartzScheduledJobService> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public QuartzScheduledJobService(
        ISchedulerFactory schedulerFactory,
        IEnumerable<ISettingsSectionAccessor> accessors,
        ILogger<QuartzScheduledJobService> logger)
    {
        ArgumentNullException.ThrowIfNull(schedulerFactory);
        ArgumentNullException.ThrowIfNull(accessors);
        ArgumentNullException.ThrowIfNull(logger);

        _schedulerFactory = schedulerFactory;
        _accessors = accessors.ToDictionary(accessor => accessor.Section.Name, StringComparer.OrdinalIgnoreCase);
        _logger = logger;
    }

    public async Task<DateTimeOffset?> GetNextRunTimeAsync(string sectionName, CancellationToken cancellationToken = default)
    {
        var job = ScheduledJobRegistry.Find(sectionName);

        if (job is null)
        {
            return null;
        }

        var scheduler = await _schedulerFactory.GetScheduler(cancellationToken);
        var trigger = await scheduler.GetTrigger(job.TriggerKey, cancellationToken);

        return trigger?.NextFireTimeUtc;
    }

    public async Task TriggerNowAsync(string sectionName, CancellationToken cancellationToken = default)
    {
        var job = ScheduledJobRegistry.Find(sectionName)
            ?? throw new InvalidOperationException($"The section '{sectionName}' has no scheduled job.");

        var scheduler = await _schedulerFactory.GetScheduler(cancellationToken);

        await scheduler.TriggerJob(job.JobKey, new JobDataMap(), cancellationToken);
    }

    public async Task ApplyAllAsync(CancellationToken cancellationToken = default)
    {
        foreach (var job in ScheduledJobRegistry.Jobs)
        {
            await ApplyAsync(job.SectionName, cancellationToken);
        }
    }

    public async Task ApplyAsync(string sectionName, CancellationToken cancellationToken = default)
    {
        var job = ScheduledJobRegistry.Find(sectionName);

        if (job is null || !_accessors.TryGetValue(sectionName, out var accessor))
        {
            return;
        }

        var section = accessor.Section;
        var values = accessor.GetCurrentValues();
        var enabled = bool.TryParse(values.GetValueOrDefault($"{section.Name}:{section.EnabledProperty}"), out var isEnabled) && isEnabled;
        var cronExpression = values.GetValueOrDefault($"{section.Name}:{section.ScheduleProperty}");
        var timeZoneId = section.TimeZoneProperty is null ? null : values.GetValueOrDefault($"{section.Name}:{section.TimeZoneProperty}");

        await _lock.WaitAsync(cancellationToken);

        try
        {
            var scheduler = await _schedulerFactory.GetScheduler(cancellationToken);

            if (!enabled || string.IsNullOrWhiteSpace(cronExpression))
            {
                if (await scheduler.UnscheduleJob(job.TriggerKey, cancellationToken))
                {
                    _logger.LogInformation("The {JobName} job was unscheduled because it is disabled.", job.Name);
                }

                return;
            }

            if (!CronExpression.TryParse(cronExpression, out _))
            {
                _logger.LogError("The {JobName} job was not scheduled: invalid cron expression {CronExpression}.", job.Name, cronExpression);
                await scheduler.UnscheduleJob(job.TriggerKey, cancellationToken);
                return;
            }

            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(string.IsNullOrWhiteSpace(timeZoneId) ? "Europe/Budapest" : timeZoneId);

            var trigger = TriggerBuilder.Create()
                .WithIdentity(job.TriggerKey)
                .ForJob(job.JobKey)
                .WithCronSchedule(cronExpression, schedule => schedule
                    .InTimeZone(timeZone)
                    .WithMisfireInstruction(CronTriggerMisfireInstruction.FireAndProceed))
                .Build();

            if (await scheduler.Exists(job.TriggerKey, cancellationToken))
            {
                await scheduler.RescheduleJob(job.TriggerKey, trigger, cancellationToken);
            }
            else
            {
                await scheduler.ScheduleJob(trigger, default, cancellationToken);
            }

            _logger.LogInformation(
                "The {JobName} job is scheduled with {CronExpression} ({TimeZoneId}). Next run: {NextRunUtc}",
                job.Name,
                cronExpression,
                timeZone.Id,
                trigger.GetFireTimeAfter(DateTimeOffset.UtcNow));
        }
        finally
        {
            _lock.Release();
        }
    }
}
