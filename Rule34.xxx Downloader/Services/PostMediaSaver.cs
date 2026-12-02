using R34Downloader.Models;
using System;
using System.IO;

namespace R34Downloader.Services
{
    /// <summary>
    /// Saves a single post's media when its tags pass the blacklist and its
    /// format is enabled in the download selection dialog.
    /// </summary>
    internal static class PostMediaSaver
    {
        /// <summary>
        /// Returns true when the media was handled (downloaded or skipped by a download rule).
        /// </summary>
        public static bool TrySave(string path, string id, string mediaUrl, string[] tags, DownloadOptions options)
        {
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(mediaUrl))
            {
                return false;
            }

            if (TagBlacklistService.ContainsBlacklistedTags(tags))
            {
                return false;
            }

            // Some sites add a media fragment (for example "#t=0.001" for videos).
            mediaUrl = mediaUrl.Split('#')[0].Trim();
            var extension = Path.GetExtension(mediaUrl.Split('?')[0]);
            if (string.IsNullOrEmpty(extension))
            {
                return false;
            }

            extension = extension.ToLowerInvariant();

            string folder;
            string type;

            if (extension == ".mp4" || extension == ".webm")
            {
                if (!options.Video)
                {
                    return false;
                }

                folder = "Video";
                type = "Video";
            }
            else if (extension == ".gif")
            {
                if (!options.Gif)
                {
                    return false;
                }

                folder = "Gif";
                type = "Gif";
            }
            else
            {
                if (!options.Images)
                {
                    return false;
                }

                folder = "Images";
                type = "Image";
            }

            DownloadService.Download(mediaUrl, Path.Combine(path, folder, id + extension), id, type);
            return true;
        }
    }
}
