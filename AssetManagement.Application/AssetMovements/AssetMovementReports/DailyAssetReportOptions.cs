namespace AssetManagement.Application.AssetMovements.AssetMovementReports;

/// <summary>
/// Settings shared by the start-of-day and end-of-day asset reports.
/// </summary>
public abstract class DailyAssetReportOptions
{
    public bool Enabled { get; init; }
    public string CronExpression { get; init; } = string.Empty;
    public string TimeZoneId { get; init; } = "Europe/Budapest";
    public string[] RecipientAddressesTemplate { get; init; } = [];
    public string SubjectTemplate { get; init; } = "Asset Management - Nem leadott eszközök - Áruház {0}";
    public bool SendEmptyReports { get; init; }
    public bool TestMode { get; init; }
    public string[] TestRecipientAddressesTemplate { get; init; } = [];
}
