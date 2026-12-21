package hu.praktiker.assetagent.core

import java.io.IOException
import java.net.HttpURLConnection
import java.net.URL
import org.json.JSONObject

/**
 * Sends data to the AssetManagement API, authenticated with the device API key.
 */
class AgentApiClient(private val configuration: AgentConfiguration) {

    sealed interface Result {
        data object Success : Result

        /** The request will not succeed by repeating it (bad key, unknown device, invalid data). */
        data class Rejected(val statusCode: Int) : Result

        /** A network or server error; the request can be repeated later. */
        data class TemporaryFailure(val reason: String) : Result
    }

    fun post(path: String, body: JSONObject): Result {
        val serverUrl = configuration.serverUrl
        val apiKey = configuration.apiKey

        if (serverUrl.isNullOrBlank() || apiKey.isNullOrBlank()) {
            return Result.Rejected(0)
        }

        val connection = try {
            URL(serverUrl + path).openConnection() as HttpURLConnection
        } catch (exception: IOException) {
            return Result.TemporaryFailure(exception.message ?: "connection failed")
        }

        return try {
            connection.requestMethod = "POST"
            connection.connectTimeout = TIMEOUT_MILLISECONDS
            connection.readTimeout = TIMEOUT_MILLISECONDS
            connection.doOutput = true
            connection.setRequestProperty("Content-Type", "application/json; charset=utf-8")
            connection.setRequestProperty("Accept", "application/json")
            connection.setRequestProperty(API_KEY_HEADER, apiKey)

            connection.outputStream.use { stream -> stream.write(body.toString().toByteArray(Charsets.UTF_8)) }

            when (val statusCode = connection.responseCode) {
                in 200..299 -> Result.Success
                408, 429, in 500..599 -> Result.TemporaryFailure("HTTP $statusCode")
                else -> Result.Rejected(statusCode)
            }
        } catch (exception: IOException) {
            Result.TemporaryFailure(exception.message ?: "request failed")
        } finally {
            connection.disconnect()
        }
    }

    companion object {
        const val API_KEY_HEADER = "X-Device-Api-Key"
        private const val TIMEOUT_MILLISECONDS = 30_000
    }
}
