namespace AssetManagement.Application.Stores.AssetDiscrepancyReport;

public sealed class StoreAssetDiscrepancyReportOptions
{
    public const string SectionName = "StoreAssetDiscrepancyReport";
    public bool Enabled { get; init; }
    public string CronExpression { get; init; } = string.Empty;
    public string TimeZoneId { get; init; } = "Europe/Budapest";
    public string[] RecipientAddresses { get; init; } = [];
    public string Subject { get; init; } = "Eszközkezelő - Heti eltérés riport";

    /// <summary>
    /// Store numbers left out of the report, such as headquarters (999).
    /// </summary>
    public string[] ExcludedStoreNumbers { get; init; } = [];
    public bool TestMode { get; init; }
    public string? TestRecipientAddress { get; init; }
}
