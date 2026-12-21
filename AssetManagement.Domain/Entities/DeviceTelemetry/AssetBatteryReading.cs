namespace AssetManagement.Domain.Entities.DeviceTelemetry;

/// <summary>
/// One battery status report of an asset's device, sent by the device agent app.
/// </summary>
/// <remarks>
/// The readings form a time series per asset, used for the battery charts on the asset details page.
/// The standard Android values (level, charging state, power source, health, temperature, voltage)
/// come from every device. The capacity, health percentage and cycle values come only from
/// Zebra PowerPrecision / PowerPrecision+ batteries, so they are optional.
/// </remarks>
public sealed class AssetBatteryReading
{
    public const int MaximumTextLength = 100;
    public const int MaximumBatteryIdentifierLength = 50;

    /// <summary>The largest believable value of a capacity or charge, in mAh.</summary>
    public const int MaximumCapacityMah = 100_000;

    /// <summary>The largest believable cumulative charge, in mAh.</summary>
    public const int MaximumCumulativeChargeMah = 2_000_000_000;

    /// <summary>The largest believable charge cycle count.</summary>
    public const int MaximumCycleCount = 100_000;

    public Guid Id { get; private set; }

    public Guid AssetId { get; private set; }

    /// <summary>
    /// Gets when the device read the values (UTC). It is never later than <see cref="ReceivedAtUtc"/>.
    /// </summary>
    public DateTime RecordedAtUtc { get; private set; }

    /// <summary>
    /// Gets when the server received the report (UTC).
    /// </summary>
    public DateTime ReceivedAtUtc { get; private set; }

    /// <summary>Gets the charge level, in percent (0–100).</summary>
    public int? LevelPercent { get; private set; }

    public BatteryChargingState ChargingState { get; private set; }

    public BatteryPowerSource PowerSource { get; private set; }

    public BatteryHealth Health { get; private set; }

    /// <summary>Gets the battery temperature, in degrees Celsius.</summary>
    public decimal? TemperatureCelsius { get; private set; }

    public int? VoltageMillivolts { get; private set; }

    /// <summary>Gets the battery health percentage (Zebra PowerPrecision+ <c>health_percentage</c>).</summary>
    public int? HealthPercent { get; private set; }

    /// <summary>Gets the number of charge cycles, see <see cref="CycleCountSource"/>.</summary>
    public int? CycleCount { get; private set; }

    public BatteryCycleCountSource? CycleCountSource { get; private set; }

    public int? RatedCapacityMah { get; private set; }

    public int? PresentCapacityMah { get; private set; }

    public int? PresentChargeMah { get; private set; }

    public int? TotalCumulativeChargeMah { get; private set; }

    public BatteryDecommissionStatus? DecommissionStatus { get; private set; }

    public string? BatterySerialNumber { get; private set; }

    public string? BatteryPartNumber { get; private set; }

    /// <summary>Gets the battery manufacture date as reported by the device (Zebra <c>mfd</c>, yyyy-mm-dd).</summary>
    public string? BatteryManufactureDate { get; private set; }

    public string? DeviceManufacturer { get; private set; }

    public string? DeviceModel { get; private set; }

    public string? AgentVersion { get; private set; }

    private AssetBatteryReading()
    {
    }

