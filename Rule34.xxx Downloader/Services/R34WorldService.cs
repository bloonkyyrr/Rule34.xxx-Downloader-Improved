using R34Downloader.Models;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

namespace R34Downloader.Services
{
    /// <summary>
    /// rule34.world support. The site exposes a JSON API under /api/v2, so posts and
    /// their media are resolved through it. Results are cursor-paginated (no total).
    /// </summary>
    public static class R34WorldService
    {
        #region Fields

        private const string ApiUrl = "https://rule34.world/api/v2/post/search/root";
        private const string CdnUrl = "https://rule34storage.b-cdn.net/";
        private const int PageSize = 100;
        private const int MaxPages = 2000;

        private static readonly Dictionary<string, string> SuffixByCode = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "10", "pic.jpg" },
            { "100", "mov.mp4" },
            { "114", "1080.mp4" },
            { "113", "720.mp4" },
            { "112", "480.mp4" },
            { "102", "mov256ex.mp4" },
            { "101", "mov256.mp4" }
        };

        #endregion

        #region Methods

        /// <summary>
        /// Checks for the presence of content for the specified tags.
        /// </summary>
        public static bool IsSomethingFound(string tags)
        {
            return GetSearchCount(tags) != -1;
        }

        /// <summary>
        /// rule34.world does not publish a result total, so 0 (unknown) is returned and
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
            var page = Fetch(tags, null, 1, false);
            if (page == null || page.Items.Count == 0)
            {
                return -1;
            }

            return 0;
        }

        /// <summary>
        /// Downloads content through the rule34.world API.
        /// </summary>
        public static void DownloadContent(string path, string tags, ushort quantity, DownloadOptions options, IProgress<int> progress, IProgress<int> progress2)
        {
            var processed = 0;
            string cursor = null;

            while (processed < quantity)
            {
                DownloadControlService.WaitIfPaused();

                var page = Fetch(tags, cursor, Math.Min(PageSize, quantity - processed), true);
                if (page == null || page.Items.Count == 0)
                {
                    break;
                }

                var batch = page.Items.Take(quantity - processed).ToList();
                var processedBefore = processed;

                BulkDownloader.ForEach(
                    batch,
                    options.Parallelism,
                    post => DownloadPost(path, post, options),
                    completed =>
                    {
                        var status = processedBefore + completed;
                        progress.Report(status);
                        progress2.Report(status);
                    });

                processed += batch.Count;

                if (!page.HasMore || string.IsNullOrEmpty(page.Cursor))
                {
                    break;
                }

                cursor = page.Cursor;
            }
        }

        private static void DownloadPost(string path, Dictionary<string, object> post, DownloadOptions options)
        {
            var id = Convert.ToString(post["id"]);

            var tags = new List<string>();
            object tagsValue;
            if (post.TryGetValue("tags", out tagsValue))
            {
                var tagItems = tagsValue as ArrayList;
                if (tagItems != null)
                {
                    foreach (var item in tagItems)
                    {
                        var tag = item as Dictionary<string, object>;
                        if (tag == null)
                        {
                            continue;
                        }

                        object value;
                        if (tag.TryGetValue("value", out value))
                        {
                            var name = Convert.ToString(value);
                            if (!string.IsNullOrWhiteSpace(name))
                            {
                                tags.Add(name);
                            }
                        }
                    }
                }
            }

            string mediaUrl = null;

            var type = 0;
            object typeValue;
            if (post.TryGetValue("type", out typeValue))
            {
                int.TryParse(Convert.ToString(typeValue), out type);
            }

            object filesValue;
            if (post.TryGetValue("files", out filesValue))
            {
                var files = filesValue as Dictionary<string, object>;
                if (files != null)
                {
                    string code = null;

                    if (type == 1)
                    {
                        foreach (var candidate in new[] { "100", "114", "113", "112", "102", "101" })
                        {
                            if (files.ContainsKey(candidate))
                            {
                                code = candidate;
                                break;
                            }
                        }
                    }
                    else
                    {
                        if (files.ContainsKey("10"))
                        {
                            code = "10";
                        }
                        else if (files.ContainsKey("1"))
                        {
                            code = "1";
                        }
                    }

                    if (code != null && SuffixByCode.ContainsKey(code))
                    {
                        var folder = 0;
                        int postId;
                        if (int.TryParse(id, out postId))
                        {
                            folder = postId / 1000;
                        }

                        mediaUrl = CdnUrl + "posts/" + folder + "/" + id + "/" + id + "." + SuffixByCode[code];
                    }
                }
            }

            PostMediaSaver.TrySave(path, id, mediaUrl, tags.ToArray(), options);
        }

        private static WorldPage Fetch(string tags, string cursor, int take, bool fullPosts)
        {
            var includeTags = new List<string>();
            var excludeTags = new List<string>();

            foreach (var token in (tags ?? string.Empty).Split(new[] { ' ', '+' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var decoded = Uri.UnescapeDataString(token);
                if (decoded.StartsWith("-") && decoded.Length > 1)
                {
                    excludeTags.Add(decoded.Substring(1));
                }
                else if (!string.IsNullOrWhiteSpace(decoded))
                {
                    includeTags.Add(decoded);
                }
            }

            var body = new Dictionary<string, object>
            {
                { "type", null },
                { "sortBy", 0 },
                { "includeTags", includeTags },
                { "excludeTags", excludeTags },
                { "skip", 0 },
                { "take", take },
                { "countTotal", true },
                { "checkHasMore", true },
                { "fullPosts", fullPosts }
            };

            if (!string.IsNullOrEmpty(cursor))
            {
                body["cursor"] = cursor;
            }

            var jsonBody = new JavaScriptSerializer().Serialize(body);
            var json = SitePageLoader.PostJson(ApiUrl, jsonBody);

            var data = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
            var page = new WorldPage
            {
                Items = new List<Dictionary<string, object>>(),
                Cursor = null,
                HasMore = false
            };

            object itemsValue;
            if (data.TryGetValue("items", out itemsValue))
            {
                var items = itemsValue as ArrayList;
                if (items != null)
                {
                    foreach (var item in items)
                    {
                        var dict = item as Dictionary<string, object>;
                        if (dict != null)
                        {
                            page.Items.Add(dict);
                        }
                    }
                }
            }

            object cursorValue;
            if (data.TryGetValue("cursor", out cursorValue) && cursorValue != null)
            {
                page.Cursor = Convert.ToString(cursorValue);
            }

            object hasMoreValue;
            if (data.TryGetValue("hasMore", out hasMoreValue) && hasMoreValue != null)
            {
                bool parsed;
                if (bool.TryParse(Convert.ToString(hasMoreValue), out parsed))
                {
                    page.HasMore = parsed;
                }
            }

            return page;
        }

        #endregion

        #region Nested types

        private sealed class WorldPage
        {
            public List<Dictionary<string, object>> Items { get; set; }

            public string Cursor { get; set; }

            public bool HasMore { get; set; }
        }

        #endregion
    }
}
