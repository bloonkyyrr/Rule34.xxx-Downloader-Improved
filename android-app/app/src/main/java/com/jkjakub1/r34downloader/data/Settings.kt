package com.jkjakub1.r34downloader.data

import android.content.Context

/**
 * Port of the desktop SettingsModel.
 *
 * The desktop app persists the API credentials, the blacklist and the search
 * source. The Android port always uses the official API and also stores the
 * folder picked for downloads. The rest live for the current session, exactly
 * like the original.
 */
object Settings {

    private const val PREFS = "r34_settings"

    var limit: Int = 0
    var images: Boolean = false
    var gif: Boolean = false
    var video: Boolean = false
    var userId: String = ""
    var apiKey: String = ""
    var downloadTreeUri: String = ""
    var enableFileSizeLimit: Boolean = false
    var maxFileSizeMB: Double = 0.0
    var blacklistedTags: String = "ai_generated"

    fun load(context: Context) {
        val prefs = context.getSharedPreferences(PREFS, Context.MODE_PRIVATE)
        userId = prefs.getString("UserId", "").orEmpty()
        apiKey = prefs.getString("ApiKey", "").orEmpty()
        downloadTreeUri = prefs.getString("DownloadTreeUri", "").orEmpty()
        blacklistedTags = prefs.getString("BlacklistedTags", "ai_generated") ?: "ai_generated"
    }

    fun save(context: Context) {
        context.getSharedPreferences(PREFS, Context.MODE_PRIVATE)
            .edit()
            .putString("UserId", userId)
            .putString("ApiKey", apiKey)
            .putString("DownloadTreeUri", downloadTreeUri)
            .putString("BlacklistedTags", blacklistedTags)
            .commit()
    }

    /** Persists only the download folder, so the choice survives without pressing Save. */
    fun saveDownloadFolder(context: Context) {
        context.getSharedPreferences(PREFS, Context.MODE_PRIVATE)
            .edit()
            .putString("DownloadTreeUri", downloadTreeUri)
            .commit()
    }
}
