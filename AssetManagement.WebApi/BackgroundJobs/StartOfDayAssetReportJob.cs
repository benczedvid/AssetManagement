using AssetManagement.Application.Common.Interfaces.AssetMovements;
using Microsoft.Extensions.Logging;
using Quartz;

namespace AssetManagement.WebApi.BackgroundJobs
{
    [DisallowConcurrentExecution]
    public sealed class StartOfDayAssetReportJob : DailyAssetReportJob<IStartOfDayAssetReportService>
    {
        public StartOfDayAssetReportJob(
            IStartOfDayAssetReportService reportService,
            ILogger<StartOfDayAssetReportJob> logger)
            : base(reportService, logger, "start-of-day")
        {
        }
    }
}
