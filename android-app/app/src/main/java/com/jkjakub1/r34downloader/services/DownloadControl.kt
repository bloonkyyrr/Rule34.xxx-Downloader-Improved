package com.jkjakub1.r34downloader.services

/** Port of DownloadControlService: shared pause/resume state for active downloads. */
object DownloadControl {

    private val gate = Object()

    @Volatile
    private var paused = false

    @Volatile
    var onRetry: ((String) -> Unit)? = null

    val isPaused: Boolean
        get() = paused

    fun beginDownload() {
        paused = false
        synchronized(gate) { gate.notifyAll() }
    }

    fun pause() {
        paused = true
    }

    fun resume() {
        paused = false
        synchronized(gate) { gate.notifyAll() }
    }

    fun waitIfPaused() {
        synchronized(gate) {
            while (paused) {
                try {
                    gate.wait()
                } catch (interrupted: InterruptedException) {
                    Thread.currentThread().interrupt()
                    return
                }
            }
        }
    }

    fun reportRetry(message: String) {
        try {
            onRetry?.invoke(message)
        } catch (_: Throwable) {
            // A status display failure must not interrupt a download retry.
        }
    }
}
