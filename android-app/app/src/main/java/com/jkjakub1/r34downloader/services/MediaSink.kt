package com.jkjakub1.r34downloader.services

import android.content.ContentValues
import android.content.Context
import android.os.Build
import android.os.Environment
import android.provider.MediaStore
import java.io.File

/**
 * Saves completed files into Download/Rule34Downloader/<Images|Gif|Video>.
 *
 * Android 10+ writes through MediaStore so no storage permission is needed;
 * older versions fall back to the public Downloads directory.
 */
object MediaSink {

    private const val ROOT = "Download/Rule34Downloader"

    private fun relativePath(folder: String): String = "$ROOT/$folder"

    fun exists(context: Context, folder: String, fileName: String): Boolean {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
            val selection = "${MediaStore.Downloads.DISPLAY_NAME}=? AND ${MediaStore.Downloads.RELATIVE_PATH}=?"
            val args = arrayOf(fileName, relativePath(folder) + "/")
            context.contentResolver.query(
                MediaStore.Downloads.EXTERNAL_CONTENT_URI,
                arrayOf(MediaStore.Downloads._ID),
                selection,
                args,
                null
            )?.use { cursor ->
                if (cursor.count > 0) return true
            }
            return false
        }

        val file = legacyFile(folder, fileName)
        return file.exists() && file.length() > 0
    }

    fun publish(context: Context, folder: String, fileName: String, source: File): Boolean {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
            val resolver = context.contentResolver
            val values = ContentValues().apply {
                put(MediaStore.Downloads.DISPLAY_NAME, fileName)
                put(MediaStore.Downloads.MIME_TYPE, mimeType(fileName))
                put(MediaStore.Downloads.RELATIVE_PATH, relativePath(folder))
                put(MediaStore.Downloads.IS_PENDING, 1)
            }

            val uri = resolver.insert(MediaStore.Downloads.EXTERNAL_CONTENT_URI, values) ?: return false
            return try {
                resolver.openOutputStream(uri)?.use { output ->
                    source.inputStream().use { input -> input.copyTo(output) }
                } ?: return false
                resolver.update(
                    uri,
                    ContentValues().apply { put(MediaStore.Downloads.IS_PENDING, 0) },
                    null,
                    null
                )
                true
            } catch (e: Exception) {
                try {
                    resolver.delete(uri, null, null)
                } catch (_: Exception) {
                }
                false
            }
        }

        return try {
            val target = legacyFile(folder, fileName)
            target.parentFile?.mkdirs()
            source.copyTo(target, overwrite = true)
            true
        } catch (e: Exception) {
            false
        }
    }

    private fun legacyFile(folder: String, fileName: String): File {
        val base = Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_DOWNLOADS)
        return File(File(base, "$ROOT/$folder"), fileName)
    }

    private fun mimeType(fileName: String): String {
        return when (fileName.substringAfterLast('.', "").lowercase()) {
            "jpg", "jpeg" -> "image/jpeg"
            "png" -> "image/png"
            "gif" -> "image/gif"
            "webp" -> "image/webp"
            "bmp" -> "image/bmp"
            "mp4" -> "video/mp4"
            "webm" -> "video/webm"
            else -> "application/octet-stream"
        }
    }
}
