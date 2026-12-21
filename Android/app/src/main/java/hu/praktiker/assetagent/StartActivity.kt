package hu.praktiker.assetagent

import android.app.Activity
import android.os.Bundle
import android.text.format.DateFormat
import android.widget.Toast
import hu.praktiker.assetagent.battery.BatteryModule
import hu.praktiker.assetagent.core.AgentConfiguration
import hu.praktiker.assetagent.core.AgentModules
import hu.praktiker.assetagent.core.AgentStatus

/**
 * Starts the background work, sends a report right away and shows a short status message.
 * It has no screen of its own: it closes immediately.
 */
class StartActivity : Activity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)

        AgentModules.scheduleAll(this)

        val configuration = AgentConfiguration.load(this)
        val message = if (!configuration.isComplete) {
            getString(R.string.status_missing_configuration, configuration.missingSettings.joinToString())
        } else {
            BatteryModule.reportNow(this)

            val lastSuccess = AgentStatus.lastSuccessMillis(this)
                ?.let { DateFormat.format("yyyy.MM.dd. HH:mm", it).toString() }
                ?: getString(R.string.status_never)

            getString(R.string.status_ok, lastSuccess)
        }

        Toast.makeText(this, message, Toast.LENGTH_LONG).show()
        finish()
    }
}
