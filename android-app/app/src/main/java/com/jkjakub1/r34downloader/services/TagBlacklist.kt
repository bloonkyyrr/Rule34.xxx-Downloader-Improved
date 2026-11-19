package com.jkjakub1.r34downloader.services

import com.jkjakub1.r34downloader.data.Settings

/** Port of TagBlacklistService. Underscores and spaces are treated as the same character. */
object TagBlacklist {

    fun containsBlacklistedTags(tagsString: String?): Boolean {
        if (tagsString.isNullOrBlank()) return false
        return containsBlacklistedTags(
            tagsString.split(' ', '\t', '\r', '\n').filter { it.isNotEmpty() }
        )
    }

    fun containsBlacklistedTags(tags: List<String>?): Boolean {
        val blacklisted = normalizedBlacklistedTags()
        if (blacklisted.isEmpty() || tags == null) return false
        for (tag in tags) {
            if (tag.isBlank()) continue
            if (blacklisted.contains(normalize(tag))) return true
        }
        return false
    }

    private fun normalizedBlacklistedTags(): Set<String> {
        val result = mutableSetOf<String>()
        val raw = Settings.blacklistedTags
        if (raw.isBlank()) return result
        raw.split(' ', '\t', '\r', '\n', ',', ';')
            .filter { it.isNotEmpty() }
            .forEach { part ->
                val normalized = normalize(part)
                if (normalized.isNotEmpty()) result.add(normalized)
            }
        return result
    }

    private fun normalize(tag: String): String = tag.trim().lowercase().replace(' ', '_')
}