    /// <summary>
    /// Creates a reading. Values out of their valid range are rejected.
    /// </summary>
    /// <remarks>
    /// When the device reports no cycle count, but the total cumulative charge and the rated capacity are known
    /// (Zebra PowerPrecision+), the cycle count is estimated from them.
    /// A device clock ahead of the server is clamped to the receive time.
    /// </remarks>
    /// <exception cref="ArgumentException">The asset identifier is empty, or a value is out of its valid range.</exception>
    public static AssetBatteryReading Create(Guid assetId, DateTime? recordedAtUtc, DateTime receivedAtUtc, AssetBatteryReadingValues values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (assetId == Guid.Empty)
        {
            throw new ArgumentException("The asset identifier cannot be empty.", nameof(assetId));
        }

        EnsureDefined(values.ChargingState, nameof(values.ChargingState));
        EnsureDefined(values.PowerSource, nameof(values.PowerSource));
        EnsureDefined(values.Health, nameof(values.Health));
        EnsureDefined(values.DecommissionStatus, nameof(values.DecommissionStatus));
        EnsureDefined(values.CycleCountSource, nameof(values.CycleCountSource));

        EnsureRange(values.LevelPercent, 0, 100, nameof(values.LevelPercent));
        EnsureRange(values.HealthPercent, 0, 100, nameof(values.HealthPercent));
        EnsureRange(values.TemperatureCelsius, -50m, 150m, nameof(values.TemperatureCelsius));
        EnsureRange(values.VoltageMillivolts, 0, 100_000, nameof(values.VoltageMillivolts));
        EnsureRange(values.CycleCount, 0, MaximumCycleCount, nameof(values.CycleCount));
        EnsureRange(values.RatedCapacityMah, 0, MaximumCapacityMah, nameof(values.RatedCapacityMah));
        EnsureRange(values.PresentCapacityMah, 0, MaximumCapacityMah, nameof(values.PresentCapacityMah));
        EnsureRange(values.PresentChargeMah, 0, MaximumCapacityMah, nameof(values.PresentChargeMah));
        EnsureRange(values.TotalCumulativeChargeMah, 0, MaximumCumulativeChargeMah, nameof(values.TotalCumulativeChargeMah));

        if (values.CycleCount.HasValue && values.CycleCountSource is null)
        {
            throw new ArgumentException("The source of the cycle count is required.", nameof(values.CycleCountSource));
        }

        var (cycleCount, cycleCountSource) = ResolveCycleCount(values);
        var recordedAt = recordedAtUtc is { } recorded && recorded <= receivedAtUtc ? recorded : receivedAtUtc;

        return new AssetBatteryReading
        {
            Id = Guid.NewGuid(),
            AssetId = assetId,
            RecordedAtUtc = recordedAt,
            ReceivedAtUtc = receivedAtUtc,
            LevelPercent = values.LevelPercent,
            ChargingState = values.ChargingState,
            PowerSource = values.PowerSource,
            Health = values.Health,
            TemperatureCelsius = values.TemperatureCelsius is { } temperature ? Math.Round(temperature, 1) : null,
            VoltageMillivolts = values.VoltageMillivolts,
            HealthPercent = values.HealthPercent,
            CycleCount = cycleCount,
            CycleCountSource = cycleCountSource,
            RatedCapacityMah = values.RatedCapacityMah,
            PresentCapacityMah = values.PresentCapacityMah,
            PresentChargeMah = values.PresentChargeMah,
            TotalCumulativeChargeMah = values.TotalCumulativeChargeMah,
            DecommissionStatus = values.DecommissionStatus,
            BatterySerialNumber = Truncate(values.BatterySerialNumber, MaximumBatteryIdentifierLength),
            BatteryPartNumber = Truncate(values.BatteryPartNumber, MaximumBatteryIdentifierLength),
            BatteryManufactureDate = Truncate(values.BatteryManufactureDate, MaximumBatteryIdentifierLength),
            DeviceManufacturer = Truncate(values.DeviceManufacturer, MaximumTextLength),
            DeviceModel = Truncate(values.DeviceModel, MaximumTextLength),
            AgentVersion = Truncate(values.AgentVersion, MaximumTextLength)
        };
    }

    private static (int? CycleCount, BatteryCycleCountSource? Source) ResolveCycleCount(AssetBatteryReadingValues values)
    {
        if (values.CycleCount.HasValue)
        {
            return (values.CycleCount, values.CycleCountSource);
        }

        if (values.TotalCumulativeChargeMah is { } total && values.RatedCapacityMah is > 0 and var rated)
        {
            return ((int)Math.Min(MaximumCycleCount, total / rated), BatteryCycleCountSource.Estimated);
        }

        return (null, null);
    }

    private static void EnsureDefined<TEnum>(TEnum value, string parameterName)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "The value is invalid.");
        }
    }

    private static void EnsureDefined<TEnum>(TEnum? value, string parameterName)
        where TEnum : struct, Enum
    {
        if (value is { } defined)
        {
            EnsureDefined(defined, parameterName);
        }
    }

    private static void EnsureRange<T>(T? value, T minimum, T maximum, string parameterName)
        where T : struct, IComparable<T>
    {
        if (value is { } actual && (actual.CompareTo(minimum) < 0 || actual.CompareTo(maximum) > 0))
        {
            throw new ArgumentOutOfRangeException(parameterName, actual, $"The value must be between {minimum} and {maximum}.");
        }
    }

    private static string? Truncate(string? value, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();

        return trimmed.Length <= maximumLength ? trimmed : trimmed[..maximumLength];
    }
}

/// <summary>
/// The values of a battery reading, as the device reported them.
/// </summary>
public sealed record AssetBatteryReadingValues
{
    public int? LevelPercent { get; init; }
    public BatteryChargingState ChargingState { get; init; }
    public BatteryPowerSource PowerSource { get; init; }
    public BatteryHealth Health { get; init; }
    public decimal? TemperatureCelsius { get; init; }
    public int? VoltageMillivolts { get; init; }
    public int? HealthPercent { get; init; }
    public int? CycleCount { get; init; }
    public BatteryCycleCountSource? CycleCountSource { get; init; }
    public int? RatedCapacityMah { get; init; }
    public int? PresentCapacityMah { get; init; }
    public int? PresentChargeMah { get; init; }
    public int? TotalCumulativeChargeMah { get; init; }
    public BatteryDecommissionStatus? DecommissionStatus { get; init; }
    public string? BatterySerialNumber { get; init; }
    public string? BatteryPartNumber { get; init; }
    public string? BatteryManufactureDate { get; init; }
    public string? DeviceManufacturer { get; init; }
    public string? DeviceModel { get; init; }
    public string? AgentVersion { get; init; }
}
