package hu.praktiker.assetagent

import android.app.Application
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.content.IntentFilter
import androidx.core.content.ContextCompat
import hu.praktiker.assetagent.core.AgentModules

class AssetAgentApplication : Application() {

    override fun onCreate() {
        super.onCreate()

        AgentModules.scheduleAll(this)

        // Intune can change the managed configuration while the process runs.
        ContextCompat.registerReceiver(
            this,
            object : BroadcastReceiver() {
                override fun onReceive(context: Context, intent: Intent) {
                    AgentModules.scheduleAll(context)
                }
            },
            IntentFilter(Intent.ACTION_APPLICATION_RESTRICTIONS_CHANGED),
            ContextCompat.RECEIVER_NOT_EXPORTED,
        )
    }
}
