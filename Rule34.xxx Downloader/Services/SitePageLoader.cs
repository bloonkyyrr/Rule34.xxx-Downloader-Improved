using HtmlAgilityPack;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;

namespace R34Downloader.Services
{
    /// <summary>
    /// Shared page and JSON loading for the additional supported sites.
    /// </summary>
    internal static class SitePageLoader
    {
        #region Fields

        private const string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/141.0.0.0 Safari/537.36";

        private static readonly HttpClient JsonClient;

        #endregion

        #region Constructors

        static SitePageLoader()
        {
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };

            JsonClient = new HttpClient(handler);
            JsonClient.Timeout = TimeSpan.FromSeconds(60);
            JsonClient.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
            JsonClient.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        }

        #endregion

        #region Methods

        /// <summary>
        /// Loads an HTML page, retrying transient network failures.
        /// </summary>
        public static HtmlDocument Load(string url, string referer)
        {
            var htmlWeb = new HtmlWeb
            {
                PreRequest = request =>
                {
                    if (request != null)
                    {
                        request.UserAgent = UserAgent;
                        request.Referer = referer;
                        request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                    }

                    return true;
                }
            };

            for (var attempt = 1; ; attempt++)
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

                    DownloadControlService.ReportRetry("Temporary page issue; retrying...");
                    Delay(GetRetryDelay(ex, attempt));
                }
            }
        }

        /// <summary>
        /// Downloads a JSON document, sending the optional API key as an X-API-Key header.
        /// </summary>
        public static string GetJson(string url, string apiKey)
        {
            for (var attempt = 1; ; attempt++)
            {
                DownloadControlService.WaitIfPaused();

                try
                {
                    using (var request = new HttpRequestMessage(HttpMethod.Get, url))
                    {
                        if (!string.IsNullOrEmpty(apiKey))
                        {
                            request.Headers.TryAddWithoutValidation("X-API-Key", apiKey);
                        }

                        using (var response = JsonClient.SendAsync(request).GetAwaiter().GetResult())
                        {
                            var statusCode = (int)response.StatusCode;
                            if (statusCode == 408 || statusCode == 429 || statusCode >= 500)
                            {
                                DownloadControlService.ReportRetry("Temporary API issue; retrying...");
                                var retryDelay = statusCode == 429 ? GetRetryDelay(response, attempt) : GetBackoff(attempt);
                                Delay(retryDelay);
                                continue;
                            }

                            response.EnsureSuccessStatusCode();
                            return response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (!IsTransientNetworkException(ex))
                    {
                        throw;
                    }

                    DownloadControlService.ReportRetry("Temporary API issue; retrying...");
                    Delay(GetBackoff(attempt));
                }
            }
        }

        /// <summary>
        /// Posts a JSON document and returns the response body, retrying transient failures.
        /// </summary>
        public static string PostJson(string url, string body)
        {
            for (var attempt = 1; ; attempt++)
            {
                DownloadControlService.WaitIfPaused();

                try
                {
                    using (var request = new HttpRequestMessage(HttpMethod.Post, url))
                    {
                        request.Content = new StringContent(body ?? string.Empty, System.Text.Encoding.UTF8, "application/json");

                        using (var response = JsonClient.SendAsync(request).GetAwaiter().GetResult())
                        {
                            var statusCode = (int)response.StatusCode;
                            if (statusCode == 408 || statusCode == 429 || statusCode >= 500)
                            {
                                DownloadControlService.ReportRetry("Temporary API issue; retrying...");
                                var retryDelay = statusCode == 429 ? GetRetryDelay(response, attempt) : GetBackoff(attempt);
                                Delay(retryDelay);
                                continue;
                            }

                            response.EnsureSuccessStatusCode();
                            return response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (!IsTransientNetworkException(ex))
                    {
                        throw;
                    }

                    DownloadControlService.ReportRetry("Temporary API issue; retrying...");
                    Delay(GetBackoff(attempt));
                }
            }
        }

        /// <summary>
        /// Pause-aware delay used to pace requests between posts.
        /// </summary>
        public static void Delay(int milliseconds)
        {
            var elapsed = 0;
            while (elapsed < milliseconds)
            {
                DownloadControlService.WaitIfPaused();
                var step = Math.Min(100, milliseconds - elapsed);
                Thread.Sleep(step);
                elapsed += step;
            }
        }

        private static int GetRetryDelay(HttpResponseMessage response, int attempt)
        {
            var retryAfter = response.Headers.RetryAfter;
            if (retryAfter?.Delta != null)
            {
                return (int)Math.Min(retryAfter.Delta.Value.TotalMilliseconds, int.MaxValue);
            }

            if (retryAfter?.Date != null)
            {
                return (int)Math.Max(0, Math.Min((retryAfter.Date.Value - DateTimeOffset.UtcNow).TotalMilliseconds, int.MaxValue));
            }

            return GetBackoff(attempt);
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
                }
            }

            return GetBackoff(attempt);
        }

        private static int GetBackoff(int attempt)
        {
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

                if (current is HttpRequestException ||
                    current is System.Threading.Tasks.TaskCanceledException ||
                    current is IOException ||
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
