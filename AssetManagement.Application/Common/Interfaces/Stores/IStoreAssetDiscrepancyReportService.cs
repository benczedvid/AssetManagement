using AssetManagement.Application.Stores.AssetDiscrepancyReport;

namespace AssetManagement.Application.Common.Interfaces.Stores;

public interface IStoreAssetDiscrepancyReportService
{
    Task<StoreAssetDiscrepancyReportResult> SendAsync(CancellationToken cancellationToken);
}
