namespace AssetManagement.Application.DeviceTelemetry.ReportBatteryStatus;

/// <summary>
/// The stored battery reading.
/// </summary>
public sealed record ReportBatteryStatusResponse(
    Guid ReadingId,
    Guid AssetId,
    DateTime RecordedAtUtc);
