package hu.praktiker.assetagent.core

import android.content.Context

/**
 * The time of the last successful report, kept for the status message of [hu.praktiker.assetagent.StartActivity].
 */
object AgentStatus {
    private const val PREFERENCES = "agent_status"
    private const val KEY_LAST_SUCCESS = "last_success_millis"

    fun recordSuccess(context: Context, timeMillis: Long = System.currentTimeMillis()) {
        context.getSharedPreferences(PREFERENCES, Context.MODE_PRIVATE)
            .edit()
            .putLong(KEY_LAST_SUCCESS, timeMillis)
            .apply()
    }

    fun lastSuccessMillis(context: Context): Long? {
        val value = context.getSharedPreferences(PREFERENCES, Context.MODE_PRIVATE).getLong(KEY_LAST_SUCCESS, 0L)

        return value.takeIf { it > 0L }
    }
}
