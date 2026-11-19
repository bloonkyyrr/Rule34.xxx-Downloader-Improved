package com.jkjakub1.r34downloader.services

import android.content.ContentResolver
import android.content.ContentValues
import android.content.Context
import android.net.Uri
import android.os.Build
import android.os.Environment
import android.provider.DocumentsContract
import android.provider.MediaStore
import com.jkjakub1.r34downloader.data.Settings
import java.io.File

/**
 * Saves completed files.
 *
 * When a destination folder was picked in Settings the files go into
 * "<folder>/{Images,Gif,Video}" through the Storage Access Framework. Otherwise
 * they land in Download/Rule34Downloader/{Images,Gif,Video}: Android 10+ writes
 * through MediaStore so no storage permission is needed, while older versions
 * fall back to the public Downloads directory.
 */
object MediaSink {

    private const val DEFAULT_ROOT = "Download/Rule34Downloader"
    private const val LEGACY_ROOT = "Rule34Downloader"

    private data class Child(val name: String, val uri: Uri, val mimeType: String)

    private fun relativePath(folder: String): String = "$DEFAULT_ROOT/$folder"

    /** True when the user picked a custom destination folder in Settings. */
    fun hasCustomFolder(): Boolean = Settings.downloadTreeUri.isNotEmpty()

    /** Human readable destination, used by the UI. */
    fun customLocationLabel(): String {
        if (!hasCustomFolder()) return DEFAULT_ROOT
        val tree = treeUri() ?: return DEFAULT_ROOT
        val documentId = try {
            DocumentsContract.getTreeDocumentId(tree)
        } catch (e: Exception) {
            return DEFAULT_ROOT
        }
        if (documentId.isEmpty()) return DEFAULT_ROOT
        val volume = documentId.substringBefore(':', "")
        val path = documentId.substringAfter(':', documentId)
        val prefix = when {
            volume.equals("primary", ignoreCase = true) -> "Internal storage"
            volume.isNotEmpty() -> "SD card $volume"
            else -> ""
        }
        return when {
            prefix.isEmpty() -> path
            path.isEmpty() -> prefix
            else -> "$prefix/$path"
        }
    }

    fun exists(context: Context, folder: String, fileName: String): Boolean {
        if (hasCustomFolder()) {
            val tree = treeUri() ?: return false
            val root = rootDocument(tree) ?: return false
            val directory = findChild(context, tree, root, folder, requireDirectory = true) ?: return false
            return findChild(context, tree, directory, fileName, requireDirectory = false) != null
        }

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
        if (hasCustomFolder()) {
            val tree = treeUri() ?: return false
            val root = rootDocument(tree) ?: return false
            val resolver = context.contentResolver
            val directory = findChild(context, tree, root, folder, requireDirectory = true)
                ?: DocumentsContract.createDocument(
                    resolver,
                    root,
                    DocumentsContract.Document.MIME_TYPE_DIR,
                    folder
                )
                ?: return false

            val document = try {
                DocumentsContract.createDocument(resolver, directory, mimeType(fileName), fileName)
            } catch (e: Exception) {
                null
            } ?: return false

            return try {
                val output = resolver.openOutputStream(document)
                if (output == null) {
                    delete(resolver, document)
                    false
                } else {
                    output.use { stream -> source.inputStream().use { it.copyTo(stream) } }
                    true
                }
            } catch (e: Exception) {
                delete(resolver, document)
                false
            }
        }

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

    /** The folder tree picked in Settings, or null when none is usable. */
    fun treeUri(): Uri? {
        if (!hasCustomFolder()) return null
        return try {
            Uri.parse(Settings.downloadTreeUri)
        } catch (e: Exception) {
            null
        }
    }

    private fun rootDocument(tree: Uri): Uri? {
        return try {
            DocumentsContract.buildDocumentUriUsingTree(tree, DocumentsContract.getTreeDocumentId(tree))
        } catch (e: Exception) {
            null
        }
    }

    private fun findChild(
        context: Context,
        tree: Uri,
        parent: Uri,
        name: String,
        requireDirectory: Boolean
    ): Uri? {
        return children(context, tree, parent).firstOrNull { child ->
            child.name == name &&
                (!requireDirectory || child.mimeType == DocumentsContract.Document.MIME_TYPE_DIR)
        }?.uri
    }

    private fun children(context: Context, tree: Uri, parent: Uri): List<Child> {
        val resolver = context.contentResolver
        val parentId = try {
            DocumentsContract.getDocumentId(parent)
        } catch (e: Exception) {
            return emptyList()
        }
        val childrenUri = try {
            DocumentsContract.buildChildDocumentsUriUsingTree(tree, parentId)
        } catch (e: Exception) {
            return emptyList()
        }

        val result = ArrayList<Child>()
        try {
            resolver.query(
                childrenUri,
                arrayOf(
                    DocumentsContract.Document.COLUMN_DOCUMENT_ID,
                    DocumentsContract.Document.COLUMN_DISPLAY_NAME,
                    DocumentsContract.Document.COLUMN_MIME_TYPE
                ),
                null,
                null,
                null
            )?.use { cursor ->
                while (cursor.moveToNext()) {
                    val documentId = cursor.getString(0) ?: continue
                    val displayName = cursor.getString(1) ?: continue
                    val mimeType = cursor.getString(2).orEmpty()
                    result.add(
                        Child(
                            displayName,
                            DocumentsContract.buildDocumentUriUsingTree(tree, documentId),
                            mimeType
                        )
                    )
                }
            }
        } catch (e: Exception) {
            // An unreadable folder behaves like a missing one.
        }
        return result
    }

    private fun delete(resolver: ContentResolver, uri: Uri) {
        try {
            DocumentsContract.deleteDocument(resolver, uri)
        } catch (_: Exception) {
        }
    }

    private fun legacyFile(folder: String, fileName: String): File {
        val base = Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_DOWNLOADS)
        return File(File(base, "$LEGACY_ROOT/$folder"), fileName)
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
