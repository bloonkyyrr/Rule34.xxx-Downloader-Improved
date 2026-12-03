using HtmlAgilityPack;
using R34Downloader.Models;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;

namespace R34Downloader.Services
{
    /// <summary>
    /// HTML parsing service.
    /// </summary>
    public static class R34HtmlService
    {
        #region Fields
        private const string ContentUrl = "https://rule34.xxx/index.php?page=post&s=list&tags=";

        private const byte PageSize = 42;

        #endregion

        #region Methods

        /// <summary>
        /// Checks for the presence of content for the specified tags.
        /// </summary>
        /// <param name="tags">Tags.</param>
        /// <returns>Return True if any content is found, otherwise False.</returns>
        public static bool IsSomethingFound(string tags)
        {
            var document = LoadHtmlDocument($"{ContentUrl}{tags}");
            var nodes = document.DocumentNode.SelectNodes("//div[@class='content']//span[@class='thumb']");

            return nodes != null;
        }

        /// <summary>
        /// Returns the maximum page for the specified tags.
        /// </summary>
        /// <param name="tags">Tags.</param>
        /// <returns>Returns the maximum page or 0 if nothing is found.</returns>
        public static int GetMaxPid(string tags)
        {
            var document = LoadHtmlDocument($"{ContentUrl}{tags}");
            var nodes = document.DocumentNode.SelectSingleNode("//div[@class='pagination']//a[@alt='last page']");
            var pidString = nodes?.GetAttributeValue("href", null);

            if (pidString == null)
            {
                return default;
            }

            var maxPid = pidString.Substring(pidString.LastIndexOf('=') + 1, pidString.Length - pidString.LastIndexOf('=') - 1);

            return Convert.ToInt32(maxPid);
        }

        /// <summary>
        /// Returns the amount of content on the specified page for the specified tags.
        /// </summary>
        /// <param name="tags">Tags.</param>
        /// <param name="pid">Page.</param>
        /// <returns>Returns the amount of content on the page, or -1 if nothing is found.</returns>
        public static int GetCountContent(string tags, int pid)
        {
            var document = LoadHtmlDocument($"{ContentUrl}{tags}&pid={pid}");
            var nodes = document.DocumentNode.SelectNodes("//div[@class='content']//span[@class='thumb']/a");

            if (nodes != null && pid == 0)
            {
                return nodes.Count;
            }

            if (nodes != null && pid != 0)
            {
                return pid + nodes.Count;
            }

            return ushort.MaxValue;
        }

        /// <summary>
        /// Returns the amount of content for the tags from a single listing load,
        /// or -1 when nothing is found.
        /// </summary>
        public static int GetSearchCount(string tags)
        {
            var document = LoadHtmlDocument($"{ContentUrl}{tags}");
            var nodes = document.DocumentNode.SelectNodes("//div[@class='content']//span[@class='thumb']/a");
            if (nodes == null || nodes.Count == 0)
            {
                return -1;
            }

            var lastPageNode = document.DocumentNode.SelectSingleNode("//div[@class='pagination']//a[@alt='last page']");
            var lastPageHref = lastPageNode?.GetAttributeValue("href", null);
            if (string.IsNullOrEmpty(lastPageHref))
            {
                return nodes.Count;
            }

            int pid;
            if (!int.TryParse(lastPageHref.Substring(lastPageHref.LastIndexOf('=') + 1), out pid) || pid <= 0)
            {
                return nodes.Count;
            }

            var lastPage = LoadHtmlDocument($"{ContentUrl}{tags}&pid={pid}");
            var lastPageNodes = lastPage.DocumentNode.SelectNodes("//div[@class='content']//span[@class='thumb']/a");
            return pid + (lastPageNodes?.Count ?? 0);
        }

        /// <summary>
        /// Downloads the specified content in the specified quantity.
        /// </summary>
        /// <param name="path">Path to save files.</param>
        /// <param name="tags">Tags.</param> 
        /// <param name="quantity">Quantity.</param>
        /// <param name="progress"><see cref="IProgress{T}"/></param>
        /// <param name="progress2"><see cref="IProgress{T}"/></param>
        public static void DownloadContent(string path, string tags, ushort quantity, DownloadOptions options, IProgress<int> progress, IProgress<int> progress2)
        {
            var maxPages = quantity;
            ushort residue = PageSize;

            if (quantity < PageSize)
            {
                maxPages = PageSize;
                residue = quantity;
            }

            for (var pid = 0; pid < maxPages; pid += PageSize)
            {
                DownloadControlService.WaitIfPaused();

                var document = LoadHtmlDocument($"{ContentUrl}{tags}&pid={pid}");
                var nodes = document.DocumentNode.SelectNodes("//div[@class='content']//span[@class='thumb']/a");

                var posts = nodes.Select(x => x.GetAttributeValue("href", "").Replace("&amp;", "&"))
                    .Where(x => !string.IsNullOrEmpty(x))
                    .ToArray();

                DownloadPosts(posts, path, pid, residue, maxPages, options, progress, progress2);
            }
        }

