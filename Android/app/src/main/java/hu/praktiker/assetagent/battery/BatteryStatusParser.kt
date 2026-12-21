package hu.praktiker.assetagent.battery

/**
 * Turns the extras of the sticky ACTION_BATTERY_CHANGED intent into a [BatteryStatus].
 *
 * It works on a plain key-value lookup, so it does not depend on Android classes and can be unit tested.
 *
 * - Standard Android extras (every device, also Urovo): level, scale, status, plugged, health,
 *   temperature (tenths of °C), voltage (mV); from Android 14 also the cycle count.
 * - Zebra PowerPrecision / PowerPrecision+ extras (Zebra EMDK "Battery Intent API"):
 *   health_percentage, battery_usage_numb, ratedcapacity, present_capacity, present_charge,
 *   total_cumulative_charge, battery_decommission, serialnumber, partnumber, mfd.
 *   https://techdocs.zebra.com/emdk-for-android/latest/guide/reference/refbatteryintent
 *   health_percentage is reported only by PowerPrecision+ batteries, battery_usage_numb only by
 *   PowerPrecision batteries. Without a cycle count the server estimates it from
 *   total_cumulative_charge / ratedcapacity.
 *
 * No Urovo-specific battery API is used: Urovo publishes none.
 */
object BatteryStatusParser {

    // android.os.BatteryManager constants, repeated here so the parser has no Android dependency.
    private const val EXTRA_LEVEL = "level"
    private const val EXTRA_SCALE = "scale"
    private const val EXTRA_STATUS = "status"
    private const val EXTRA_PLUGGED = "plugged"
    private const val EXTRA_HEALTH = "health"
    private const val EXTRA_TEMPERATURE = "temperature"
    private const val EXTRA_VOLTAGE = "voltage"

    /** BatteryManager.EXTRA_CYCLE_COUNT, Android 14 (API 34) and later. */
    private const val EXTRA_CYCLE_COUNT = "android.os.extra.CYCLE_COUNT"

    private const val ZEBRA_HEALTH_PERCENTAGE = "health_percentage"
    private const val ZEBRA_USAGE_NUMBER = "battery_usage_numb"
    private const val ZEBRA_RATED_CAPACITY = "ratedcapacity"
    private const val ZEBRA_PRESENT_CAPACITY = "present_capacity"
    private const val ZEBRA_PRESENT_CHARGE = "present_charge"
    private const val ZEBRA_TOTAL_CUMULATIVE_CHARGE = "total_cumulative_charge"
    private const val ZEBRA_DECOMMISSION = "battery_decommission"
    private const val ZEBRA_SERIAL_NUMBER = "serialnumber"
    private const val ZEBRA_PART_NUMBER = "partnumber"
    private const val ZEBRA_MANUFACTURE_DATE = "mfd"

    fun parse(
        extra: (String) -> Any?,
        recordedAtIso: String,
        deviceManufacturer: String?,
        deviceModel: String?,
    ): BatteryStatus {
        val level = int(extra(EXTRA_LEVEL))
        val scale = int(extra(EXTRA_SCALE))
        val levelPercent = if (level != null && scale != null && scale > 0 && level >= 0) {
            (level * 100 / scale).coerceIn(0, 100)
        } else {
            null
        }

        val (cycleCount, cycleCountSource) = cycleCount(extra)

        return BatteryStatus(
            recordedAtIso = recordedAtIso,
            levelPercent = levelPercent,
            chargingState = chargingState(int(extra(EXTRA_STATUS))),
            powerSource = powerSource(int(extra(EXTRA_PLUGGED))),
            health = health(int(extra(EXTRA_HEALTH))),
            temperatureCelsius = int(extra(EXTRA_TEMPERATURE))?.let { it / 10.0 },
            voltageMillivolts = int(extra(EXTRA_VOLTAGE))?.takeIf { it > 0 },
            healthPercent = int(extra(ZEBRA_HEALTH_PERCENTAGE))?.takeIf { it in 0..100 },
            cycleCount = cycleCount,
            cycleCountSource = cycleCountSource,
            ratedCapacityMah = positive(extra(ZEBRA_RATED_CAPACITY)),
            presentCapacityMah = positive(extra(ZEBRA_PRESENT_CAPACITY)),
            presentChargeMah = positive(extra(ZEBRA_PRESENT_CHARGE)),
            totalCumulativeChargeMah = positive(extra(ZEBRA_TOTAL_CUMULATIVE_CHARGE)),
            decommissionStatus = decommission(int(extra(ZEBRA_DECOMMISSION))),
            batterySerialNumber = text(extra(ZEBRA_SERIAL_NUMBER)),
            batteryPartNumber = text(extra(ZEBRA_PART_NUMBER)),
            batteryManufactureDate = text(extra(ZEBRA_MANUFACTURE_DATE)),
            deviceManufacturer = deviceManufacturer?.takeIf { it.isNotBlank() },
            deviceModel = deviceModel?.takeIf { it.isNotBlank() },
        )
    }

    private fun cycleCount(extra: (String) -> Any?): Pair<Int?, String?> {
        int(extra(ZEBRA_USAGE_NUMBER))?.takeIf { it >= 0 }?.let { return it to "Vendor" }
        int(extra(EXTRA_CYCLE_COUNT))?.takeIf { it > 0 }?.let { return it to "Android" }

        return null to null
    }

    // BatteryManager.BATTERY_STATUS_*
    private fun chargingState(value: Int?): String = when (value) {
        2 -> "Charging"
        3 -> "Discharging"
        4 -> "NotCharging"
        5 -> "Full"
        else -> "Unknown"
    }

    // BatteryManager.BATTERY_PLUGGED_* (bit flags); 0 means on battery.
    private fun powerSource(value: Int?): String = when {
        value == null -> "Unknown"
        value == 0 -> "None"
        value and 8 != 0 -> "Dock"
        value and 1 != 0 -> "Ac"
        value and 2 != 0 -> "Usb"
        value and 4 != 0 -> "Wireless"
        else -> "Unknown"
    }

    // BatteryManager.BATTERY_HEALTH_*
    private fun health(value: Int?): String = when (value) {
        2 -> "Good"
        3 -> "Overheat"
        4 -> "Dead"
        5 -> "OverVoltage"
        6 -> "Failure"
        7 -> "Cold"
        else -> "Unknown"
    }

    // Zebra battery_decommission: 0 good, 1 decommissioned, 2 unknown.
    private fun decommission(value: Int?): String? = when (value) {
        0 -> "Good"
        1 -> "Decommissioned"
        2 -> "Unknown"
        else -> null
    }

    private fun int(value: Any?): Int? = when (value) {
        is Int -> value
        is Long -> value.toInt()
        is Short -> value.toInt()
        is Byte -> value.toInt()
        is String -> value.trim().toIntOrNull()
        else -> null
    }

    private fun positive(value: Any?): Int? = int(value)?.takeIf { it > 0 }

    private fun text(value: Any?): String? = (value as? String)?.trim()?.takeIf { it.isNotEmpty() }
}
