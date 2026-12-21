namespace AssetManagement.Domain.Entities.DeviceTelemetry;

/// <summary>
/// Whether the battery is charging, from the Android <c>BatteryManager.EXTRA_STATUS</c> value.
/// </summary>
public enum BatteryChargingState
{
    Unknown = 0,
    Charging = 1,
    Discharging = 2,
    NotCharging = 3,
    Full = 4
}

/// <summary>
/// The power source the device is plugged into, from <c>BatteryManager.EXTRA_PLUGGED</c>.
/// </summary>
public enum BatteryPowerSource
{
    Unknown = 0,
    None = 1,
    Ac = 2,
    Usb = 3,
    Wireless = 4,
    Dock = 5
}

/// <summary>
/// The general battery health reported by Android (<c>BatteryManager.EXTRA_HEALTH</c>).
/// Every Android device reports it, unlike the Zebra health percentage.
/// </summary>
public enum BatteryHealth
{
    Unknown = 0,
    Good = 1,
    Overheat = 2,
    Dead = 3,
    OverVoltage = 4,
    Failure = 5,
    Cold = 6
}

/// <summary>
/// The Zebra decommission status of the battery (<c>battery_decommission</c>: 0 good, 1 decommissioned, 2 unknown).
/// </summary>
public enum BatteryDecommissionStatus
{
    Good = 0,
    Decommissioned = 1,
    Unknown = 2
}

/// <summary>
/// Where the charge cycle count of a reading comes from.
/// </summary>
public enum BatteryCycleCountSource
{
    /// <summary>The device vendor reported it (Zebra <c>battery_usage_numb</c>).</summary>
    Vendor = 0,

    /// <summary>Android 14 or later reported it (<c>BatteryManager.EXTRA_CYCLE_COUNT</c>).</summary>
    Android = 1,

    /// <summary>
    /// Estimated by the server: total cumulative charge divided by the rated capacity
    /// (Zebra PowerPrecision+ batteries do not report a cycle count).
    /// </summary>
    Estimated = 2
}
