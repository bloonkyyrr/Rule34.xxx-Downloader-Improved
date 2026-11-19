package com.jkjakub1.r34downloader.data

import android.content.Context

/**
 * The desktop HTML parser skips posts whose files already exist in the save
 * folder. Scoped storage on Android does not allow cheap folder scans, so the
 * same "already downloaded" check is backed by a persisted set of post IDs.
 */
object DownloadedIndex {

    private const val PREFS = "r34_downloaded"
    private const val KEY = "ids"

    fun contains(context: Context, id: String?): Boolean {
        if (id.isNullOrEmpty()) return false
        val stored = context.getSharedPreferences(PREFS, Context.MODE_PRIVATE)
            .getStringSet(KEY, emptySet())
            .orEmpty()
        return stored.contains(id)
    }

    fun mark(context: Context, id: String?) {
        if (id.isNullOrEmpty()) return
        val prefs = context.getSharedPreferences(PREFS, Context.MODE_PRIVATE)
        val current = prefs.getStringSet(KEY, emptySet()).orEmpty().toMutableSet()
        if (current.add(id)) {
            prefs.edit().putStringSet(KEY, current).apply()
        }
    }
}
