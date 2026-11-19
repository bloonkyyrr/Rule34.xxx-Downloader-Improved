package com.jkjakub1.r34downloader.data

import android.content.Context

/**
 * Port of the desktop SettingsModel.
 *
 * The desktop app persists only the search source, the API credentials and the
 * blacklist, so the same four values are stored here. The rest live for the
 * current session, exactly like the original.
 */
object Settings {

    private const val PREFS = "r34_settings"

    var limit: Int = 0
    var images: Boolean = false
    var gif: Boolean = false
    var video: Boolean = false
    var isApi: Boolean = false
    var userId: String = ""
    var apiKey: String = ""
    var enableFileSizeLimit: Boolean = false
    var maxFileSizeMB: Double = 0.0
    var blacklistedTags: String = "ai_generated"

    fun load(context: Context) {
        val prefs = context.getSharedPreferences(PREFS, Context.MODE_PRIVATE)
        isApi = prefs.getBoolean("IsApi", false)
        userId = prefs.getString("UserId", "").orEmpty()
        apiKey = prefs.getString("ApiKey", "").orEmpty()
        blacklistedTags = prefs.getString("BlacklistedTags", "ai_generated") ?: "ai_generated"
    }

    fun save(context: Context) {
        context.getSharedPreferences(PREFS, Context.MODE_PRIVATE)
            .edit()
            .putBoolean("IsApi", isApi)
            .putString("UserId", userId)
            .putString("ApiKey", apiKey)
            .putString("BlacklistedTags", blacklistedTags)
            .commit()
    }
}
