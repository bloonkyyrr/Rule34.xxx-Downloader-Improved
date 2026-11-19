package com.jkjakub1.r34downloader

import android.content.Intent
import android.net.Uri
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.widget.Button
import android.widget.EditText
import android.widget.ProgressBar
import android.widget.TextView
import androidx.activity.result.contract.ActivityResultContracts
import androidx.appcompat.app.AlertDialog
import androidx.appcompat.app.AppCompatActivity
import androidx.core.content.ContextCompat
import androidx.lifecycle.lifecycleScope
import com.jkjakub1.r34downloader.data.Settings
import com.jkjakub1.r34downloader.services.DownloadControl
import com.jkjakub1.r34downloader.services.DownloadService
import com.jkjakub1.r34downloader.services.Http
import com.jkjakub1.r34downloader.services.R34ApiService
import com.jkjakub1.r34downloader.services.R34HtmlService
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.text.DecimalFormat
import java.util.Locale

class MainActivity : AppCompatActivity() {

    private lateinit var statusText: TextView
    private lateinit var progressBar: ProgressBar
    private lateinit var countText: TextView
    private lateinit var queryInput: EditText
    private lateinit var searchButton: Button
    private lateinit var downloadButton: Button
    private lateinit var pauseButton: Button
    private lateinit var modeValue: TextView
    private lateinit var fileLimitValue: TextView
    private lateinit var blacklistValue: TextView

    private val mainHandler = Handler(Looper.getMainLooper())
    private var pendingRequest: String = ""
    private var downloadThread: Thread? = null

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
        modeValue = findViewById(R.id.mode_value)
        fileLimitValue = findViewById(R.id.file_limit_value)
        blacklistValue = findViewById(R.id.blacklist_value)

        Settings.load(this)
        updateProfileSummary()
        setStatusText("Welcome!")
        setProgressText(0, 0)

        DownloadControl.onRetry = { message -> setStatusText(message) }
        DownloadService.onDownloadProgress = { downloaded, total ->
            if (total > 0) {
                setStatusText(String.format(Locale.US, "%.1f%%", downloaded / total * 100))
            }
        }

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
    }

    override fun onDestroy() {
        if (isFinishing) {
            DownloadService.onDownloadProgress = null
            DownloadControl.onRetry = null
        }
        super.onDestroy()
    }

    private fun bindViews() {}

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
                if (Settings.isApi) {
                    val count = withContext(Dispatchers.IO) { R34ApiService.getContentCount(request) }
                    setStatusText("Search completed")
                    if (count > 0) {
                        confirmOpenBrowser(count, request)
                    } else {
                        infoDialog("Not Found", "Nobody here but us chickens!")
                    }
                } else {
                    val found = withContext(Dispatchers.IO) {
                        if (!R34HtmlService.isSomethingFound(request)) null
                        else R34HtmlService.getCountContent(request, R34HtmlService.getMaxPid(request))
                    }
                    setStatusText("Search completed")
                    when {
                        found == null -> infoDialog("Not Found", "Nobody here but us chickens!")
                        found > 0 -> confirmOpenBrowser(found, request)
                        else -> {
                            setStatusText("Search completed")
                            infoDialog("Search error", "Unable to search this deep in temporarily (error on site)")
                        }
                    }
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
                if (Settings.isApi) {
                    val count = withContext(Dispatchers.IO) { R34ApiService.getContentCount(pendingRequest) }
                    if (count <= 0) {
                        infoDialog("Not Found", "Nobody here but us chickens!")
                        return@launch
                    }
                    launchSelection(count)
                } else {
                    val count = withContext(Dispatchers.IO) {
                        if (!R34HtmlService.isSomethingFound(pendingRequest)) -1
                        else R34HtmlService.getCountContent(pendingRequest, R34HtmlService.getMaxPid(pendingRequest))
                    }
                    if (count == -1) {
                        infoDialog("Not Found", "Nobody here but us chickens!")
                        return@launch
                    }
                    launchSelection(if (count > 0) count else 65535)
                }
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
        DownloadControl.beginDownload()
        setDownloadControls(true)
        setStatusText("Downloading content...")
        progressBar.max = Settings.limit.coerceAtLeast(1)
        progressBar.progress = 0

        val tags = pendingRequest
        val limit = Settings.limit
        downloadThread = Thread {
            try {
                if (Settings.isApi) {
                    R34ApiService.downloadContent(
                        applicationContext, tags, limit,
                        onProgress = { value -> setProgressValue(value) },
                        onProgressText = { value -> setProgressText(value, limit); setStatusText("Downloading content...") }
                    )
                } else {
                    R34HtmlService.downloadContent(
                        applicationContext, tags, limit,
                        onProgress = { value -> setProgressValue(value) },
                        onProgressText = { value -> setProgressText(value, limit); setStatusText("Downloading content...") }
                    )
                }
                runOnUiThread {
                    setStatusText("Download completed")
                    setDownloadControls(false)
                    confirmOpenFolder()
                }
            } catch (e: Exception) {
                runOnUiThread {
                    setStatusText("Download error")
                    setDownloadControls(false)
                    infoDialog("Download error", e.message ?: "")
                }
            } finally {
                DownloadControl.resume()
            }
        }.apply { isDaemon = false }
        downloadThread?.start()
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
            val intent = Intent(android.app.DownloadManager.ACTION_VIEW_DOWNLOADS)
            intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
            startActivity(intent)
        } catch (e: Exception) {
            infoDialog("Download completed", "Files were saved to the Downloads folder.")
        }
    }

    private fun onPauseResumeClicked() {
        if (DownloadControl.isPaused) {
            DownloadControl.resume()
            pauseButton.text = "Pause"
            setStatusText("Downloading content...")
        } else {
            DownloadControl.pause()
            pauseButton.text = "Resume"
            setStatusText("Download paused")
        }
    }

    private fun setDownloadControls(isDownloading: Boolean) {
        runOnUiThread {
            searchButton.isEnabled = !isDownloading
            downloadButton.isEnabled = !isDownloading
            pauseButton.isEnabled = isDownloading
            pauseButton.text = "Pause"
        }
    }

    private fun setStatusText(text: String) {
        runOnUiThread { statusText.text = text ?: "" }
    }

    private fun setProgressText(current: Int, total: Int) {
        runOnUiThread { countText.text = "$current / $total" }
    }

    private fun setProgressValue(value: Int) {
        runOnUiThread {
            val clamped = value.coerceIn(progressBar.min, progressBar.max)
            progressBar.progress = clamped
        }
    }

    private fun updateProfileSummary() {
        modeValue.text = if (Settings.isApi) "Official API" else "HTML page parser"
        modeValue.setTextColor(ContextCompat.getColor(this, R.color.good))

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
            .setMessage("The author has nothing to do with the rule34.xxx\nAuthor: JkJakub1\nVersion: 1.0.5\nAndroid port of the desktop app.")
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
