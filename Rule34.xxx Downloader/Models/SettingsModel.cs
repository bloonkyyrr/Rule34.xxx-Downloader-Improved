namespace R34Downloader.Models
{
    /// <summary>
    /// Settings DTO model.
    /// </summary>
    public static class SettingsModel
    {
        /// <summary>
        /// Limit
        /// </summary>
        public static ushort Limit { get; set; }

        /// <summary>
        /// Flag for images.
        /// </summary>
        public static bool Images { get; set; }

        /// <summary>
        /// Flag for gifs.
        /// </summary>
        public static bool Gif { get; set; }

        /// <summary>
        /// Flag for videos.
        /// </summary>
        public static bool Video { get; set; }

        /// <summary>
        /// Parsing method flag.
        /// </summary>
        public static bool IsApi { get; set; }

        /// <summary>
        /// User ID for API.
        /// </summary>
        public static string UserId { get; set; }

        /// <summary>
        /// API Key.
        /// </summary>
        public static string ApiKey { get; set; }

        /// <summary>
        /// Parsing method flag for rule34.gg.
        /// </summary>
        public static bool IsApiGg { get; set; }

        /// <summary>
        /// API key for rule34.gg (sent as the X-API-Key header).
        /// </summary>
        public static string GgApiKey { get; set; }

        /// <summary>
        /// Enable file size limit filter.
        /// </summary>
        public static bool EnableFileSizeLimit { get; set; }

        /// <summary>
        /// Maximum file size in MB (0 = no limit).
        /// </summary>
        public static double MaxFileSizeMB { get; set; }

        /// <summary>
        /// Space-separated tags that should not be downloaded.
        /// </summary>
        public static string BlacklistedTags { get; set; } = "ai_generated";

        /// <summary>
        /// Amount of posts fetched and saved at the same time.
        /// </summary>
        public static int ParallelDownloads { get; set; } = 4;
    }
}