        #endregion

        #region Helpers

        private static void DownloadPosts(string[] posts, string path, int pid, int residue, int maxPages, DownloadOptions options, IProgress<int> progress, IProgress<int> progress2)
        {
            var maxPosts = posts.Length;
            if (maxPages - pid < PageSize)
            {
                maxPosts = maxPages - pid;
            }
            else if (maxPages - pid == PageSize)
            {
                maxPosts = residue;
            }

            if (maxPosts <= 0)
            {
                return;
            }

            var indices = new int[maxPosts];
            for (var i = 0; i < maxPosts; i++)
            {
                indices[i] = i;
            }

            BulkDownloader.ForEach(
                indices,
                options.Parallelism,
                i => DownloadPost(posts[i], path, options),
                completed =>
                {
                    var reportStatus = pid + completed;
                    progress.Report(reportStatus);
                    progress2.Report(reportStatus);
                });
        }

        private static void DownloadPost(string post, string path, DownloadOptions options)
        {
            var postId = ExtractPostId(post);
            if (IsPostAlreadyDownloaded(path, postId))
            {
                return;
            }

            var document = LoadHtmlDocument($"https://rule34.xxx/{post}");

            var postTags = ExtractPostTags(document);
            if (TagBlacklistService.ContainsBlacklistedTags(postTags))
            {
                return;
            }

            var videoNode = document.DocumentNode.SelectSingleNode("//video[@id='gelcomVideoPlayer']/source");
            var imageNode = document.DocumentNode.SelectSingleNode("//meta[@property='og:image']");

            if (videoNode != null && options.Video)
            {
                var videoUrl = videoNode.GetAttributeValue("src", null);
                if (videoUrl != null)
                {
                    var filename = Path.GetFileName(videoUrl);
                    var questionMarkIndex = filename.IndexOf('?');
                    var id = questionMarkIndex > 0 ? filename.Substring(0, questionMarkIndex) : filename;
                    if (questionMarkIndex > 0)
                    {
                        filename = Path.GetFileName(filename.Substring(0, questionMarkIndex));
                    }

                    DownloadService.Download(videoUrl, Path.Combine(path, "Video", filename), id, "Video");
                }
            }
            else
            {
                var imageUrl = imageNode?.GetAttributeValue("content", null);
                if (imageUrl != null)
                {
                    var id = imageUrl.Split('?')[1];
                    imageUrl = imageUrl.Substring(0, imageUrl.LastIndexOf('?'));
                    var filename = $"{id}{Path.GetExtension(imageUrl)}";

                    if (filename.Contains(".gif") && options.Gif)
                    {
                        DownloadService.Download(imageUrl, Path.Combine(path, "Gif", filename), id, "Gif");
                    }
                    else if (!filename.Contains(".gif") && options.Images)
                    {
                        DownloadService.Download(imageUrl, Path.Combine(path, "Images", filename), id, "Image");
                    }
                }
            }
        }

        private static void PauseAwareDelay(int milliseconds)
        {
            var elapsed = 0;
            while (elapsed < milliseconds)
            {
                DownloadControlService.WaitIfPaused();
                var step = Math.Min(50, milliseconds - elapsed);
                Thread.Sleep(step);
                elapsed += step;
            }
        }

        /// <summary>
        /// Extracts all tags from a post's HTML page.
        /// </summary>
        /// <param name="document">The HTML document of the post.</param>
        /// <returns>Array of tag strings, or empty array if none found.</returns>
        private static string[] ExtractPostTags(HtmlDocument document)
        {
            if (document == null || document.DocumentNode == null)
            {
                return new string[0];
            }

            try
            {
                // Tags on rule34.xxx are typically in link elements with specific class/href pattern
                // Looking for tags that link to search pages
                var tagNodes = document.DocumentNode.SelectNodes("//a[contains(@href, 'tags=')]");

                if (tagNodes == null || tagNodes.Count == 0)
                {
                    return new string[0];
                }

                var tags = new System.Collections.Generic.List<string>();
                foreach (var node in tagNodes)
                {
                    var href = node.GetAttributeValue("href", "");
                    if (href.Contains("tags="))
                    {
                        var tagName = node.InnerText?.Trim();
                        if (!string.IsNullOrEmpty(tagName))
                        {
                            // Replace underscores with spaces for consistency, then back to check against ai_generated
                            tags.Add(tagName);
                        }
                    }
                }

                return tags.ToArray();
            }
            catch
            {
                // If tag extraction fails, return empty array to allow download
                return new string[0];
            }
        }

