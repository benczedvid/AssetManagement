using AssetManagement.Application.Common.Interfaces.Stores;
using Quartz;

namespace AssetManagement.WebApi.BackgroundJobs
{
    [DisallowConcurrentExecution]
    public sealed class StoreAssetDiscrepancyReportJob : IJob
    {
        private readonly IStoreAssetDiscrepancyReportService _reportService;
        private readonly ILogger<StoreAssetDiscrepancyReportJob> _logger;

        public StoreAssetDiscrepancyReportJob(IStoreAssetDiscrepancyReportService reportService, ILogger<StoreAssetDiscrepancyReportJob> logger)
        {
            ArgumentNullException.ThrowIfNull(reportService);
            ArgumentNullException.ThrowIfNull(logger);

            _reportService = reportService;
            _logger = logger;
        }

        public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(context);

            _logger.LogInformation(
                "The store asset discrepancy report job started. " +
                "FireInstanceId: {FireInstanceId}, " +
                "ScheduledFireTimeUtc: {ScheduledFireTimeUtc}",
                context.FireInstanceId,
                context.ScheduledFireTimeUtc);

            try
            {
                var result = await _reportService.SendAsync(cancellationToken);

                _logger.LogInformation(
                    "The store asset discrepancy report job completed. " +
                    "StoreCount: {StoreCount}, " +
                    "DiscrepancyRowCount: {DiscrepancyRowCount}, " +
                    "EmailSent: {EmailSent}, " +
                    "GeneratedAtUtc: {GeneratedAtUtc}",
                    result.StoreCount,
                    result.DiscrepancyRowCount,
                    result.EmailSent,
                    result.GeneratedAtUtc);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning("The store asset discrepancy report job was cancelled. FireInstanceId: {FireInstanceId}", context.FireInstanceId);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "The store asset discrepancy report job failed. FireInstanceId: {FireInstanceId}", context.FireInstanceId);

                throw new JobExecutionException(exception)
                {
                    RefireImmediately = false
                };
            }
        }
    }
}