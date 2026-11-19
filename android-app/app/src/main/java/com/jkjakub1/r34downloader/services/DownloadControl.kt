package com.jkjakub1.r34downloader.services

import java.util.concurrent.CopyOnWriteArrayList

/**
 * Shared pause/resume/cancel state and progress for the active download.
 *
 * Downloads run in [DownloadForegroundService], so both the UI and the
 * notification observe this object instead of owning the worker thread.
 */
object DownloadControl {

    /** Thrown by [waitIfPaused] once the user stops the download. */
    class CancelledException : Exception("Download cancelled")

    /** Outcome of a download run. */
    data class Result(val success: Boolean, val cancelled: Boolean, val message: String)

    private val gate = Object()

    @Volatile
    private var paused = false

    @Volatile
    private var cancelled = false

    @Volatile
    var isRunning: Boolean = false

    @Volatile
    var status: String = ""

    @Volatile
    var progressValue: Int = 0

    @Volatile
    var progressTotal: Int = 0

    @Volatile
    var progressCount: Int = 0

    @Volatile
    var onRetry: ((String) -> Unit)? = null

    private val listeners = CopyOnWriteArrayList<() -> Unit>()
    private val completionListeners = CopyOnWriteArrayList<(Result) -> Unit>()

    val isPaused: Boolean
        get() = paused

    val isCancelled: Boolean
        get() = cancelled

    fun addListener(listener: () -> Unit) {
        listeners.addIfAbsent(listener)
    }

    fun removeListener(listener: () -> Unit) {
        listeners.remove(listener)
    }

    fun addCompletionListener(listener: (Result) -> Unit) {
        completionListeners.addIfAbsent(listener)
    }

    fun removeCompletionListener(listener: (Result) -> Unit) {
        completionListeners.remove(listener)
    }

    fun beginDownload() {
        paused = false
        cancelled = false
        synchronized(gate) { gate.notifyAll() }
    }

    fun pause() {
        paused = true
        notifyUpdate()
    }

    fun resume() {
        paused = false
        synchronized(gate) { gate.notifyAll() }
        notifyUpdate()
    }

    fun cancel() {
        cancelled = true
        paused = false
        synchronized(gate) { gate.notifyAll() }
        notifyUpdate()
    }

    /** Publishes progress; null or a negative value leaves that field unchanged. */
    fun update(status: String? = null, value: Int = -1, total: Int = -1, count: Int = -1) {
        if (status != null) this.status = status
        if (value >= 0) progressValue = value
        if (total >= 0) progressTotal = total
        if (count >= 0) progressCount = count
        notifyUpdate()
    }

    fun finish(result: Result) {
        isRunning = false
        paused = false
        status = result.message
        notifyUpdate()
        completionListeners.forEach { listener ->
            try {
                listener(result)
            } catch (_: Throwable) {
                // A display failure must not break the service teardown.
            }
        }
    }

    fun notifyUpdate() {
        listeners.forEach { listener ->
            try {
                listener()
            } catch (_: Throwable) {
                // A status display failure must not interrupt a download.
            }
        }
    }

    fun waitIfPaused() {
        synchronized(gate) {
            while (paused) {
                if (cancelled) throw CancelledException()
                try {
                    gate.wait()
                } catch (interrupted: InterruptedException) {
                    Thread.currentThread().interrupt()
                    throw CancelledException()
                }
            }
        }
        if (cancelled) throw CancelledException()
    }

    fun reportRetry(message: String) {
        status = message
        try {
            onRetry?.invoke(message)
        } catch (_: Throwable) {
            // A status display failure must not interrupt a download retry.
        }
        notifyUpdate()
    }
}
