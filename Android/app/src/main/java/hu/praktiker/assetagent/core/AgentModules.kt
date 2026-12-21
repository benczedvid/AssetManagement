package hu.praktiker.assetagent.core

import android.content.Context
import hu.praktiker.assetagent.battery.BatteryModule

/**
 * The modules of the agent. Add new features here.
 */
object AgentModules {
    val all: List<AgentModule> = listOf(
        BatteryModule,
    )

    fun scheduleAll(context: Context) {
        val configuration = AgentConfiguration.load(context)

        all.forEach { module -> module.schedule(context, configuration) }
    }
}
