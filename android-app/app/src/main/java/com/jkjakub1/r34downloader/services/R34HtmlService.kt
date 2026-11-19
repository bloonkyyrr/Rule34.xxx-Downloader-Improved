package com.jkjakub1.r34downloader.services

import android.content.Context
import com.jkjakub1.r34downloader.data.DownloadedIndex
import com.jkjakub1.r34downloader.data.Settings
import org.jsoup.HttpStatusException
import org.jsoup.Jsoup
import org.jsoup.nodes.Document

/** Port of R34HtmlService. */
object R34HtmlService {

    private const val CONTENT_URL = "https://rule34.xxx/index.php?page=post&s=list&tags="
    private const val PAGE_SIZE = 42

    /** Checks for the presence of content for the specified tags. */
    fun isSomethingFound(tags: String): Boolean {
        val document = loadDocument("$CONTENT_URL$tags")
        return document.select("div.content span.thumb").isNotEmpty()
    }

    /** Returns the maximum page for the specified tags, or 0 when nothing is found. */
    fun getMaxPid(tags: String): Int {
        val document = loadDocument("$CONTENT_URL$tags")
        val node = document.selectFirst("div.pagination a[alt=last page]") ?: return 0
        val href = node.attr("href")
        if (href.isEmpty()) return 0
        val lastEquals = href.lastIndexOf('=')
        if (lastEquals < 0) return 0
        return href.substring(lastEquals + 1).toIntOrNull() ?: 0
    }

    /** Returns the amount of content on the specified page, or 65535 when nothing is found. */
    fun getCountContent(tags: String, pid: Int): Int {
        val document = loadDocument("$CONTENT_URL$tags&pid=$pid")
        val nodes = document.select("div.content span.thumb a")
        if (nodes.isNotEmpty()) {
            return if (pid == 0) nodes.size else pid + nodes.size
        }
        return 65535
    }

    /** Downloads the specified content in the specified quantity. */
    fun downloadContent(
        context: Context,
        tags: String,
        quantity: Int,
        onProgress: (Int) -> Unit,
        onProgressText: (Int) -> Unit
    ) {
        var maxPages = quantity
        var residue = PAGE_SIZE

        if (quantity < PAGE_SIZE) {
            maxPages = PAGE_SIZE
            residue = quantity
        }

        var pid = 0
        while (pid < maxPages) {
            DownloadControl.waitIfPaused()

            val document = loadDocument("$CONTENT_URL$tags&pid=$pid")
            val posts = document.select("div.content span.thumb a")
                .mapNotNull { it.attr("href").replace("&amp;", "&") }
                .filter { it.isNotEmpty() }

            downloadPosts(context, posts, pid, residue, maxPages, onProgress, onProgressText)
            pid += PAGE_SIZE
        }
    }

