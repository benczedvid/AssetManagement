using AssetManagement.Application.Common.Interfaces.AssetMovements;
using Microsoft.Extensions.Logging;
using Quartz;

namespace AssetManagement.WebApi.BackgroundJobs
{
    [DisallowConcurrentExecution]
    public sealed class EndOfDayAssetReportJob : DailyAssetReportJob<IEndOfDayAssetReportService>
    {
        public EndOfDayAssetReportJob(
            IEndOfDayAssetReportService reportService,
            ILogger<EndOfDayAssetReportJob> logger)
            : base(reportService, logger, "end-of-day")
        {
        }
    }
}
