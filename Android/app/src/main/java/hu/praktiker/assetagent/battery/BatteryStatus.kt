package hu.praktiker.assetagent.battery

import org.json.JSONObject

/**
 * One battery reading, in the format of the server endpoint
 * (POST /api/device-agent/battery-status). Null values are left out of the request.
 *
 * The enum values are the names the server expects (for example "Charging", "Ac", "Good").
 */
data class BatteryStatus(
    val recordedAtIso: String,
    val levelPercent: Int?,
    val chargingState: String,
    val powerSource: String,
    val health: String,
    val temperatureCelsius: Double?,
    val voltageMillivolts: Int?,
    val healthPercent: Int? = null,
    val cycleCount: Int? = null,
    val cycleCountSource: String? = null,
    val ratedCapacityMah: Int? = null,
    val presentCapacityMah: Int? = null,
    val presentChargeMah: Int? = null,
    val totalCumulativeChargeMah: Int? = null,
    val decommissionStatus: String? = null,
    val batterySerialNumber: String? = null,
    val batteryPartNumber: String? = null,
    val batteryManufactureDate: String? = null,
    val deviceManufacturer: String? = null,
    val deviceModel: String? = null,
) {
    fun toJson(serialNumber: String, agentVersion: String): JSONObject = JSONObject().apply {
        put("serialNumber", serialNumber)
        put("recordedAt", recordedAtIso)
        put("chargingState", chargingState)
        put("powerSource", powerSource)
        put("health", health)
        put("agentVersion", agentVersion)
        putIfNotNull("levelPercent", levelPercent)
        putIfNotNull("temperatureCelsius", temperatureCelsius)
        putIfNotNull("voltageMillivolts", voltageMillivolts)
        putIfNotNull("healthPercent", healthPercent)
        putIfNotNull("cycleCount", cycleCount)
        putIfNotNull("cycleCountSource", cycleCountSource)
        putIfNotNull("ratedCapacityMah", ratedCapacityMah)
        putIfNotNull("presentCapacityMah", presentCapacityMah)
        putIfNotNull("presentChargeMah", presentChargeMah)
        putIfNotNull("totalCumulativeChargeMah", totalCumulativeChargeMah)
        putIfNotNull("decommissionStatus", decommissionStatus)
        putIfNotNull("batterySerialNumber", batterySerialNumber)
        putIfNotNull("batteryPartNumber", batteryPartNumber)
        putIfNotNull("batteryManufactureDate", batteryManufactureDate)
        putIfNotNull("deviceManufacturer", deviceManufacturer)
        putIfNotNull("deviceModel", deviceModel)
    }

    private fun JSONObject.putIfNotNull(key: String, value: Any?) {
        if (value != null) put(key, value)
    }
}
