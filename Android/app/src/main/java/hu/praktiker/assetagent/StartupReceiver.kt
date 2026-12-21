package hu.praktiker.assetagent

import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import hu.praktiker.assetagent.core.AgentModules

/**
 * Schedules the background work after a restart and after an app update.
 */
class StartupReceiver : BroadcastReceiver() {
    override fun onReceive(context: Context, intent: Intent) {
        when (intent.action) {
            Intent.ACTION_BOOT_COMPLETED, Intent.ACTION_MY_PACKAGE_REPLACED -> AgentModules.scheduleAll(context)
        }
    }
}
