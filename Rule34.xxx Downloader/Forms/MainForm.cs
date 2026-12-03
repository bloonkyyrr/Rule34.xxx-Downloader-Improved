using R34Downloader.Models;
using R34Downloader.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace R34Downloader.Forms
{
    /// <summary>
    /// Main form.
    /// </summary>
    public partial class MainForm : Form
    {
        #region Fields

        private readonly List<string> _completedFolders = new List<string>();

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the MainForm class.
        /// </summary>
        public MainForm()
        {
            InitializeComponent();
        }

        #endregion

        #region Handlers

        private void Form1_Load(object sender, EventArgs e)
        {
            SettingsModel.IsApi = Properties.Settings.Default.IsApi;
            SettingsModel.UserId = Properties.Settings.Default.UserId;
            SettingsModel.ApiKey = Properties.Settings.Default.ApiKey;
            SettingsModel.IsApiGg = Properties.Settings.Default.IsApiGg;
            SettingsModel.GgApiKey = Properties.Settings.Default.GgApiKey;
            SettingsModel.BlacklistedTags = Properties.Settings.Default.BlacklistedTags;
            UpdateProfileSummary();
            SetStatusText("Welcome!");
            SetProgressText(0, 0);
            DownloadControlService.OnRetry = SetStatusText;

            // Hook up download progress event to show percentage
            DownloadService.OnDownloadProgress = (downloadedMB, totalMB) =>
            {
                if (totalMB > 0)
                {
                    double percentage = (downloadedMB / totalMB) * 100;
                    SetStatusText($"{percentage:F1}%");
                }
            };

            if (!string.IsNullOrEmpty(Properties.Settings.Default.Path))
            {
                folderBrowserDialog1.SelectedPath = Properties.Settings.Default.Path;
            }

            if (!CheckForInternetConnection("https://rule34.xxx"))
            {
                if (CheckForInternetConnection("https://google.com"))
                {
                    MessageBox.Show("Rule34.xxx seems to be blocking your connection or is currently down. The application might not work correctly.", "Connection Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else if (MessageBox.Show("You are offline, please check your internet connection", "Failed to connect to Rule34.xxx", MessageBoxButtons.RetryCancel, MessageBoxIcon.Error) == DialogResult.Retry)
                {
                    Form1_Load(sender, e);
                }
                else
                {
                    Close();
                }
            }
        }

        private void button1_Click(object sender, EventArgs e) // Search Button
        {
            try
            {
                SetStatusText("Searching...");
                var request = textBox1.Text.Replace(' ', '+').Replace("*", "%2a");
                if (SettingsModel.IsApi)
                {
                    var countContent = R34ApiService.GetContentCount(request);
                    if (countContent > 0)
                    {
                        SetStatusText("Search completed");
                        if (MessageBox.Show(countContent + " results found. Open in a browser?", "Searching results", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        {
                            Process.Start("https://rule34.xxx/index.php?page=post&s=list&tags=" + request);
                        }
                    }
                    else
                    {
                        SetStatusText("Search completed");
                        MessageBox.Show("Nobody here but us chickens!", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                else // If parsing method
                {
                    var countContent = R34HtmlService.GetSearchCount(request);
                    if (countContent >= 0)
                    {
                        SetStatusText("Search completed");
                        if (MessageBox.Show(countContent + " results found. Open in a browser?", "Searching results", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        {
                            Process.Start("https://rule34.xxx/index.php?page=post&s=list&tags=" + request);
                        }
                    }
                    else
                    {
                        SetStatusText("Search completed");
                        MessageBox.Show("Nobody here but us chickens!", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception exp)
            {
                SetStatusText("Search error");
                MessageBox.Show(exp.Message, "Search error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button2_Click(object sender, EventArgs e) // Download Button
        {
            try
            {
                var request = textBox1.Text.Replace(' ', '+').Replace("*", "%2a");
                var targets = new List<DownloadTarget>();
                var failures = new List<string>();
                CollectDownloadTargets(request, targets, failures);

                if (failures.Count > 0)
                {
                    MessageBox.Show(
                        "Could not read these sites, so they were skipped:" + Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine, failures),
                        "Some sites were skipped",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }

                if (targets.Count == 0)
                {
                    SetStatusText("Search completed");
                    if (failures.Count == 0)
                    {
                        MessageBox.Show("Nobody here but us chickens!", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }

                    return;
                }

                if (folderBrowserDialog1.ShowDialog(this) == DialogResult.Cancel)
                {
                    return;
                }

                var selectedPath = folderBrowserDialog1.SelectedPath;
                Properties.Settings.Default.Path = selectedPath;
                Properties.Settings.Default.Save();

                var downloadingForm = new DownloadingForm(GetSelectionMaximum(targets));
                downloadingForm.ShowDialog(this);

                if (SettingsModel.Limit <= 0)
                {
                    return;
                }

                // Every enabled site downloads at the same time.
                foreach (var target in targets)
                {
                    _ = RunDownloadAsync(target.Download, target.Name, request, selectedPath, DownloadOptions.FromSettings());
                }
            }
            catch (Exception exp)
            {
                SetStatusText("Download error");
                MessageBox.Show(exp.Message, "Download error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Builds the list of sites that are switched on and have results for the tags.
        /// </summary>
        private void CollectDownloadTargets(string request, List<DownloadTarget> targets, List<string> failures)
        {
            SetStatusText("Searching...");

            if (checkBoxSiteXxx.Checked)
            {
                TryCollect(failures, "rule34.xxx", () =>
                {
                    if (SettingsModel.IsApi)
                    {
                        var count = R34ApiService.GetContentCount(request);
                        if (count > 0)
                        {
                            targets.Add(new DownloadTarget("xxx", count, R34ApiService.DownloadContent));
                        }
                    }
                    else
                    {
                        var count = R34HtmlService.GetSearchCount(request);
                        if (count >= 0)
                        {
                            targets.Add(new DownloadTarget("xxx", count, R34HtmlService.DownloadContent));
                        }
                    }
                });
            }

            if (checkBoxSiteGg.Checked)
            {
                TryCollect(failures, "rule34.gg", () =>
                {
                    var count = R34GgService.GetSearchCount(request);
                    if (count < 0)
                    {
                        return;
                    }

                    targets.Add(SettingsModel.IsApiGg
                        ? new DownloadTarget("gg", count, R34GgService.DownloadContentViaApi)
                        : new DownloadTarget("gg", count, R34GgService.DownloadContent));
                });
            }

            if (checkBoxSiteUs.Checked)
            {
                TryCollect(failures, "rule34.us", () =>
                {
                    var count = R34UsService.GetSearchCount(request);
                    if (count >= 0)
                    {
                        targets.Add(new DownloadTarget("us", count, R34UsService.DownloadContent));
                    }
                });
            }

            if (checkBoxSiteWorld.Checked)
            {
                TryCollect(failures, "rule34.world", () =>
                {
                    var count = R34WorldService.GetSearchCount(request);
                    if (count >= 0)
                    {
                        targets.Add(new DownloadTarget("world", count, R34WorldService.DownloadContent));
                    }
                });
            }

            if (checkBoxSiteArchive.Checked)
            {
                TryCollect(failures, "rule34archive.com", () =>
                {
                    var count = R34ArchiveService.GetSearchCount(request);
                    if (count >= 0)
                    {
                        targets.Add(new DownloadTarget("archive", count, R34ArchiveService.DownloadContent));
                    }
                });
            }
        }

        private static void TryCollect(List<string> failures, string site, Action collect)
        {
            try
            {
                collect();
            }
            catch (Exception exp)
            {
                failures.Add(site + ": " + exp.Message);
            }
        }

        /// <summary>
        /// Returns the largest amount the selection dialog may offer, or the unlimited
        /// value when one of the sites does not publish a result total.
        /// </summary>
        private static ushort GetSelectionMaximum(List<DownloadTarget> targets)
        {
            if (targets.Count == 0)
            {
                return 0;
            }

            if (targets.Any(target => target.Count <= 0))
            {
                return ushort.MaxValue;
            }

            var maximum = targets.Max(target => target.Count);
            return maximum > ushort.MaxValue ? ushort.MaxValue : (ushort)maximum;
        }

        private sealed class DownloadTarget
        {
            public DownloadTarget(string name, int count, Action<string, string, ushort, DownloadOptions, IProgress<int>, IProgress<int>> download)
            {
                Name = name;
                Count = count;
                Download = download;
            }

            public string Name { get; private set; }

            public int Count { get; private set; }

            public Action<string, string, ushort, DownloadOptions, IProgress<int>, IProgress<int>> Download { get; private set; }
        }

        private void buttonPauseResume_Click(object sender, EventArgs e)
        {
            if (DownloadControlService.IsPaused)
            {
                DownloadControlService.Resume();
                buttonPauseResume.Text = "Pause";
                SetStatusText("Downloading content...");
            }
            else
            {
                DownloadControlService.Pause();
                buttonPauseResume.Text = "Resume";
                SetStatusText("Download paused");
            }
        }

        private void button3_Click(object sender, EventArgs e) // About Button
        {
            MessageBox.Show("The author has nothing to do with the rule34.xxx\nAuthor: JkJakub1\nVersion: 1.0.5", "About Rule34.xxx Downloader", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void button4_Click(object sender, EventArgs e) // Help Button
        {
            const string searchHelpMessage = "You can use:\n'*' all,\n(' ' or '+') union,\n'-' remove;\n\nFor example:\n > \"rainbow *\" - search for all tags starting with \"rainbow\"\n      rainbow_dash_(mlp)\n      rainbow_fur\n      rainbow_tail\n\n > \"mercy pharah animated\" - posts where there is \"mercy\", \"pharah\" and \"animated\" at the same time\n     \"fallout+elizabeth\"\n\n > \"tomb_raider -dickgirl -zoophilia\" - posts where there is \"tomb_raider\", but no \"dickgirl\" and \"zoophilia\"";
            MessageBox.Show(searchHelpMessage, "Search help", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void buttonSettings_Click(object sender, EventArgs e)
        {
            var settingsForm = new SettingsForm();
            settingsForm.ShowDialog(this);
            UpdateProfileSummary();
        }

        private void UpdateProfileSummary()
        {
            labelModeValue.Text = "xxx: " + (SettingsModel.IsApi ? "API" : "Parser")
                + "  ·  gg: " + (SettingsModel.IsApiGg ? "API" : "Parser")
                + "  ·  us: Parser"
                + "  ·  world: API"
                + "  ·  archive: API";
            labelFileLimitValue.Text = SettingsModel.EnableFileSizeLimit && SettingsModel.MaxFileSizeMB > 0
                ? SettingsModel.MaxFileSizeMB.ToString("0.##") + " MB per file"
                : "No file size cap";

            var blacklistedTags = (SettingsModel.BlacklistedTags ?? string.Empty).Trim();
            labelBlacklistValue.Text = string.IsNullOrEmpty(blacklistedTags)
                ? "No tags excluded"
                : blacklistedTags.Replace(" ", "  ·  ");
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) // Link to rule34.xxx
        {
            Process.Start("https://rule34.xxx");
        }

        private void linkLabel2_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start("https://github.com/JkJakub1/Rule34.xxx-Downloader-working-updated");
        }

        #endregion

        #region Helpers

        private async Task RunDownloadAsync(
            Action<string, string, ushort, DownloadOptions, IProgress<int>, IProgress<int>> downloadAction,
            string siteName,
            string request,
            string selectedPath,
            DownloadOptions options)
        {
            var sessionId = DownloadTracker.Start(siteName, options.Limit);
            if (DownloadTracker.ActiveCount == 1)
            {
                DownloadControlService.BeginDownload();
            }

            SetStatusText("Downloading content...");
            UpdateDownloadUi();

            var progress = new Progress<int>(value =>
            {
                DownloadTracker.Report(sessionId, value);
                UpdateDownloadUi();
            });

            try
            {
                await Task.Factory.StartNew(
                    () => downloadAction(selectedPath, request, options.Limit, options, progress, progress),
                    TaskCreationOptions.LongRunning);
            }
            catch (Exception exp)
            {
                SetStatusText("Download error");
                MessageBox.Show(exp.Message, "Download error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                DownloadTracker.Finish(sessionId);
                _completedFolders.Add(selectedPath);
                UpdateDownloadUi();

                if (!DownloadTracker.AnyActive)
                {
                    buttonPauseResume.Text = "Pause";
                    DownloadControlService.Resume();
                    ShowDownloadCompleted();
                }
                else
                {
                    SetStatusText(siteName + " finished — other downloads still running");
                }
            }
        }

        /// <summary>
        /// Offers to open every folder touched by the downloads that just finished.
        /// </summary>
        private void ShowDownloadCompleted()
        {
            SetStatusText("Download completed");

            var folders = _completedFolders.Distinct().ToArray();
            _completedFolders.Clear();

            if (MessageBox.Show("Download completed! Open the folder(s)?", "Download completed", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                foreach (var folder in folders)
                {
                    Process.Start(folder);
                }
            }
        }

        /// <summary>
        /// Shows combined progress for every download that is currently running.
        /// </summary>
        private void UpdateDownloadUi()
        {
            InvokeOnUiThread(() =>
            {
                var anyActive = DownloadTracker.AnyActive;
                var limitTotal = DownloadTracker.LimitTotal;
                var processedTotal = DownloadTracker.ProcessedTotal;

                button1.Enabled = !anyActive;
                buttonPauseResume.Enabled = anyActive;
                toolStripProgressBar1.Maximum = Math.Max(1, limitTotal);
                toolStripProgressBar1.Value = Math.Min(toolStripProgressBar1.Maximum, processedTotal);
                toolStripStatusLabel2.Text = processedTotal + " / " + limitTotal;

                if (anyActive)
                {
                    toolStripStatusLabel1.Text = "Downloading: " + DownloadTracker.Describe();
                }
            });
        }

        /// <summary>
        /// Updates the status-strip message on the UI thread. Downloads run on a worker
        /// thread, and updating a ToolStrip item from that thread can corrupt its paint state.
        /// </summary>
        private void SetStatusText(string text)
        {
            InvokeOnUiThread(() => toolStripStatusLabel1.Text = text ?? string.Empty);
        }

        private void SetProgressText(int current, int total)
        {
            InvokeOnUiThread(() => toolStripStatusLabel2.Text = current + " / " + total);
        }

        private void InvokeOnUiThread(Action update)
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
            {
                return;
            }

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(update);
                }
                catch (InvalidOperationException)
                {
                    // The form was closed between the checks above and BeginInvoke.
                }

                return;
            }

            update();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            // The callback is static and can otherwise retain this disposed form after close.
            DownloadService.OnDownloadProgress = null;
            DownloadControlService.OnRetry = null;
            base.OnFormClosed(e);
        }

        private static bool CheckForInternetConnection(string address)
        {
            try
            {
                var handler = new HttpClientHandler
                {
                    UseCookies = true,
                    CookieContainer = new CookieContainer(),
                    AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
                };

                handler.CookieContainer.Add(new Cookie("gdpr", "1", "/", ".rule34.xxx"));
                handler.CookieContainer.Add(new Cookie("gdpr-consent", "1", "/", ".rule34.xxx"));

                using (var client = new HttpClient(handler))
                {
                    client.Timeout = TimeSpan.FromSeconds(10);
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/141.0.0.0 Safari/537.36");
                    client.DefaultRequestHeaders.Referrer = new Uri("https://rule34.xxx/");
                    client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8");

                    var responseTask = client.GetAsync(address);
                    var response = responseTask.GetAwaiter().GetResult();

                    // If we got any response (even 403 Forbidden), it means we are NOT offline.
                    return true;
                }
            }
            catch (Exception)
            {
                // Only return false if there is a real connection error (DNS, Timeout, etc.)
                return false;
            }
        }

        #endregion
    }
}
