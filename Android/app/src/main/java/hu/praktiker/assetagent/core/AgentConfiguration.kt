package hu.praktiker.assetagent.core

import android.content.Context
import android.content.RestrictionsManager

/**
 * The settings the app receives from Intune as managed configuration
 * (app configuration policy for managed devices).
 *
 * Android apps cannot read the serial number of the device themselves (Android 10+),
 * so Intune passes it with its "Serial number" variable.
 */
data class AgentConfiguration(
    val serverUrl: String?,
    val apiKey: String?,
    val serialNumber: String?,
    val reportIntervalMinutes: Long,
) {
    /** The names of the missing settings; empty when the app can report. */
    val missingSettings: List<String>
        get() = buildList {
            if (serverUrl.isNullOrBlank()) add(KEY_SERVER_URL)
            if (apiKey.isNullOrBlank()) add(KEY_API_KEY)
            if (serialNumber.isNullOrBlank()) add(KEY_SERIAL_NUMBER)
        }

    val isComplete: Boolean
        get() = missingSettings.isEmpty()

    companion object {
        const val KEY_SERVER_URL = "serverUrl"
        const val KEY_API_KEY = "apiKey"
        const val KEY_SERIAL_NUMBER = "serialNumber"
        const val KEY_REPORT_INTERVAL_MINUTES = "reportIntervalMinutes"

        const val DEFAULT_INTERVAL_MINUTES = 60L

        /** WorkManager does not run periodic work more often than every 15 minutes. */
        const val MINIMUM_INTERVAL_MINUTES = 15L

        fun load(context: Context): AgentConfiguration {
            val restrictionsManager = context.getSystemService(RestrictionsManager::class.java)
            val restrictions = restrictionsManager?.applicationRestrictions

            val interval = restrictions?.getInt(KEY_REPORT_INTERVAL_MINUTES, DEFAULT_INTERVAL_MINUTES.toInt())
                ?.toLong()
                ?: DEFAULT_INTERVAL_MINUTES

            return AgentConfiguration(
                serverUrl = restrictions?.getString(KEY_SERVER_URL)?.trim()?.trimEnd('/'),
                apiKey = restrictions?.getString(KEY_API_KEY)?.trim(),
                serialNumber = restrictions?.getString(KEY_SERIAL_NUMBER)?.trim(),
                reportIntervalMinutes = interval.coerceAtLeast(MINIMUM_INTERVAL_MINUTES),
            )
        }
    }
}
