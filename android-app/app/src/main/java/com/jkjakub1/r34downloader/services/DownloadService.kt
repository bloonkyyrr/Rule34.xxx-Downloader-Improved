package com.jkjakub1.r34downloader.services

import android.content.Context
import com.jkjakub1.r34downloader.data.DownloadLogService
import com.jkjakub1.r34downloader.data.DownloadedIndex
import com.jkjakub1.r34downloader.data.Settings
import java.io.File
import java.io.IOException
import java.io.InterruptedIOException

/** Port of DownloadService. */
object DownloadService {

    /** (downloaded MB, total MB) */
    var onDownloadProgress: ((Double, Double) -> Unit)? = null

    /**
     * Downloads one file into the given media folder and logs the result.
     * Skips the download when the file is already present.
     */
    fun download(
        context: Context,
        url: String,
        folder: String,
        fileName: String,
        id: String?,
        type: String?
    ) {
        DownloadControl.waitIfPaused()

        val startNanos = System.nanoTime()
        val tempDir = File(context.cacheDir, "r34-tmp").apply { mkdirs() }
        val tempFile = File(tempDir, "download.part")

        var status = "Downloaded"
        var fileSizeMB = 0.0
        var shouldLog = true

        try {
            if (MediaSink.exists(context, folder, fileName)) {
                log(id, type, "Skipped", elapsedSeconds(startNanos), 0.0)
                shouldLog = false
                return
            }

            var attempt = 1
            while (true) {
                DownloadControl.waitIfPaused()

                try {
                    val connection = Http.open(url)
                    val code = connection.responseCode

                    if (Http.isTransientStatus(code)) {
                        DownloadControl.reportRetry("Temporary media request issue; retrying...")
                        val delay = if (code == 429) {
                            Http.retryDelay(connection, attempt)
                        } else {
                            Http.networkDelay(attempt)
                        }
                        connection.disconnect()
                        Http.pauseAwareDelay(delay)
                        attempt++
                        continue
                    }

                    if (code !in 200..299) {
                        connection.disconnect()
                        status = "Failed"
                        break
                    }

                    val contentLength = connection.contentLengthLong

                    if (contentLength > 0) {
                        val totalMB = contentLength / (1024.0 * 1024.0)
                        if (Settings.enableFileSizeLimit && Settings.maxFileSizeMB > 0 &&
                            totalMB > Settings.maxFileSizeMB
                        ) {
                            // Skipped oversized files still issue a request, so pace them too.
                            Http.pauseAwareDelay(500)
                            connection.disconnect()
                            log(id, type, "Skipped", elapsedSeconds(startNanos), totalMB)
                            shouldLog = false
                            return
                        }
                    }

                    var downloadedBytes = 0L
                    connection.inputStream.use { input ->
                        tempFile.outputStream().use { output ->
                            val buffer = ByteArray(8192)
                            while (true) {
                                DownloadControl.waitIfPaused()
                                val read = try {
                                    input.read(buffer)
                                } catch (e: IOException) {
                                    throw RetryableDownloadException(e)
                                }
                                if (read == -1) break
                                output.write(buffer, 0, read)
                                downloadedBytes += read
                                if (contentLength > 0) {
                                    onDownloadProgress?.invoke(
                                        downloadedBytes / (1024.0 * 1024.0),
                                        contentLength / (1024.0 * 1024.0)
                                    )
                                }
                            }
                        }
                    }
                    connection.disconnect()

                    if (contentLength > 0 && downloadedBytes != contentLength) {
                        throw RetryableDownloadException(
                            IOException("The response ended before the complete file was received.")
                        )
                    }

                    fileSizeMB = downloadedBytes / (1024.0 * 1024.0)
                    val published = MediaSink.publish(context, folder, fileName, tempFile)
                    status = if (published) "Downloaded" else "Failed"
                    if (published) DownloadedIndex.mark(context, id)
                    // Keep consecutive downloads and skipped oversized files from flooding the host.
                    Http.pauseAwareDelay(500)
                    break
                } catch (e: DownloadControl.CancelledException) {
                    throw e
                } catch (e: Exception) {
                    if (isTransient(e)) {
                        DownloadControl.reportRetry("Temporary media request issue; retrying...")
                        Http.pauseAwareDelay(Http.networkDelay(attempt))
                        attempt++
                    } else {
                        status = "Failed"
                        break
                    }
                }
            }
        } catch (e: DownloadControl.CancelledException) {
            shouldLog = false
            throw e
        } catch (e: Exception) {
            status = "Failed"
        } finally {
            if (status != "Downloaded" && tempFile.exists()) {
                try {
                    tempFile.delete()
                } catch (_: Exception) {
                    // A leftover temporary file is harmless; it is never treated as complete.
                }
            }

            if (shouldLog) {
                log(id, type, status, elapsedSeconds(startNanos), fileSizeMB)
            }
        }
    }

    private fun log(id: String?, type: String?, status: String?, duration: Double, size: Double) {
        if (id.isNullOrEmpty() || type.isNullOrEmpty()) return
        DownloadLogService.addLog(id, type, status, duration, size)
    }

    private fun elapsedSeconds(startNanos: Long): Double =
        (System.nanoTime() - startNanosSafe(startNanos)) / 1_000_000_000.0

    private fun startNanosSafe(value: Long): Long = value

    private fun isTransient(exception: Throwable): Boolean {
        var current: Throwable? = exception
        while (current != null) {
            if (current is RetryableDownloadException ||
                current is InterruptedIOException ||
                current is java.net.SocketTimeoutException ||
                current is java.net.UnknownHostException
            ) {
                return true
            }
            current = current.cause
        }
        return false
    }

    private class RetryableDownloadException(inner: Exception) :
        Exception("The file transfer was interrupted.", inner)
}
