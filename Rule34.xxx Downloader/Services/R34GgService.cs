using HtmlAgilityPack;
using R34Downloader.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace R34Downloader.Services
{
    /// <summary>
    /// rule34.gg support.
    /// Post lists always come from the website search page, because the public API
    /// (api.rule34.gg) has no search endpoint. The API is used for post metadata and
    /// accepts the user's key through the X-API-Key header.
    /// </summary>
    public static class R34GgService
    {
        #region Fields

        private const string SiteUrl = "https://rule34.gg/";
        private const string ApiUrl = "https://api.rule34.gg/";
        private const byte PageSize = 44;
        private const int MaxPages = 2000;
        private const int ApiBatchSize = 20;

        private static readonly Regex PostIdRegex = new Regex(@"post\?id=(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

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
        /// rule34.gg does not publish a result total, so 0 (unknown) is returned and
        /// the selection dialog falls back to its unlimited value.
        /// </summary>
        public static int GetContentCount(string tags)
        {
            return 0;
        }

        /// <summary>
        /// Checks for content with a single listing load. Returns -1 when nothing is
        /// found, otherwise 0 because the site publishes no result total.
        /// </summary>
        public static int GetSearchCount(string tags)
        {
            return GetPostIds(tags, 0).Length > 0 ? 0 : -1;
        }

        /// <summary>
        /// Downloads content by reading every post page (HTML parsing).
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

        /// <summary>
        /// Downloads content by resolving post metadata through api.rule34.gg.
        /// </summary>
        public static void DownloadContentViaApi(string path, string tags, ushort quantity, DownloadOptions options, IProgress<int> progress, IProgress<int> progress2)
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

                var posts = FetchPosts(postIds);
                var batch = postIds.Take(quantity - processed).ToArray();
                var processedBefore = processed;

                BulkDownloader.ForEach(
                    batch,
                    options.Parallelism,
                    postId =>
                    {
                        Dictionary<string, object> post;
                        if (posts.TryGetValue(postId, out post))
                        {
                            SaveApiPost(path, postId, post, options);
                        }
                        else
                        {
                            // The API only returns verified, non-archived posts.
                            DownloadParsedPost(path, postId, options);
                        }
                    },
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
            var document = SitePageLoader.Load($"{SiteUrl}?tags={tags}&page={page}", SiteUrl);
            var nodes = document.DocumentNode.SelectNodes("//a[@href]");
            if (nodes == null)
            {
                return new string[0];
            }

            var ids = new List<string>();
            foreach (var node in nodes)
            {
                var match = PostIdRegex.Match(node.GetAttributeValue("href", string.Empty));
                if (!match.Success)
                {
                    continue;
                }

                var id = match.Groups[1].Value;
                if (!ids.Contains(id))
                {
                    ids.Add(id);
                }
            }

            return ids.ToArray();
        }

        private static Dictionary<string, Dictionary<string, object>> FetchPosts(IEnumerable<string> postIds)
        {
            var result = new Dictionary<string, Dictionary<string, object>>();
            var ids = postIds.ToArray();

            for (var offset = 0; offset < ids.Length; offset += ApiBatchSize)
            {
                DownloadControlService.WaitIfPaused();

                var query = string.Join("&", ids.Skip(offset).Take(ApiBatchSize).Select(id => "post_id_list=" + id));
                var json = SitePageLoader.GetJson($"{ApiUrl}post/list?{query}", SettingsModel.GgApiKey);

                List<Dictionary<string, object>> items;
                try
                {
                    items = new JavaScriptSerializer().Deserialize<List<Dictionary<string, object>>>(json);
                }
                catch (Exception)
                {
                    // A malformed response is handled per post through the page fallback.
                    continue;
                }

                if (items == null)
                {
                    continue;
                }

                foreach (var item in items)
                {
                    object idValue;
                    if (item.TryGetValue("id", out idValue))
                    {
                        result[Convert.ToString(idValue)] = item;
                    }
                }
            }

            return result;
        }

        private static void SaveApiPost(string path, string postId, Dictionary<string, object> post, DownloadOptions options)
        {
            var tags = new List<string>();

            object tagsValue;
            if (post.TryGetValue("tags", out tagsValue))
            {
                var tagItems = tagsValue as IEnumerable<object>;
                if (tagItems != null)
                {
                    tags.AddRange(tagItems.Select(Convert.ToString));
                }
            }

            string mediaUrl = null;

            object fileValue;
            if (post.TryGetValue("file", out fileValue))
            {
                var file = fileValue as Dictionary<string, object>;
                object urlValue;
                if (file != null && file.TryGetValue("url", out urlValue))
                {
                    mediaUrl = Convert.ToString(urlValue);
                }
            }

            PostMediaSaver.TrySave(path, postId, mediaUrl, tags.ToArray(), options);
        }

        private static void DownloadParsedPost(string path, string postId, DownloadOptions options)
        {
            var document = SitePageLoader.Load($"{SiteUrl}post?id={postId}", SiteUrl);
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
            var videoSource = document.DocumentNode.SelectSingleNode("//video//source[@src]")
                ?? document.DocumentNode.SelectSingleNode("//video[@src]");

            if (videoSource != null)
            {
                return videoSource.GetAttributeValue("src", null);
            }

            var media = document.DocumentNode.SelectSingleNode("//img[@id='media']");
            if (media != null)
            {
                return media.GetAttributeValue("src", null);
            }

            var preview = document.DocumentNode.SelectSingleNode("//meta[@property='og:image']");
            return preview?.GetAttributeValue("content", null);
        }

        #endregion
    }
}
