package com.jkjakub1.r34downloader

import android.Manifest
import android.content.Intent
import android.content.pm.PackageManager
import android.net.Uri
import android.os.Build
import android.os.Bundle
import android.provider.DocumentsContract
import android.widget.Button
import android.widget.EditText
import android.widget.ProgressBar
import android.widget.TextView
import androidx.activity.result.contract.ActivityResultContracts
import androidx.appcompat.app.AlertDialog
import androidx.appcompat.app.AppCompatActivity
import androidx.core.content.ContextCompat
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.lifecycleScope
import com.jkjakub1.r34downloader.data.Settings
import com.jkjakub1.r34downloader.services.DownloadControl
import com.jkjakub1.r34downloader.services.DownloadForegroundService
import com.jkjakub1.r34downloader.services.Http
import com.jkjakub1.r34downloader.services.MediaSink
import com.jkjakub1.r34downloader.services.R34ApiService
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.text.DecimalFormat

class MainActivity : AppCompatActivity() {

    private lateinit var statusText: TextView
    private lateinit var progressBar: ProgressBar
    private lateinit var countText: TextView
    private lateinit var queryInput: EditText
    private lateinit var searchButton: Button
    private lateinit var downloadButton: Button
    private lateinit var pauseButton: Button
    private lateinit var folderLocationValue: TextView
    private lateinit var fileLimitValue: TextView
    private lateinit var blacklistValue: TextView

    private var pendingRequest: String = ""
    private var pendingCompletion: DownloadControl.Result? = null

    private val downloadListener: () -> Unit = { runOnUiThread { renderDownloadState() } }

    private val completionListener: (DownloadControl.Result) -> Unit = { result ->
        pendingCompletion = result
        runOnUiThread { showPendingCompletion() }
    }

    private val notificationPermission =
        registerForActivityResult(ActivityResultContracts.RequestPermission()) { }

