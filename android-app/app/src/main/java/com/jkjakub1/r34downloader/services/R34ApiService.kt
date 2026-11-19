package com.jkjakub1.r34downloader.services

import android.content.Context
import com.jkjakub1.r34downloader.data.Settings
import org.w3c.dom.Document
import org.w3c.dom.Element
import java.io.ByteArrayInputStream
import javax.xml.parsers.DocumentBuilderFactory

/** Port of R34ApiService. */
object R34ApiService {

    private const val API_URL = "https://api.rule34.xxx/index.php?page=dapi&s=post&q=index"
    private const val PAGE_SIZE = 100

    /** Returns the amount of content for the given tags. */
    fun getContentCount(tags: String): Int {
        val url = authenticatedUrl("$API_URL&tags=$tags")
        var lastError: Exception? = null

        for (attempt in 1..3) {
            try {
                val xml = Http.getStringWithRetry(url)
                val document = parse(xml)
                val root = document.documentElement ?: throw IllegalStateException("Empty API response")
                if (root.nodeName == "error") throw IllegalStateException(root.textContent)
                return root.getAttribute("count").toIntOrNull() ?: 0
            } catch (e: DownloadControl.CancelledException) {
                throw e
            } catch (e: Exception) {
                lastError = e
                try {
                    Thread.sleep(500L * attempt)
                } catch (interrupted: InterruptedException) {
                    Thread.currentThread().interrupt()
                    break
                }
            }
        }

        throw lastError ?: IllegalStateException("Unable to reach the Rule34 API")
    }

    /** Downloads the specified content in the specified quantity. */
    fun downloadContent(
        context: Context,
        tags: String,
        quantity: Int,
        onProgress: (Int) -> Unit,
        onProgressText: (Int) -> Unit
    ) {
        val maxPid = when {
            quantity <= PAGE_SIZE -> 1
            quantity % PAGE_SIZE == 0 -> quantity / PAGE_SIZE - 1
            else -> quantity / PAGE_SIZE
        }

        for (pid in 0..maxPid) {
            DownloadControl.waitIfPaused()

            val document = loadPosts(authenticatedUrl("$API_URL&tags=$tags&pid=$pid"))
            val root = document.documentElement ?: continue
            val posts = elementsOf(root)
            val postCount = if (quantity - pid * PAGE_SIZE < PAGE_SIZE) {
                quantity - pid * PAGE_SIZE
            } else {
                PAGE_SIZE
            }

            for (i in 0 until postCount) {
                DownloadControl.waitIfPaused()

                val post = posts.getOrNull(i) ?: break
                var url = post.getAttribute("file_url")
                val id = post.getAttribute("id")
                val extension = fileExtension(url)
                val fileName = id + extension

                val tagsAttribute = post.getAttribute("tags")
                if (tagsAttribute.isNotEmpty() && TagBlacklist.containsBlacklistedTags(tagsAttribute)) {
                    val skippedStatus = pid * 100 + i + 1
                    onProgress(skippedStatus)
                    onProgressText(skippedStatus)
                    continue
                }

                if (url.isNotEmpty()) {
                    when {
                        (extension == ".mp4" || extension == ".webm") && Settings.video -> {
                            val sampleUrl = post.getAttribute("sample_url").ifEmpty { url }
                            DownloadService.download(context, sampleUrl, "Video", fileName, id, "Video")
                        }

                        extension == ".gif" && Settings.gif -> {
                            DownloadService.download(context, url, "Gif", fileName, id, "Gif")
                        }

                        extension != ".mp4" && extension != ".webm" && extension != ".gif" && Settings.images -> {
                            DownloadService.download(context, url, "Images", fileName, id, "Image")
                        }
                    }
                }

                val reportStatus = pid * 100 + i + 1
                onProgress(reportStatus)
                onProgressText(reportStatus)
            }
        }
    }

    private fun loadPosts(url: String): Document {
        var lastError: Exception? = null

        for (attempt in 1..3) {
            try {
                val xml = Http.getStringWithRetry(url)
                val document = parse(xml)
                val root = document.documentElement
                if (root != null && root.nodeName == "error") {
                    throw IllegalStateException(root.textContent)
                }
                return document
            } catch (e: DownloadControl.CancelledException) {
                throw e
            } catch (e: Exception) {
                lastError = e
                try {
                    Thread.sleep(500L * attempt)
                } catch (interrupted: InterruptedException) {
                    Thread.currentThread().interrupt()
                    break
                }
            }
        }

        throw lastError ?: IllegalStateException("Unable to reach the Rule34 API")
    }

    private fun authenticatedUrl(url: String): String {
        var authenticated = url
        val userId = Settings.userId.trim()
        val apiKey = Settings.apiKey.trim()
        if (userId.isNotEmpty()) authenticated += "&user_id=$userId"
        if (apiKey.isNotEmpty()) authenticated += "&api_key=$apiKey"
        return authenticated
    }

    private fun parse(xml: String): Document {
        val factory = DocumentBuilderFactory.newInstance()
        factory.isNamespaceAware = false
        val builder = factory.newDocumentBuilder()
        return builder.parse(ByteArrayInputStream(xml.trim().toByteArray(Charsets.UTF_8)))
    }

    private fun elementsOf(root: Element): List<Element> {
        val nodes = root.childNodes
        val result = ArrayList<Element>(nodes.length)
        for (index in 0 until nodes.length) {
            val node = nodes.item(index)
            if (node is Element) result.add(node)
        }
        return result
    }

    private fun fileExtension(url: String): String {
        if (url.isEmpty()) return ""
        val clean = url.substringBefore('?').substringBefore('#')
        val name = clean.substringAfterLast('/')
        val dot = name.lastIndexOf('.')
        return if (dot >= 0) name.substring(dot) else ""
    }
}
