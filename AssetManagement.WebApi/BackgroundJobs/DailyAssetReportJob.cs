using AssetManagement.Application.Common.Interfaces.AssetMovements;
using Microsoft.Extensions.Logging;
using Quartz;

namespace AssetManagement.WebApi.BackgroundJobs
{
    /// <summary>
    /// Runs a daily asset report service and logs its outcome.
    /// </summary>
    public abstract class DailyAssetReportJob<TReportService> : IJob
        where TReportService : IDailyAssetReportService
    {
        private readonly TReportService _reportService;
        private readonly ILogger _logger;
        private readonly string _reportName;

        protected DailyAssetReportJob(
            TReportService reportService,
            ILogger logger,
            string reportName)
        {
            ArgumentNullException.ThrowIfNull(reportService);
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentException.ThrowIfNullOrWhiteSpace(reportName);

            _reportService = reportService;
            _logger = logger;
            _reportName = reportName;
        }

        public async ValueTask Execute(
            IJobExecutionContext context,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(context);

            _logger.LogInformation(
                "The {ReportName} asset report job started. " +
                "FireInstanceId: {FireInstanceId}, " +
                "ScheduledFireTimeUtc: {ScheduledFireTimeUtc}",
                _reportName,
                context.FireInstanceId,
                context.ScheduledFireTimeUtc);

            try
            {
                var result = await _reportService.SendAsync(
                    cancellationToken);

                _logger.LogInformation(
                    "The {ReportName} asset report job completed. " +
                    "StoreCount: {StoreCount}, " +
                    "SentEmailCount: {SentEmailCount}, " +
                    "SkippedStoreCount: {SkippedStoreCount}, " +
                    "UnreturnedAssetCount: {UnreturnedAssetCount}, " +
                    "GeneratedAtUtc: {GeneratedAtUtc}",
                    _reportName,
                    result.StoreCount,
                    result.SentEmailCount,
                    result.SkippedStoreCount,
                    result.UnreturnedAssetCount,
                    result.GeneratedAtUtc);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(
                    "The {ReportName} asset report job was cancelled. " +
                    "FireInstanceId: {FireInstanceId}",
                    _reportName,
                    context.FireInstanceId);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "The {ReportName} asset report job failed. " +
                    "FireInstanceId: {FireInstanceId}",
                    _reportName,
                    context.FireInstanceId);

                throw new JobExecutionException(exception)
                {
                    RefireImmediately = false
                };
            }
        }
    }
}