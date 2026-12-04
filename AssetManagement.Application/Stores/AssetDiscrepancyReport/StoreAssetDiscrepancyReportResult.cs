namespace AssetManagement.Application.Stores.AssetDiscrepancyReport;

public sealed record StoreAssetDiscrepancyReportResult(
    int StoreCount,
    int DiscrepancyRowCount,
    bool EmailSent,
    DateTime GeneratedAtUtc);
