namespace R34Downloader.Models
{
    /// <summary>
    /// Per-download options captured when a download starts, so several sites can
    /// run at the same time without changing each other's selection.
    /// </summary>
    public sealed class DownloadOptions
    {
        /// <summary>
        /// Maximum amount of posts to download.
        /// </summary>
        public ushort Limit { get; set; }

        /// <summary>
        /// Flag for images.
        /// </summary>
        public bool Images { get; set; }

        /// <summary>
        /// Flag for gifs.
        /// </summary>
        public bool Gif { get; set; }

        /// <summary>
        /// Flag for videos.
        /// </summary>
        public bool Video { get; set; }

        /// <summary>
        /// Amount of posts fetched and saved at the same time.
        /// </summary>
        public int Parallelism { get; set; }

        /// <summary>
        /// Takes a snapshot of the current download selection.
        /// </summary>
        public static DownloadOptions FromSettings()
        {
            return new DownloadOptions
            {
                Limit = SettingsModel.Limit,
                Images = SettingsModel.Images,
                Gif = SettingsModel.Gif,
                Video = SettingsModel.Video,
                Parallelism = SettingsModel.ParallelDownloads
            };
        }
    }
}
