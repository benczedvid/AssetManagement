using AssetManagement.Application.Common.Interfaces.AssetMovements;
using AssetManagement.Application.Common.Interfaces.Email;
using AssetManagement.Application.Common.Interfaces.Stores;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManagement.Application.AssetMovements.AssetMovementReports;

public sealed class EndOfDayAssetReportService
    : DailyAssetReportService<EndOfDayAssetReportOptions>, IEndOfDayAssetReportService
{
    public EndOfDayAssetReportService(
        IUnreturnedEmployeeAssetReportRepository reportRepository,
        IEmailSender emailSender,
        IOptionsMonitor<EndOfDayAssetReportOptions> options,
        TimeProvider timeProvider,
        ILogger<EndOfDayAssetReportService> logger,
        IStoreRepository storeRepository)
        : base(reportRepository, emailSender, options, timeProvider, logger, storeRepository, "end-of-day")
    {
    }
}
