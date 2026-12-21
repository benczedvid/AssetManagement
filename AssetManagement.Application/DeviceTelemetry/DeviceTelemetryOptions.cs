namespace AssetManagement.Application.DeviceTelemetry;

/// <summary>
/// Settings of the data sent by the device agent app (section <c>DeviceAgent</c>).
/// </summary>
/// <remarks>
/// The API keys of the devices are in the same section (<c>DeviceAgent:ApiKeys</c>); the Web API reads them.
/// </remarks>
public sealed class DeviceTelemetryOptions
{
    public const string SectionName = "DeviceAgent";

    /// <summary>
    /// Gets how many days of battery readings are kept per asset. Older readings are deleted when a new one arrives.
    /// </summary>
    public int BatteryReadingRetentionDays { get; init; } = 730;

    /// <summary>
    /// Gets the time zone of the days of the battery charts.
    /// </summary>
    public string TimeZoneId { get; init; } = "Europe/Budapest";
}
