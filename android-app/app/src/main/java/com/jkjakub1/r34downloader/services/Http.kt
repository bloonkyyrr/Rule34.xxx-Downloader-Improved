package com.jkjakub1.r34downloader.services

import java.io.IOException
import java.io.InterruptedIOException
import java.net.HttpURLConnection
import java.net.SocketTimeoutException
import java.net.URL
import java.net.UnknownHostException

/** Raised for a permanent (non retryable) HTTP status code. */
class HttpStatusFailure(val code: Int) : Exception("HTTP $code")

/** Shared HTTP plumbing: the desktop cookies, headers and retry math. */
object Http {

    const val USER_AGENT =
        "Mozilla/5.0 (Linux; Android 14) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/141.0.0.0 Mobile Safari/537.36"

    private const val REFERER = "https://rule34.xxx/"
    private const val ACCEPT =
        "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8"

    fun open(url: String, readTimeoutMs: Int = 300_000): HttpURLConnection {
        val connection = URL(url).openConnection() as HttpURLConnection
        connection.instanceFollowRedirects = true
        connection.connectTimeout = 30_000
        connection.readTimeout = readTimeoutMs
        connection.setRequestProperty("User-Agent", USER_AGENT)
        connection.setRequestProperty("Referer", REFERER)
        connection.setRequestProperty("Accept", ACCEPT)
        connection.setRequestProperty("Cookie", "gdpr=1; gdpr-consent=1")
        return connection
    }

    fun isTransientStatus(code: Int): Boolean = code == 408 || code == 429 || code >= 500

    fun networkDelay(attempt: Int): Int {
        val exponent = (attempt - 1).coerceIn(0, 5)
        return minOf(1000 * (1 shl exponent), 30_000)
    }

    fun retryDelay(connection: HttpURLConnection, attempt: Int): Int {
        val header = connection.getHeaderField("Retry-After")?.trim()
        if (!header.isNullOrEmpty()) {
            header.toIntOrNull()?.let { return minOf(it * 1000, 30_000) }
        }
        return networkDelay(attempt)
    }

    fun isTransient(throwable: Throwable): Boolean {
        var current: Throwable? = throwable
        while (current != null) {
            if (current is HttpStatusFailure) return false
            if (current is InterruptedIOException || current is SocketTimeoutException ||
                current is UnknownHostException || current is IOException
            ) {
                return true
            }
            current = current.cause
        }
        return false
    }

    fun readText(connection: HttpURLConnection): String {
        return connection.inputStream.use { stream ->
            stream.bufferedReader().use { it.readText() }
        }
    }

    /** Loops until the request succeeds, mirroring GetStringWithRetry. */
    fun getStringWithRetry(url: String): String {
        var attempt = 1
        while (true) {
            DownloadControl.waitIfPaused()
            var connection: HttpURLConnection? = null
            try {
                connection = open(url)
                val code = connection.responseCode
                if (isTransientStatus(code)) {
                    DownloadControl.reportRetry("Temporary Rule34 API issue; retrying...")
                    val delay = if (code == 429) retryDelay(connection, attempt) else networkDelay(attempt)
                    connection.disconnect()
                    pauseAwareDelay(delay)
                    attempt++
                    continue
                }
                if (code !in 200..299) throw HttpStatusFailure(code)
                return readText(connection)
            } catch (e: Exception) {
                try {
                    connection?.disconnect()
                } catch (_: Exception) {
                }
                if (!isTransient(e)) throw e
                DownloadControl.reportRetry("Temporary Rule34 API issue; retrying...")
                pauseAwareDelay(networkDelay(attempt))
                attempt++
            }
        }
    }

    fun pauseAwareDelay(milliseconds: Int) {
        var elapsed = 0
        while (elapsed < milliseconds) {
            DownloadControl.waitIfPaused()
            val step = minOf(100, milliseconds - elapsed)
            try {
                Thread.sleep(step.toLong())
            } catch (interrupted: InterruptedException) {
                Thread.currentThread().interrupt()
                return
            }
            elapsed += step
        }
    }
}
