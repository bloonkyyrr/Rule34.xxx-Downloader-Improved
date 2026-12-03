using R34Downloader.Models;
using System;
using System.Windows.Forms;

namespace R34Downloader.Forms
{
    /// <summary>
    /// Settings form.
    /// </summary>
    public partial class SettingsForm : Form
    {
        #region Constructors

        /// <summary>
        /// Initializes a new instance of the SettingsForm class.
        /// </summary>
        public SettingsForm()
        {
            InitializeComponent();
        }

        #endregion

        #region Handlers

        private void SettingsForm_Load(object sender, EventArgs e)
        {
            if (SettingsModel.IsApi)
            {
                radioButton1.Checked = true;
            }
            else
            {
                radioButton2.Checked = true;
            }

            if (SettingsModel.IsApiGg)
            {
                radioButtonGgApi.Checked = true;
            }
            else
            {
                radioButtonGgParser.Checked = true;
            }

            textBox1.Text = SettingsModel.UserId;
            textBox2.Text = SettingsModel.ApiKey;
            textBoxGgApiKey.Text = SettingsModel.GgApiKey;
            textBoxBlacklistedTags.Text = SettingsModel.BlacklistedTags ?? string.Empty;
            checkBoxFileSizeLimit.Checked = SettingsModel.EnableFileSizeLimit;
            numericUpDownFileSizeMB.Value = (decimal)SettingsModel.MaxFileSizeMB;
            numericUpDownFileSizeMB.Enabled = SettingsModel.EnableFileSizeLimit;
            numericUpDownParallel.Value = Math.Max(numericUpDownParallel.Minimum, Math.Min(SettingsModel.ParallelDownloads, numericUpDownParallel.Maximum));
        }

        private void radioButton_CheckedChanged(object sender, EventArgs e)
        {
            if (((RadioButton)sender).Checked)
            {
                SettingsModel.IsApi = radioButton1.Checked;
            }
        }

        private void radioButtonGg_CheckedChanged(object sender, EventArgs e)
        {
            if (((RadioButton)sender).Checked)
            {
                SettingsModel.IsApiGg = radioButtonGgApi.Checked;
            }
        }

        private void textBoxGgApiKey_TextChanged(object sender, EventArgs e)
        {
            SettingsModel.GgApiKey = textBoxGgApiKey.Text;
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            SettingsModel.UserId = textBox1.Text;
        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {
            SettingsModel.ApiKey = textBox2.Text;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.IsApi = SettingsModel.IsApi;
            Properties.Settings.Default.UserId = SettingsModel.UserId;
            Properties.Settings.Default.ApiKey = SettingsModel.ApiKey;
            Properties.Settings.Default.IsApiGg = SettingsModel.IsApiGg;
            Properties.Settings.Default.GgApiKey = SettingsModel.GgApiKey;
            Properties.Settings.Default.BlacklistedTags = SettingsModel.BlacklistedTags ?? string.Empty;
            Properties.Settings.Default.Save();
            Close();
        }

        private void textBoxBlacklistedTags_TextChanged(object sender, EventArgs e)
        {
            SettingsModel.BlacklistedTags = textBoxBlacklistedTags.Text;
        }

        private void checkBoxFileSizeLimit_CheckedChanged(object sender, EventArgs e)
        {
            SettingsModel.EnableFileSizeLimit = checkBoxFileSizeLimit.Checked;
            numericUpDownFileSizeMB.Enabled = SettingsModel.EnableFileSizeLimit;
        }

        private void numericUpDownFileSizeMB_ValueChanged(object sender, EventArgs e)
        {
            SettingsModel.MaxFileSizeMB = (double)numericUpDownFileSizeMB.Value;
        }

        private void numericUpDownParallel_ValueChanged(object sender, EventArgs e)
        {
            SettingsModel.ParallelDownloads = (int)numericUpDownParallel.Value;
        }

        private void buttonLogs_Click(object sender, EventArgs e)
        {
            LogsForm logsForm = new LogsForm();
            logsForm.Show(this);
        }

        #endregion
    }
}
