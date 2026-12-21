package hu.praktiker.assetagent.core

import android.content.Context

/**
 * A feature of the agent, for example the battery report.
 *
 * Every module schedules its own background work. A new feature (inventory scanning, other device data)
 * is added as a new module in [AgentModules.all]; the shared parts (configuration, server client)
 * stay in the core package.
 */
interface AgentModule {
    /** A short, unique name, used for the names of the module's background work. */
    val name: String

    /** Schedules (or reschedules) the module's background work with the current configuration. */
    fun schedule(context: Context, configuration: AgentConfiguration)
}
