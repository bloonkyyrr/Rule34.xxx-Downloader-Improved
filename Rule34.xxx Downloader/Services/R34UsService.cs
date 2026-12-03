using HtmlAgilityPack;
using R34Downloader.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace R34Downloader.Services
{
    /// <summary>
    /// rule34.us support. The site does not publish a JSON API, so posts and their
    /// media are read from the HTML pages.
    /// </summary>
    public static class R34UsService
    {
        #region Fields

        private const string SiteUrl = "https://rule34.us/";
        private const byte PageSize = 42;
        private const int MaxPages = 2000;

        private static readonly Regex PageRegex = new Regex(@"page=(\d+)", RegexOptions.Compiled);

        #endregion

        #region Methods

        /// <summary>
        /// Checks for the presence of content for the specified tags.
        /// </summary>
        public static bool IsSomethingFound(string tags)
        {
            return GetPostIds(tags, 0).Length > 0;
        }

        /// <summary>
        /// Returns the amount of content for the given tags, based on the last page
        /// linked from the search page. Returns 0 when the total is unknown.
        /// </summary>
        public static int GetContentCount(string tags)
        {
            var lastPage = GetLastPage(tags);
            if (lastPage < 0)
            {
                return 0;
            }

            var count = (lastPage + 1L) * PageSize;
            return count > ushort.MaxValue ? ushort.MaxValue : (int)count;
        }

        /// <summary>
        /// Returns the amount of content for the tags from a single listing load,
        /// or -1 when nothing is found.
        /// </summary>
        public static int GetSearchCount(string tags)
        {
            var document = SitePageLoader.Load($"{SiteUrl}index.php?r=posts/index&q={tags}", SiteUrl);
            if (ExtractPostIds(document).Length == 0)
            {
                return -1;
            }

            var lastPage = GetLastPage(document);
            if (lastPage < 0)
            {
                return 0;
            }

            var count = (lastPage + 1L) * PageSize;
            return count > ushort.MaxValue ? ushort.MaxValue : (int)count;
        }

        /// <summary>
        /// Downloads the specified content in the specified quantity.
        /// </summary>
        public static void DownloadContent(string path, string tags, ushort quantity, DownloadOptions options, IProgress<int> progress, IProgress<int> progress2)
        {
            var processed = 0;

            for (var page = 0; page < MaxPages && processed < quantity; page++)
            {
                DownloadControlService.WaitIfPaused();

                var postIds = GetPostIds(tags, page);
                if (postIds.Length == 0)
                {
                    break;
                }

                var batch = postIds.Take(quantity - processed).ToArray();
                var processedBefore = processed;

                BulkDownloader.ForEach(
                    batch,
                    options.Parallelism,
                    postId => DownloadParsedPost(path, postId, options),
                    completed =>
                    {
                        var status = processedBefore + completed;
                        progress.Report(status);
                        progress2.Report(status);
                    });

                processed += batch.Length;
            }
        }

        private static string[] GetPostIds(string tags, int page)
        {
            var document = SitePageLoader.Load($"{SiteUrl}index.php?r=posts/index&q={tags}&page={page}", SiteUrl);
            return ExtractPostIds(document);
        }

        private static string[] ExtractPostIds(HtmlDocument document)
        {
            var nodes = document.DocumentNode.SelectNodes("//a[@id]");
            if (nodes == null)
            {
                return new string[0];
            }

            var ids = new List<string>();
            foreach (var node in nodes)
            {
                var href = node.GetAttributeValue("href", string.Empty);
                if (href.IndexOf("r=posts/view", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                var id = node.GetAttributeValue("id", string.Empty);
                if (id.Length > 0 && id.All(char.IsDigit) && !ids.Contains(id))
                {
                    ids.Add(id);
                }
            }

            return ids.ToArray();
        }

        private static int GetLastPage(string tags)
        {
            var document = SitePageLoader.Load($"{SiteUrl}index.php?r=posts/index&q={tags}", SiteUrl);
            return GetLastPage(document);
        }

        private static int GetLastPage(HtmlDocument document)
        {
            var nodes = document.DocumentNode.SelectNodes("//a[contains(@href,'page=')]");
            if (nodes == null)
            {
                return -1;
            }

            var lastPage = -1;
            foreach (var node in nodes)
            {
                var match = PageRegex.Match(node.GetAttributeValue("href", string.Empty));
                int page;
                if (match.Success && int.TryParse(match.Groups[1].Value, out page) && page > lastPage)
                {
                    lastPage = page;
                }
            }

            return lastPage;
        }

        private static void DownloadParsedPost(string path, string postId, DownloadOptions options)
        {
            var document = SitePageLoader.Load($"{SiteUrl}index.php?r=posts/view&id={postId}", SiteUrl);
            var tags = ExtractTags(document);
            var mediaUrl = ExtractMediaUrl(document);

            PostMediaSaver.TrySave(path, postId, mediaUrl, tags, options);
        }

        private static string[] ExtractTags(HtmlDocument document)
        {
            var keywords = document.DocumentNode
                .SelectSingleNode("//meta[@name='keywords']")
                ?.GetAttributeValue("content", string.Empty);

            if (string.IsNullOrWhiteSpace(keywords))
            {
                return new string[0];
            }

            return keywords
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(tag => tag.Trim())
                .Where(tag => tag.Length > 0)
                .ToArray();
        }

        private static string ExtractMediaUrl(HtmlDocument document)
        {
            var videoSource = document.DocumentNode.SelectSingleNode("//video//source[@type='video/mp4']")
                ?? document.DocumentNode.SelectSingleNode("//video//source[@src]")
                ?? document.DocumentNode.SelectSingleNode("//video[@src]");

            if (videoSource != null)
            {
                return videoSource.GetAttributeValue("src", null);
            }

            var anchors = document.DocumentNode.SelectNodes("//a[@href]");
            if (anchors != null)
            {
                foreach (var anchor in anchors)
                {
                    var href = anchor.GetAttributeValue("href", string.Empty);
                    if (IsMediaUrl(href))
                    {
                        return href;
                    }
                }
            }

            var image = document.DocumentNode.SelectSingleNode("//img[contains(@src,'/images/')]");
            return image?.GetAttributeValue("src", null);
        }

        private static bool IsMediaUrl(string url)
        {
            if (string.IsNullOrEmpty(url) ||
                url.IndexOf("thumbnails", StringComparison.OrdinalIgnoreCase) >= 0 ||
                url.IndexOf("/images/", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            var extension = Path.GetExtension(url.Split('?')[0]).ToLowerInvariant();
            return extension == ".jpg" ||
                   extension == ".jpeg" ||
                   extension == ".png" ||
                   extension == ".gif" ||
                   extension == ".webp" ||
                   extension == ".mp4" ||
                   extension == ".webm";
        }

        #endregion
    }
}
