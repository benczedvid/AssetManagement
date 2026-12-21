package hu.praktiker.assetagent.battery

import android.content.Context
import android.content.Intent
import android.content.IntentFilter
import android.os.Build
import android.util.Log
import androidx.core.content.ContextCompat
import androidx.work.CoroutineWorker
import androidx.work.WorkerParameters
import hu.praktiker.assetagent.BuildConfig
import hu.praktiker.assetagent.core.AgentApiClient
import hu.praktiker.assetagent.core.AgentConfiguration
import hu.praktiker.assetagent.core.AgentStatus
import java.time.Instant
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext

/**
 * Reads the current battery state and sends it to the server.
 */
class BatteryReportWorker(context: Context, parameters: WorkerParameters) : CoroutineWorker(context, parameters) {

    override suspend fun doWork(): Result = withContext(Dispatchers.IO) {
        val configuration = AgentConfiguration.load(applicationContext)

        if (!configuration.isComplete) {
            // Not an error: Intune may not have delivered the configuration yet. The next run tries again.
            Log.w(TAG, "Missing managed configuration: ${configuration.missingSettings}")
            return@withContext Result.success()
        }

        // The battery broadcast is sticky: registering without a receiver returns the last one.
        val batteryIntent = ContextCompat.registerReceiver(
            applicationContext,
            null,
            IntentFilter(Intent.ACTION_BATTERY_CHANGED),
            ContextCompat.RECEIVER_NOT_EXPORTED,
        ) ?: return@withContext Result.retry()

        val extras = batteryIntent.extras

        @Suppress("DEPRECATION")
        val status = BatteryStatusParser.parse(
            extra = { key -> extras?.get(key) },
            recordedAtIso = Instant.now().toString(),
            deviceManufacturer = Build.MANUFACTURER,
            deviceModel = Build.MODEL,
        )

        if (BuildConfig.DEBUG) {
            Log.d(TAG, "Battery extras: ${extras?.keySet()?.joinToString { "$it=${extras.get(it)}" }}")
        }

        val body = status.toJson(configuration.serialNumber!!, BuildConfig.VERSION_NAME)

        when (val result = AgentApiClient(configuration).post(BatteryModule.ENDPOINT, body)) {
            AgentApiClient.Result.Success -> {
                AgentStatus.recordSuccess(applicationContext)
                Result.success()
            }
            is AgentApiClient.Result.Rejected -> {
                Log.w(TAG, "The server rejected the battery report (HTTP ${result.statusCode}).")
                Result.failure()
            }
            is AgentApiClient.Result.TemporaryFailure -> {
                Log.w(TAG, "Battery report failed, will retry: ${result.reason}")
                Result.retry()
            }
        }
    }

    private companion object {
        const val TAG = "BatteryReport"
    }
}