    private val selectionLauncher =
        registerForActivityResult(ActivityResultContracts.StartActivityForResult()) { result ->
            if (result.resultCode == RESULT_OK && Settings.limit > 0) startDownload()
        }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_main)

        statusText = findViewById(R.id.status_text)
        progressBar = findViewById(R.id.progress_bar)
        countText = findViewById(R.id.count_text)
        queryInput = findViewById(R.id.query_input)
        searchButton = findViewById(R.id.btn_search)
        downloadButton = findViewById(R.id.btn_download)
        pauseButton = findViewById(R.id.btn_pause)
        folderLocationValue = findViewById(R.id.folder_location_value)
        fileLimitValue = findViewById(R.id.file_limit_value)
        blacklistValue = findViewById(R.id.blacklist_value)

        Settings.load(this)
        updateProfileSummary()
        setProgressText(0, 0)

        DownloadControl.addListener(downloadListener)
        DownloadControl.addCompletionListener(completionListener)
        if (DownloadControl.status.isNotEmpty()) {
            setStatusText(DownloadControl.status)
        } else {
            setStatusText("Welcome!")
        }
        renderDownloadState()

        searchButton.setOnClickListener { onSearchClicked() }
        downloadButton.setOnClickListener { onDownloadClicked() }
        pauseButton.setOnClickListener { onPauseResumeClicked() }

        findViewById<Button>(R.id.btn_settings).setOnClickListener {
            startActivity(Intent(this, SettingsActivity::class.java))
        }
        findViewById<Button>(R.id.btn_tag_syntax).setOnClickListener { showTagSyntax() }
        findViewById<Button>(R.id.btn_about).setOnClickListener { showAbout() }
        findViewById<Button>(R.id.btn_website).setOnClickListener {
            startActivity(Intent(Intent.ACTION_VIEW, Uri.parse("https://rule34.xxx")))
        }
        findViewById<Button>(R.id.btn_project).setOnClickListener {
            startActivity(Intent(Intent.ACTION_VIEW, Uri.parse("https://github.com/JkJakub1/Rule34.xxx-Downloader-working-updated")))
        }

        checkConnectivity()
    }

    override fun onResume() {
        super.onResume()
        updateProfileSummary()
        renderDownloadState()
        showPendingCompletion()
    }

    override fun onDestroy() {
        DownloadControl.removeListener(downloadListener)
        DownloadControl.removeCompletionListener(completionListener)
        super.onDestroy()
    }

    private fun checkConnectivity() {
        lifecycleScope.launch {
            val reachable = withContext(Dispatchers.IO) { isConnectionAvailable("https://rule34.xxx") }
            if (reachable) return@launch
            val google = withContext(Dispatchers.IO) { isConnectionAvailable("https://google.com") }
            if (google) {
                AlertDialog.Builder(this@MainActivity)
                    .setTitle("Connection Warning")
                    .setMessage(
                        "Rule34.xxx seems to be blocking your connection or is currently down. " +
                            "The application might not work correctly."
                    )
                    .setPositiveButton("OK", null)
                    .show()
            } else {
                AlertDialog.Builder(this@MainActivity)
                    .setTitle("Failed to connect to Rule34.xxx")
                    .setMessage("You are offline, please check your internet connection")
                    .setPositiveButton("Retry") { _, _ -> checkConnectivity() }
                    .setNegativeButton("Cancel") { _, _ -> finish() }
                    .setCancelable(false)
                    .show()
            }
        }
    }

    private fun isConnectionAvailable(address: String): Boolean {
        return try {
            val connection = Http.open(address, readTimeoutMs = 15_000)
            connection.connectTimeout = 15_000
            connection.responseCode
            connection.disconnect()
            true
        } catch (e: Exception) {
            false
        }
    }

    private fun normalizedQuery(): String {
        return queryInput.text.toString().replace(' ', '+').replace("*", "%2a")
    }

    private fun onSearchClicked() {
        val request = normalizedQuery()
        setStatusText("Searching...")
        lifecycleScope.launch {
            try {
                val count = withContext(Dispatchers.IO) { R34ApiService.getContentCount(request) }
                setStatusText("Search completed")
                if (count > 0) {
                    confirmOpenBrowser(count, request)
                } else {
                    infoDialog("Not Found", "Nobody here but us chickens!")
                }
            } catch (e: Exception) {
                setStatusText("Search error")
                infoDialog("Search error", e.message ?: "")
            }
        }
    }

    private fun confirmOpenBrowser(count: Int, request: String) {
        AlertDialog.Builder(this)
            .setTitle("Searching results")
            .setMessage("$count results found. Open in a browser?")
            .setPositiveButton("Yes") { _, _ ->
                startActivity(Intent(Intent.ACTION_VIEW, Uri.parse("https://rule34.xxx/index.php?page=post&s=list&tags=$request")))
            }
            .setNegativeButton("No", null)
            .show()
    }

    private fun onDownloadClicked() {
        pendingRequest = normalizedQuery()
        lifecycleScope.launch {
            try {
                val count = withContext(Dispatchers.IO) { R34ApiService.getContentCount(pendingRequest) }
                if (count <= 0) {
                    infoDialog("Not Found", "Nobody here but us chickens!")
                    return@launch
                }
                launchSelection(count)
            } catch (e: Exception) {
                setStatusText("Download error")
                infoDialog("Download error", e.message ?: "")
            }
        }
    }

    private fun launchSelection(available: Int) {
        val intent = Intent(this, SelectionActivity::class.java)
        intent.putExtra(SelectionActivity.EXTRA_MAX, available.coerceIn(1, 65535))
        selectionLauncher.launch(intent)
    }

    private fun startDownload() {
        val tags = pendingRequest
        val limit = Settings.limit

        ensureNotificationPermission()

        DownloadControl.beginDownload()
        DownloadControl.isRunning = true
        DownloadControl.update(status = "Downloading content...", value = 0, total = limit, count = 0)
        renderDownloadState()

        DownloadForegroundService.start(this, tags, limit)
    }

    private fun ensureNotificationPermission() {
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.TIRAMISU) return
        val granted = ContextCompat.checkSelfPermission(
            this,
            Manifest.permission.POST_NOTIFICATIONS
        ) == PackageManager.PERMISSION_GRANTED
        if (!granted) notificationPermission.launch(Manifest.permission.POST_NOTIFICATIONS)
    }

    private fun renderDownloadState() {
        val running = DownloadControl.isRunning
        searchButton.isEnabled = !running
        downloadButton.isEnabled = !running
        pauseButton.isEnabled = running
        pauseButton.text = if (DownloadControl.isPaused) "Resume" else "Pause"

        if (DownloadControl.status.isNotEmpty()) {
            statusText.text = DownloadControl.status
        }

        if (running) {
            val total = DownloadControl.progressTotal
            progressBar.max = total.coerceAtLeast(1)
            progressBar.progress = DownloadControl.progressValue.coerceIn(progressBar.min, progressBar.max)
            countText.text = "${DownloadControl.progressCount} / $total"
        }
    }

    private fun showPendingCompletion() {
        val result = pendingCompletion ?: return
        if (!lifecycle.currentState.isAtLeast(Lifecycle.State.RESUMED)) return
        pendingCompletion = null

        when {
            result.success -> confirmOpenFolder()
            result.cancelled -> Unit
            else -> infoDialog("Download error", result.message)
        }
    }

    private fun confirmOpenFolder() {
        AlertDialog.Builder(this)
            .setTitle("Download completed")
            .setMessage("Download completed! Open the folder?")
            .setPositiveButton("Yes") { _, _ -> openDownloads() }
            .setNegativeButton("No", null)
            .show()
    }

    private fun openDownloads() {
        try {
            val intent = if (MediaSink.hasCustomFolder()) {
                Intent(Intent.ACTION_VIEW).apply {
                    setDataAndType(
                        Uri.parse(Settings.downloadTreeUri),
                        DocumentsContract.Document.MIME_TYPE_DIR
                    )
                    addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION or Intent.FLAG_ACTIVITY_NEW_TASK)
                }
            } else {
                Intent(android.app.DownloadManager.ACTION_VIEW_DOWNLOADS).apply {
                    addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
                }
            }
            startActivity(intent)
        } catch (e: Exception) {
            infoDialog("Download completed", "Files were saved to ${MediaSink.customLocationLabel()}.")
        }
    }

    private fun onPauseResumeClicked() {
        if (DownloadControl.isPaused) {
            DownloadControl.resume()
        } else {
            DownloadControl.pause()
        }
        renderDownloadState()
    }

    private fun setStatusText(text: String) {
        runOnUiThread { statusText.text = text ?: "" }
    }

    private fun setProgressText(current: Int, total: Int) {
        runOnUiThread { countText.text = "$current / $total" }
    }

    private fun updateProfileSummary() {
        folderLocationValue.text = MediaSink.customLocationLabel()

        fileLimitValue.text = if (Settings.enableFileSizeLimit && Settings.maxFileSizeMB > 0) {
            "${DecimalFormat("0.##").format(Settings.maxFileSizeMB)} MB per file"
        } else {
            "No file size cap"
        }

        val blacklisted = Settings.blacklistedTags.trim()
        blacklistValue.text = if (blacklisted.isEmpty()) "No tags excluded" else blacklisted.replace(" ", "  ·  ")
    }

    private fun showTagSyntax() {
        val message = "You can use:\n'*' all,\n(' ' or '+') union,\n'-' remove;\n\nFor example:\n > \"rainbow *\" - search for all tags starting with \"rainbow\"\n      rainbow_dash_(mlp)\n      rainbow_fur\n      rainbow_tail\n\n > \"mercy pharah animated\" - posts where there is \"mercy\", \"pharah\" and \"animated\" at the same time\n     \"fallout+elizabeth\"\n\n > \"tomb_raider -dickgirl -zoophilia\" - posts where there is \"tomb_raider\", but no \"dickgirl\" and \"zoophilia\""
        AlertDialog.Builder(this)
            .setTitle("Tag syntax")
            .setMessage(message)
            .setPositiveButton("OK", null)
            .show()
    }

    private fun showAbout() {
        AlertDialog.Builder(this)
            .setTitle("About Rule34.xxx Downloader")
            .setMessage("The author has nothing to do with the rule34.xxx\nAuthor: JkJakub1\nVersion: 1.0.7\nAndroid port of the desktop app.")
            .setPositiveButton("OK", null)
            .show()
    }

    private fun infoDialog(title: String, message: String) {
        runOnUiThread {
            AlertDialog.Builder(this@MainActivity)
                .setTitle(title)
                .setMessage(message)
                .setPositiveButton("OK", null)
                .show()
        }
    }
}
