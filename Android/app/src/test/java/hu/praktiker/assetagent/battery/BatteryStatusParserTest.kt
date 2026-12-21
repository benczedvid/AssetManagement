package hu.praktiker.assetagent.battery

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test

class BatteryStatusParserTest {

    private fun parse(extras: Map<String, Any?>) =
        BatteryStatusParser.parse({ extras[it] }, "2026-12-21T10:00:00Z", "Zebra Technologies", "TC57")

    @Test
    fun `reads the standard Android extras`() {
        val status = parse(
            mapOf("level" to 64, "scale" to 100, "status" to 2, "plugged" to 1, "health" to 2, "temperature" to 314, "voltage" to 4100),
        )

        assertEquals(64, status.levelPercent)
        assertEquals("Charging", status.chargingState)
        assertEquals("Ac", status.powerSource)
        assertEquals("Good", status.health)
        assertEquals(31.4, status.temperatureCelsius!!, 0.001)
        assertNull(status.cycleCount)
    }

    @Test
    fun `reads the Zebra PowerPrecision plus extras`() {
        val status = parse(
            mapOf(
                "health_percentage" to 87,
                "ratedcapacity" to 4150,
                "present_capacity" to 3610,
                "total_cumulative_charge" to 498000,
                "battery_decommission" to 0,
                "serialnumber" to "T1234",
            ),
        )

        assertEquals(87, status.healthPercent)
        assertEquals(4150, status.ratedCapacityMah)
        assertEquals(3610, status.presentCapacityMah)
        assertEquals(498000, status.totalCumulativeChargeMah)
        assertEquals("Good", status.decommissionStatus)
        assertEquals("T1234", status.batterySerialNumber)
        // The server estimates the cycle count from the cumulative charge.
        assertNull(status.cycleCount)
    }

    @Test
    fun `prefers the Zebra cycle count to the Android one`() {
        val status = parse(mapOf("battery_usage_numb" to 312, "android.os.extra.CYCLE_COUNT" to 300))

        assertEquals(312, status.cycleCount)
        assertEquals("Vendor", status.cycleCountSource)
    }

    @Test
    fun `uses the Android 14 cycle count when there is no Zebra value`() {
        val status = parse(mapOf("android.os.extra.CYCLE_COUNT" to 300))

        assertEquals(300, status.cycleCount)
        assertEquals("Android", status.cycleCountSource)
    }

    @Test
    fun `maps an unplugged device and unknown values`() {
        val status = parse(mapOf("plugged" to 0, "status" to 99))

        assertEquals("None", status.powerSource)
        assertEquals("Unknown", status.chargingState)
        assertEquals("Unknown", status.health)
        assertNull(status.levelPercent)
    }
}
