package com.jkjakub1.r34downloader.services

import android.Manifest
import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.app.Service
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.os.Build
import android.os.IBinder
import android.os.SystemClock
import androidx.core.app.NotificationCompat
import androidx.core.app.NotificationManagerCompat
import androidx.core.app.ServiceCompat
import com.jkjakub1.r34downloader.MainActivity
import com.jkjakub1.r34downloader.R
import java.util.Locale

/**
 * Runs a download in a foreground service so it keeps going while the app is in
 * the background or the screen is off, and exposes progress plus pause/stop in
 * the notification shade.
 */
class DownloadForegroundService : Service() {

    companion object {
        private const val ACTION_START = "com.jkjakub1.r34downloader.action.START"
        private const val ACTION_PAUSE = "com.jkjakub1.r34downloader.action.PAUSE"
        private const val ACTION_RESUME = "com.jkjakub1.r34downloader.action.RESUME"
        private const val ACTION_STOP = "com.jkjakub1.r34downloader.action.STOP"

        private const val EXTRA_TAGS = "tags"
        private const val EXTRA_LIMIT = "limit"

        private const val CHANNEL_ID = "r34_downloads"
        private const val NOTIFICATION_ID = 34
        private const val REFRESH_INTERVAL_MS = 500L

        /** Starts a download; safe to call from any activity. */
        fun start(context: Context, tags: String, limit: Int) {
            val intent = Intent(context, DownloadForegroundService::class.java).apply {
                action = ACTION_START
                putExtra(EXTRA_TAGS, tags)
                putExtra(EXTRA_LIMIT, limit)
            }

            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
                context.startForegroundService(intent)
            } else {
                context.startService(intent)
            }
        }
    }

    @Volatile
    private var worker: Thread? = null

    private var lastRefresh = 0L

    private val stateListener: () -> Unit = { refreshNotification(force = false) }

    override fun onBind(intent: Intent?): IBinder? = null

    override fun onCreate() {
        super.onCreate()
        createChannel()
        DownloadControl.addListener(stateListener)
        DownloadService.onDownloadProgress = { downloaded, total ->
            if (total > 0) {
                DownloadControl.update(status = String.format(Locale.US, "%.1f%%", downloaded / total * 100))
            }
        }
    }

    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        when (intent?.action) {
            ACTION_PAUSE -> {
                DownloadControl.pause()
                refreshNotification(force = true)
                return START_NOT_STICKY
            }

            ACTION_RESUME -> {
                DownloadControl.resume()
                refreshNotification(force = true)
                return START_NOT_STICKY
            }

            ACTION_STOP -> {
                DownloadControl.cancel()
                refreshNotification(force = true)
                return START_NOT_STICKY
            }

            else -> Unit
        }

        val tags = intent?.getStringExtra(EXTRA_TAGS) ?: return START_NOT_STICKY
        val limit = intent.getIntExtra(EXTRA_LIMIT, 0)
        if (worker?.isAlive == true) return START_NOT_STICKY

        DownloadControl.beginDownload()
        DownloadControl.isRunning = true
        DownloadControl.update(status = "Downloading content...", value = 0, total = limit, count = 0)

        startForeground(NOTIFICATION_ID, buildNotification())

        worker = Thread { runDownload(tags, limit) }.apply { start() }
        return START_NOT_STICKY
    }

    override fun onDestroy() {
        DownloadControl.removeListener(stateListener)
        DownloadService.onDownloadProgress = null
        super.onDestroy()
    }

    private fun runDownload(tags: String, limit: Int) {
        val result = try {
            R34ApiService.downloadContent(
                applicationContext, tags, limit,
                onProgress = { value -> DownloadControl.update(value = value) },
                onProgressText = { value -> DownloadControl.update(count = value) }
            )
            DownloadControl.Result(true, false, "Download completed")
        } catch (e: DownloadControl.CancelledException) {
            DownloadControl.Result(false, true, "Download cancelled")
        } catch (e: Exception) {
            DownloadControl.Result(false, false, e.message ?: "Download failed")
        }

        DownloadControl.finish(result)

        ServiceCompat.stopForeground(this, ServiceCompat.STOP_FOREGROUND_REMOVE)
        postFinalNotification(result)
        stopSelf()
    }

    private fun createChannel() {
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.O) return
        val manager = getSystemService(NotificationManager::class.java) ?: return
        if (manager.getNotificationChannel(CHANNEL_ID) != null) return

        val channel = NotificationChannel(CHANNEL_ID, "Downloads", NotificationManager.IMPORTANCE_LOW).apply {
            description = "Progress of active downloads"
            setShowBadge(false)
        }
        manager.createNotificationChannel(channel)
    }

    private fun buildNotification(): Notification {
        val total = DownloadControl.progressTotal
        val value = DownloadControl.progressValue
        val text = when {
            DownloadControl.isPaused -> "Paused"
            DownloadControl.status.isNotEmpty() -> DownloadControl.status
            else -> "Downloading content..."
        }

        val pauseAction = if (DownloadControl.isPaused) {
            NotificationCompat.Action(0, "Resume", actionIntent(ACTION_RESUME, 1))
        } else {
            NotificationCompat.Action(0, "Pause", actionIntent(ACTION_PAUSE, 1))
        }

        return NotificationCompat.Builder(this, CHANNEL_ID)
            .setSmallIcon(R.drawable.ic_launcher)
            .setContentTitle("Rule34.xxx Downloader")
            .setContentText(text)
            .setContentIntent(openAppIntent())
            .setOngoing(true)
            .setOnlyAlertOnce(true)
            .setShowWhen(false)
            .setProgress(total.coerceAtLeast(1), value, total <= 0)
            .setPriority(NotificationCompat.PRIORITY_LOW)
            .addAction(pauseAction)
            .addAction(NotificationCompat.Action(0, "Stop", actionIntent(ACTION_STOP, 2)))
            .build()
    }

    private fun refreshNotification(force: Boolean) {
        if (!DownloadControl.isRunning) return
        val now = SystemClock.elapsedRealtime()
        if (!force && now - lastRefresh < REFRESH_INTERVAL_MS) return
        lastRefresh = now

        try {
            NotificationManagerCompat.from(this).notify(NOTIFICATION_ID, buildNotification())
        } catch (_: SecurityException) {
            // Notifications can be disabled by the user; the download still runs.
        }
    }

    private fun postFinalNotification(result: DownloadControl.Result) {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU &&
            checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED
        ) {
            return
        }

        val notification = NotificationCompat.Builder(this, CHANNEL_ID)
            .setSmallIcon(R.drawable.ic_launcher)
            .setContentTitle("Rule34.xxx Downloader")
            .setContentText(result.message)
            .setContentIntent(openAppIntent())
            .setAutoCancel(true)
            .setPriority(NotificationCompat.PRIORITY_LOW)
            .build()

        try {
            NotificationManagerCompat.from(this).notify(NOTIFICATION_ID, notification)
        } catch (_: SecurityException) {
            // Nothing to show; the download outcome is also reported in the app.
        }
    }

    private fun openAppIntent(): PendingIntent {
        val intent = Intent(this, MainActivity::class.java)
            .addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP or Intent.FLAG_ACTIVITY_CLEAR_TOP)
        return PendingIntent.getActivity(
            this,
            0,
            intent,
            PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
        )
    }

    private fun actionIntent(action: String, requestCode: Int): PendingIntent {
        val intent = Intent(this, DownloadForegroundService::class.java).setAction(action)
        return PendingIntent.getService(
            this,
            requestCode,
            intent,
            PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
        )
    }
}
