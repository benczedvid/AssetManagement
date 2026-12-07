using AssetManagement.Application.Common.Interfaces.AssetMovements;
using AssetManagement.Application.Common.Interfaces.Email;
using AssetManagement.Application.Common.Interfaces.Stores;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManagement.Application.AssetMovements.AssetMovementReports;

public sealed class StartOfDayAssetReportService
    : DailyAssetReportService<StartOfDayAssetReportOptions>, IStartOfDayAssetReportService
{
    public StartOfDayAssetReportService(
        IUnreturnedEmployeeAssetReportRepository reportRepository,
        IEmailSender emailSender,
        IOptionsMonitor<StartOfDayAssetReportOptions> options,
        TimeProvider timeProvider,
        ILogger<StartOfDayAssetReportService> logger,
        IStoreRepository storeRepository)
        : base(reportRepository, emailSender, options, timeProvider, logger, storeRepository, "start-of-day")
    {
    }
}
