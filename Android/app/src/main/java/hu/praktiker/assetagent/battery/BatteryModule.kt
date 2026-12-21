package hu.praktiker.assetagent.battery

import android.content.Context
import androidx.work.BackoffPolicy
import androidx.work.Constraints
import androidx.work.ExistingPeriodicWorkPolicy
import androidx.work.ExistingWorkPolicy
import androidx.work.NetworkType
import androidx.work.OneTimeWorkRequestBuilder
import androidx.work.PeriodicWorkRequestBuilder
import androidx.work.WorkManager
import hu.praktiker.assetagent.core.AgentConfiguration
import hu.praktiker.assetagent.core.AgentModule
import java.util.concurrent.TimeUnit

/**
 * Sends the battery state periodically (default: every 60 minutes, set in Intune).
 */
object BatteryModule : AgentModule {
    const val ENDPOINT = "/api/device-agent/battery-status"

    override val name: String = "battery"

    private val periodicWorkName = "$name-periodic"
    private val immediateWorkName = "$name-now"

    private val networkConstraints = Constraints.Builder()
        .setRequiredNetworkType(NetworkType.CONNECTED)
        .build()

    override fun schedule(context: Context, configuration: AgentConfiguration) {
        val workManager = WorkManager.getInstance(context)

        // The work is scheduled even without a complete configuration: Intune can deliver the
        // managed configuration later than the app, and the worker reads it again on every run.
        val request = PeriodicWorkRequestBuilder<BatteryReportWorker>(
            configuration.reportIntervalMinutes,
            TimeUnit.MINUTES,
        )
            .setConstraints(networkConstraints)
            .setBackoffCriteria(BackoffPolicy.EXPONENTIAL, 5, TimeUnit.MINUTES)
            .build()

        // UPDATE keeps the schedule but applies a changed interval.
        workManager.enqueueUniquePeriodicWork(periodicWorkName, ExistingPeriodicWorkPolicy.UPDATE, request)
    }

    /** Sends a report right away, for example when the app is started by hand. */
    fun reportNow(context: Context) {
        val request = OneTimeWorkRequestBuilder<BatteryReportWorker>()
            .setConstraints(networkConstraints)
            .build()

        WorkManager.getInstance(context).enqueueUniqueWork(immediateWorkName, ExistingWorkPolicy.REPLACE, request)
    }
}
