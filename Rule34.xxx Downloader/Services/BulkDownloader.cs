using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace R34Downloader.Services
{
    /// <summary>
    /// Runs the per-post work of one download on several connections at once.
    /// </summary>
    internal static class BulkDownloader
    {
        #region Methods

        /// <summary>
        /// Processes every item with up to <paramref name="parallelism"/> workers at the same time.
        /// A failing item is reported and skipped so one bad post cannot abort a bulk download.
        /// </summary>
        public static void ForEach<T>(IList<T> items, int parallelism, Action<T> work, Action<int> reportProgress)
        {
            if (items.Count == 0)
            {
                return;
            }

            var completed = 0;
            var options = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, parallelism) };

            Parallel.ForEach(
                items,
                options,
                item =>
                {
                    DownloadControlService.WaitIfPaused();

                    try
                    {
                        work(item);
                    }
                    catch (Exception exp)
                    {
                        DownloadControlService.ReportRetry("Skipped a post: " + exp.Message);
                    }

                    var done = Interlocked.Increment(ref completed);
                    if (reportProgress != null)
                    {
                        reportProgress(done);
                    }
                });
        }

        #endregion
    }
}
