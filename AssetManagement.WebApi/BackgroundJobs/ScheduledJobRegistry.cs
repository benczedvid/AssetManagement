using AssetManagement.Application.AssetMovements.AssetMovementReports;
using AssetManagement.Application.Inventories;
using AssetManagement.Application.Stores.AssetDiscrepancyReport;
using Quartz;

namespace AssetManagement.WebApi.BackgroundJobs;

/// <summary>
/// The scheduled jobs and the setting sections that drive them.
/// </summary>
public static class ScheduledJobRegistry
{
    public static IReadOnlyList<ScheduledJobRegistration> Jobs { get; } =
    [
        new(StartOfDayAssetReportOptions.SectionName, "start-of-day-asset-report", (quartz, key) => quartz.AddJob<StartOfDayAssetReportJob>(job => job.WithIdentity(key).StoreDurably())),
        new(EndOfDayAssetReportOptions.SectionName, "end-of-day-asset-report", (quartz, key) => quartz.AddJob<EndOfDayAssetReportJob>(job => job.WithIdentity(key).StoreDurably())),
        new(OverdueAssetReportOptions.SectionName, "overdue-asset-report", (quartz, key) => quartz.AddJob<OverdueAssetReportJob>(job => job.WithIdentity(key).StoreDurably())),
        new(StoreAssetDiscrepancyReportOptions.SectionName, "store-asset-discrepancy-report", (quartz, key) => quartz.AddJob<StoreAssetDiscrepancyReportJob>(job => job.WithIdentity(key).StoreDurably())),
        new(InventoryOptions.SectionName, "inventory-reminder", (quartz, key) => quartz.AddJob<InventoryReminderJob>(job => job.WithIdentity(key).StoreDurably())),
    ];

    public static ScheduledJobRegistration? Find(string sectionName) =>
        Jobs.FirstOrDefault(job => string.Equals(job.SectionName, sectionName, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Registers every job without a trigger. The triggers are created from the
    /// current settings by <see cref="QuartzScheduledJobService"/>, so a job that is
    /// disabled at startup can be enabled later without a restart.
    /// </summary>
    public static void AddScheduledJobs(this IQuartzBuilder quartz)
    {
        ArgumentNullException.ThrowIfNull(quartz);

        foreach (var job in Jobs)
        {
            job.Register(quartz, job.JobKey);
        }
    }
}

public sealed record ScheduledJobRegistration(
    string SectionName,
    string Name,
    Action<IQuartzBuilder, JobKey> Register)
{
    public JobKey JobKey { get; } = new($"{Name}-job");

    public TriggerKey TriggerKey { get; } = new($"{Name}-trigger");
}