        private static string ExtractPostId(string postHref)
        {
            if (string.IsNullOrEmpty(postHref))
            {
                return null;
            }

            const string idMarker = "id=";
            var idIndex = postHref.IndexOf(idMarker, StringComparison.OrdinalIgnoreCase);
            if (idIndex < 0)
            {
                return null;
            }

            var idStart = idIndex + idMarker.Length;
            var idEnd = postHref.IndexOf('&', idStart);
            return idEnd >= 0 ? postHref.Substring(idStart, idEnd - idStart) : postHref.Substring(idStart);
        }

        private static bool IsPostAlreadyDownloaded(string savePath, string postId)
        {
            if (string.IsNullOrEmpty(postId))
            {
                return false;
            }

            var subFolders = new[] { "Images", "Gif", "Video" };
            foreach (var subFolder in subFolders)
            {
                var folder = Path.Combine(savePath, subFolder);
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                if (Directory.EnumerateFiles(folder, postId + ".*").Any())
                {
                    return true;
                }
            }

            return false;
        }

        private static HtmlDocument LoadHtmlDocument(string url)
        {
            var htmlWeb = new HtmlWeb
            {
                PreRequest = request =>
                {
                    if (request != null)
                    {
                        request.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/141.0.0.0 Safari/537.36";
                        request.Referer = "https://rule34.xxx/";
                        request.Host = "rule34.xxx";

                        request.CookieContainer = new CookieContainer();

                        request.CookieContainer.Add(new Cookie
                        {
                            Name = "gdpr",
                            Value = "1",
                            Domain = ".rule34.xxx",
                            Path = "/",
                            Expires = DateTime.Now.AddYears(1)
                        });

                        request.CookieContainer.Add(new Cookie
                        {
                            Name = "gdpr-consent",
                            Value = "1",
                            Domain = ".rule34.xxx",
                            Path = "/",
                            Expires = DateTime.Now.AddYears(1)
                        });
                    }

                    return true;
                }
            };

            for (int attempt = 1; ; attempt++)
            {
                DownloadControlService.WaitIfPaused();

                try
                {
                    return htmlWeb.Load(url);
                }
                catch (Exception ex)
                {
                    if (!IsTransientNetworkException(ex))
                    {
                        throw;
                    }

                    DownloadControlService.ReportRetry("Temporary Rule34 page issue; retrying...");
                    PauseAwareDelay(GetRetryDelay(ex, attempt));
                }
            }
        }

        private static int GetRetryDelay(Exception exception, int attempt)
        {
            var webException = exception as WebException;
            using (var response = webException?.Response as HttpWebResponse)
            {
                if (response != null && (int)response.StatusCode == 429)
                {
                    var retryAfter = response.Headers[HttpResponseHeader.RetryAfter];
                    if (int.TryParse(retryAfter, out var seconds))
                    {
                        return (int)Math.Min(seconds * 1000L, int.MaxValue);
                    }

                    if (DateTimeOffset.TryParse(retryAfter, out var retryDate))
                    {
                        return (int)Math.Max(0, Math.Min((retryDate - DateTimeOffset.UtcNow).TotalMilliseconds, int.MaxValue));
                    }
                }
            }

            var exponent = Math.Min(Math.Max(attempt - 1, 0), 5);
            return Math.Min(1000 * (int)Math.Pow(2, exponent), 30000);
        }

        private static bool IsTransientNetworkException(Exception exception)
        {
            for (var current = exception; current != null; current = current.InnerException)
            {
                var webException = current as WebException;
                if (webException != null)
                {
                    if (webException.Status != WebExceptionStatus.ProtocolError)
                    {
                        return true;
                    }

                    var response = webException.Response as HttpWebResponse;
                    if (response != null)
                    {
                        var statusCode = (int)response.StatusCode;
                        if (statusCode == 408 || statusCode == 429 || statusCode >= 500)
                        {
                            return true;
                        }
                    }
                }

                if (current is IOException ||
                    current is System.Net.Sockets.SocketException ||
                    current is TimeoutException)
                {
                    return true;
                }
            }

            return false;
        }

        #endregion
    }
}