    private fun downloadPosts(
        context: Context,
        posts: List<String>,
        pid: Int,
        residue: Int,
        maxPages: Int,
        onProgress: (Int) -> Unit,
        onProgressText: (Int) -> Unit
    ) {
        var maxPosts = posts.size
        if (maxPages - pid < PAGE_SIZE) {
            maxPosts = maxPages - pid
        } else if (maxPages - pid == PAGE_SIZE) {
            maxPosts = residue
        }

        for (i in 0 until maxPosts) {
            DownloadControl.waitIfPaused()

            val postHref = posts.getOrNull(i) ?: break
            val postId = extractPostId(postHref)
            if (DownloadedIndex.contains(context, postId)) {
                val skippedStatus = pid + i + 1
                onProgress(skippedStatus)
                onProgressText(skippedStatus)
                continue
            }

            val document = loadDocument("https://rule34.xxx/$postHref")

            val postTags = extractPostTags(document)
            if (TagBlacklist.containsBlacklistedTags(postTags)) {
                val skippedStatus = pid + i + 1
                onProgress(skippedStatus)
                onProgressText(skippedStatus)
                pauseAwareDelay(500)
                continue
            }

            val videoNode = document.selectFirst("video#gelcomVideoPlayer source")
            val imageNode = document.selectFirst("meta[property=og:image]")

            if (videoNode != null && Settings.video) {
                val videoUrl = videoNode.attr("src")
                if (videoUrl.isNotEmpty()) {
                    var fileName = videoUrl.substringAfterLast('/')
                    val questionMarkIndex = fileName.indexOf('?')
                    val id: String
                    if (questionMarkIndex > 0) {
                        id = fileName.substring(0, questionMarkIndex)
                        fileName = fileName.substring(0, questionMarkIndex)
                    } else {
                        id = fileName
                    }
                    DownloadService.download(context, videoUrl, "Video", fileName, id, "Video")
                }
            } else {
                val imageUrlRaw = imageNode?.attr("content")
                if (!imageUrlRaw.isNullOrEmpty()) {
                    val id = if (imageUrlRaw.contains('?')) imageUrlRaw.substringAfter('?') else imageUrlRaw
                    val imageUrl = imageUrlRaw.substringBeforeLast('?')
                    val fileName = id + fileExtension(imageUrl)

                    if (fileName.contains(".gif") && Settings.gif) {
                        DownloadService.download(context, imageUrl, "Gif", fileName, id, "Gif")
                    } else if (!fileName.contains(".gif") && Settings.images) {
                        DownloadService.download(context, imageUrl, "Images", fileName, id, "Image")
                    }
                }
            }

            val reportStatus = pid + i + 1
            onProgress(reportStatus)
            onProgressText(reportStatus)

            pauseAwareDelay(500)
        }
    }

    private fun pauseAwareDelay(milliseconds: Int) {
        var elapsed = 0
        while (elapsed < milliseconds) {
            DownloadControl.waitIfPaused()
            val step = minOf(50, milliseconds - elapsed)
            try {
                Thread.sleep(step.toLong())
            } catch (interrupted: InterruptedException) {
                Thread.currentThread().interrupt()
                return
            }
            elapsed += step
        }
    }

    /** Extracts all tags from a post's HTML page. */
    private fun extractPostTags(document: Document): List<String> {
        val tags = mutableListOf<String>()
        document.select("a[href*=tags=]").forEach { node ->
            val href = node.attr("href")
            if (href.contains("tags=")) {
                val tagName = node.text().trim()
                if (tagName.isNotEmpty()) tags.add(tagName)
            }
        }
        return tags
    }

    private fun extractPostId(postHref: String): String? {
        if (postHref.isEmpty()) return null
        val marker = "id="
        val idIndex = postHref.indexOf(marker, ignoreCase = true)
        if (idIndex < 0) return null
        val idStart = idIndex + marker.length
        val idEnd = postHref.indexOf('&', idStart)
        return if (idEnd >= 0) postHref.substring(idStart, idEnd) else postHref.substring(idStart)
    }

    private fun fileExtension(url: String): String {
        if (url.isEmpty()) return ""
        val clean = url.substringBefore('?').substringBefore('#')
        val name = clean.substringAfterLast('/')
        val dot = name.lastIndexOf('.')
        return if (dot >= 0) name.substring(dot) else ""
    }

    private fun loadDocument(url: String): Document {
        var attempt = 1
        while (true) {
            DownloadControl.waitIfPaused()

            try {
                return Jsoup.connect(url)
                    .userAgent(Http.USER_AGENT)
                    .referrer("https://rule34.xxx/")
                    .cookie("gdpr", "1")
                    .cookie("gdpr-consent", "1")
                    .timeout(60_000)
                    .maxBodySize(0)
                    .get()
            } catch (e: Exception) {
                val status = (e as? HttpStatusException)?.statusCode
                if (status != null) {
                    if (!Http.isTransientStatus(status)) throw e
                } else if (!Http.isTransient(e)) {
                    throw e
                }

                DownloadControl.reportRetry("Temporary Rule34 page issue; retrying...")
                pauseAwareDelay(Http.networkDelay(attempt))
                attempt++
            }
        }
    }
}
