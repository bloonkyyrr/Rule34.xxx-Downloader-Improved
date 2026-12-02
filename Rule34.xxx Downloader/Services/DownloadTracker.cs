using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace R34Downloader.Services
{
    /// <summary>
    /// Tracks every download running at the same time so the status bar can show
    /// combined progress while several sites download in parallel.
    /// </summary>
    public static class DownloadTracker
    {
        #region Fields

        private static readonly object Sync = new object();
        private static readonly Dictionary<string, Session> Sessions = new Dictionary<string, Session>();
        private static int _nextId;

        #endregion

        #region Methods

        /// <summary>
        /// Registers a running download and returns its tracking key.
        /// </summary>
        public static string Start(string site, int limit)
        {
            lock (Sync)
            {
                var key = site + "#" + Interlocked.Increment(ref _nextId);
                Sessions[key] = new Session { Site = site, Limit = limit };
                return key;
            }
        }

        /// <summary>
        /// Updates the amount of processed posts for a running download.
        /// </summary>
        public static void Report(string key, int processed)
        {
            lock (Sync)
            {
                Session session;
                if (Sessions.TryGetValue(key, out session))
                {
                    session.Processed = processed;
                }
            }
        }

        /// <summary>
        /// Removes a finished download.
        /// </summary>
        public static void Finish(string key)
        {
            lock (Sync)
            {
                Sessions.Remove(key);
            }
        }

        public static int ActiveCount
        {
            get { lock (Sync) { return Sessions.Count; } }
        }

        public static bool AnyActive
        {
            get { lock (Sync) { return Sessions.Count > 0; } }
        }

        public static int ProcessedTotal
        {
            get { lock (Sync) { return Sessions.Values.Sum(session => session.Processed); } }
        }

        public static int LimitTotal
        {
            get
            {
                lock (Sync)
                {
                    return Sessions.Values.Sum(session => Math.Max(session.Limit, session.Processed));
                }
            }
        }

        /// <summary>
        /// Short per-site progress line, for example "xxx 12/100 · gg 3/44".
        /// </summary>
        public static string Describe()
        {
            lock (Sync)
            {
                if (Sessions.Count == 0)
                {
                    return string.Empty;
                }

                return string.Join(
                    "  ·  ",
                    Sessions.Values
                        .OrderBy(session => session.Site, StringComparer.OrdinalIgnoreCase)
                        .Select(session => session.Site + " " + session.Processed + "/" + session.Limit));
            }
        }

        private sealed class Session
        {
            public string Site;
            public int Processed;
            public int Limit;
        }

        #endregion
    }
}
