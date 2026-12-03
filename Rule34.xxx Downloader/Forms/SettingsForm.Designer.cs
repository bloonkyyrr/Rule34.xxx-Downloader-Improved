namespace R34Downloader.Forms
{
    partial class SettingsForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SettingsForm));
            this.radioButton2 = new System.Windows.Forms.RadioButton();
            this.radioButton1 = new System.Windows.Forms.RadioButton();
            this.button1 = UiTheme.CreateButton("Save settings", true);
            this.buttonLogs = UiTheme.CreateButton("View download logs");
            this.textBox2 = new System.Windows.Forms.TextBox();
            this.label2 = UiTheme.CreateLabel("API KEY (RULE34.XXX)", 8F, true, UiTheme.Muted);
            this.textBox1 = new System.Windows.Forms.TextBox();
            this.label1 = UiTheme.CreateLabel("USER ID", 8F, true, UiTheme.Muted);
            this.numericUpDownFileSizeMB = new System.Windows.Forms.NumericUpDown();
            this.numericUpDownParallel = new System.Windows.Forms.NumericUpDown();
            this.checkBoxFileSizeLimit = new System.Windows.Forms.CheckBox();
            this.labelFileSizeMB = UiTheme.CreateLabel("MB", 8F, false, UiTheme.Muted);
            this.labelBlacklistedTags = UiTheme.CreateLabel("Space-separated tags to skip", 8F, false, UiTheme.Muted);
            this.textBoxBlacklistedTags = new System.Windows.Forms.TextBox();
            this.radioButtonGgApi = new System.Windows.Forms.RadioButton();
            this.radioButtonGgParser = new System.Windows.Forms.RadioButton();
            this.textBoxGgApiKey = new System.Windows.Forms.TextBox();
            this.labelGgApiKey = UiTheme.CreateLabel("RULE34.GG API KEY", 8F, true, UiTheme.Muted);

            var root = new System.Windows.Forms.TableLayoutPanel();
            var header = new System.Windows.Forms.Panel();
            var title = UiTheme.CreateLabel("Settings", 16F, true);
            var subtitle = UiTheme.CreateLabel("Tune how posts are found and which files are saved.", 8.5F, false, UiTheme.Muted);
            var scrollHost = new System.Windows.Forms.Panel();
            var content = new System.Windows.Forms.TableLayoutPanel();
            var leftColumn = new System.Windows.Forms.TableLayoutPanel();
            var rightColumn = new System.Windows.Forms.TableLayoutPanel();

            var sourceCard = CreateCardLayout(3);
            var sourceTitle = UiTheme.CreateLabel("SEARCH SOURCE", 8F, true, UiTheme.Muted);
            var sourceHint = UiTheme.CreateLabel("Choose how the app retrieves post details.", 8F, false, UiTheme.Muted);
            var sourceChoices = CreateChoicesLayout();

            var ggCard = CreateCardLayout(5);
            var ggTitle = UiTheme.CreateLabel("RULE34.GG SOURCE", 8F, true, UiTheme.Muted);
            var ggHint = UiTheme.CreateLabel("API mode uses api.rule34.gg with your key. rule34.us has no API (parser only).", 8F, false, UiTheme.Muted);
            var ggChoices = CreateChoicesLayout();

            var authCard = CreateCardLayout(6);
            var authTitle = UiTheme.CreateLabel("API AUTHENTICATION", 8F, true, UiTheme.Muted);
            var authHint = UiTheme.CreateLabel("rule34.xxx credentials.", 8F, false, UiTheme.Muted);

            var blacklistCard = CreateCardLayout(3);
            var blacklistTitle = UiTheme.CreateLabel("TAG BLACKLIST", 8F, true, UiTheme.Muted);

            var sizeCard = CreateCardLayout(3);
            var sizeTitle = UiTheme.CreateLabel("FILE SIZE LIMIT", 8F, true, UiTheme.Muted);
            var sizeHint = UiTheme.CreateLabel("Skip files larger than the limit.", 8F, false, UiTheme.Muted);
            var sizeControls = new System.Windows.Forms.FlowLayoutPanel();

            var speedCard = CreateCardLayout(3);
            var speedTitle = UiTheme.CreateLabel("DOWNLOAD SPEED", 8F, true, UiTheme.Muted);
            var speedHint = UiTheme.CreateLabel("Posts fetched and saved at the same time.", 8F, false, UiTheme.Muted);
            var speedControls = new System.Windows.Forms.FlowLayoutPanel();

            var footer = new System.Windows.Forms.TableLayoutPanel();

            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownFileSizeMB)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownParallel)).BeginInit();
            this.SuspendLayout();

            root.BackColor = UiTheme.Canvas;
            root.Dock = System.Windows.Forms.DockStyle.Fill;
            root.Padding = new System.Windows.Forms.Padding(10);
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 48F));
            root.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            root.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 42F));

            header.BackColor = UiTheme.Canvas;
            header.Dock = System.Windows.Forms.DockStyle.Fill;
            header.Margin = new System.Windows.Forms.Padding(0);
            title.Location = new System.Drawing.Point(0, 0);
            subtitle.Location = new System.Drawing.Point(1, 24);
            header.Controls.Add(title);
            header.Controls.Add(subtitle);

            scrollHost.BackColor = UiTheme.Canvas;
            scrollHost.Dock = System.Windows.Forms.DockStyle.Fill;
            scrollHost.Margin = new System.Windows.Forms.Padding(0);
            scrollHost.AutoScroll = true;

            content.BackColor = UiTheme.Canvas;
            content.Dock = System.Windows.Forms.DockStyle.Top;
            content.AutoSize = true;
            content.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            content.Margin = new System.Windows.Forms.Padding(0);
            content.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            content.ColumnCount = 2;
            content.RowCount = 1;
            content.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            content.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            content.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

            leftColumn.BackColor = UiTheme.Canvas;
            leftColumn.Dock = System.Windows.Forms.DockStyle.Top;
            leftColumn.AutoSize = true;
            leftColumn.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            leftColumn.Margin = new System.Windows.Forms.Padding(0);
            leftColumn.ColumnCount = 1;
            leftColumn.RowCount = 3;
            leftColumn.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            leftColumn.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            leftColumn.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            leftColumn.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

            rightColumn.BackColor = UiTheme.Canvas;
            rightColumn.Dock = System.Windows.Forms.DockStyle.Top;
            rightColumn.AutoSize = true;
            rightColumn.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            rightColumn.Margin = new System.Windows.Forms.Padding(0);
            rightColumn.ColumnCount = 1;
            rightColumn.RowCount = 3;
            rightColumn.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            rightColumn.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            rightColumn.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            rightColumn.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

            // Search source card
            sourceCard.Margin = new System.Windows.Forms.Padding(0, 0, 4, 6);
            sourceTitle.AutoSize = false;
            sourceTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            sourceTitle.Height = 18;
            sourceHint.AutoSize = false;
            sourceHint.Dock = System.Windows.Forms.DockStyle.Fill;
            sourceHint.Height = 18;
            this.radioButton1.Text = "Official API (recommended)";
            this.radioButton1.Checked = true;
            this.radioButton2.Text = "HTML parser (fallback)";
            StyleChoice(this.radioButton1);
            StyleChoice(this.radioButton2);
            this.radioButton1.CheckedChanged += new System.EventHandler(this.radioButton_CheckedChanged);
            this.radioButton2.CheckedChanged += new System.EventHandler(this.radioButton_CheckedChanged);
            sourceChoices.Controls.Add(this.radioButton1);
            sourceChoices.Controls.Add(this.radioButton2);
            sourceCard.Controls.Add(sourceTitle, 0, 0);
            sourceCard.Controls.Add(sourceHint, 0, 1);
            sourceCard.Controls.Add(sourceChoices, 0, 2);

            // rule34.gg source card
            ggCard.Margin = new System.Windows.Forms.Padding(0, 0, 4, 6);
            ggTitle.AutoSize = false;
            ggTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            ggTitle.Height = 18;
            ggHint.AutoSize = false;
            ggHint.Dock = System.Windows.Forms.DockStyle.Fill;
            ggHint.Height = 30;
            this.radioButtonGgApi.Text = "API (X-API-Key)";
            this.radioButtonGgParser.Text = "HTML parser";
            StyleChoice(this.radioButtonGgApi);
            StyleChoice(this.radioButtonGgParser);
            this.radioButtonGgApi.CheckedChanged += new System.EventHandler(this.radioButtonGg_CheckedChanged);
            this.radioButtonGgParser.CheckedChanged += new System.EventHandler(this.radioButtonGg_CheckedChanged);
            ggChoices.Controls.Add(this.radioButtonGgApi);
            ggChoices.Controls.Add(this.radioButtonGgParser);
            this.labelGgApiKey.AutoSize = false;
            this.labelGgApiKey.Dock = System.Windows.Forms.DockStyle.Fill;
            this.labelGgApiKey.Height = 16;
            this.textBoxGgApiKey.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBoxGgApiKey.UseSystemPasswordChar = true;
            StyleInput(this.textBoxGgApiKey);
            this.textBoxGgApiKey.TextChanged += new System.EventHandler(this.textBoxGgApiKey_TextChanged);
            ggCard.Controls.Add(ggTitle, 0, 0);
            ggCard.Controls.Add(ggHint, 0, 1);
            ggCard.Controls.Add(ggChoices, 0, 2);
            ggCard.Controls.Add(this.labelGgApiKey, 0, 3);
            ggCard.Controls.Add(this.textBoxGgApiKey, 0, 4);

            // rule34.xxx credentials card
            authCard.Margin = new System.Windows.Forms.Padding(0, 0, 4, 6);
            authTitle.AutoSize = false;
            authTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            authTitle.Height = 18;
            authHint.AutoSize = false;
            authHint.Dock = System.Windows.Forms.DockStyle.Fill;
            authHint.Height = 18;
            this.label1.AutoSize = false;
            this.label1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label1.Height = 16;
            this.label2.AutoSize = false;
            this.label2.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label2.Height = 16;
            this.textBox1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox2.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox2.UseSystemPasswordChar = true;
            StyleInput(this.textBox1);
            StyleInput(this.textBox2);
            this.textBox1.TextChanged += new System.EventHandler(this.textBox1_TextChanged);
            this.textBox2.TextChanged += new System.EventHandler(this.textBox2_TextChanged);
            authCard.Controls.Add(authTitle, 0, 0);
            authCard.Controls.Add(authHint, 0, 1);
            authCard.Controls.Add(this.label1, 0, 2);
            authCard.Controls.Add(this.textBox1, 0, 3);
            authCard.Controls.Add(this.label2, 0, 4);
            authCard.Controls.Add(this.textBox2, 0, 5);

            leftColumn.Controls.Add(sourceCard, 0, 0);
            leftColumn.Controls.Add(ggCard, 0, 1);
            leftColumn.Controls.Add(authCard, 0, 2);

            // Tag blacklist card
            blacklistCard.Margin = new System.Windows.Forms.Padding(4, 0, 0, 6);
            blacklistTitle.AutoSize = false;
            blacklistTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            blacklistTitle.Height = 18;
            this.labelBlacklistedTags.AutoSize = false;
            this.labelBlacklistedTags.Dock = System.Windows.Forms.DockStyle.Fill;
            this.labelBlacklistedTags.Height = 18;
            this.textBoxBlacklistedTags.Dock = System.Windows.Forms.DockStyle.Top;
            this.textBoxBlacklistedTags.Height = 76;
            this.textBoxBlacklistedTags.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            StyleInput(this.textBoxBlacklistedTags, true);
            this.textBoxBlacklistedTags.TextChanged += new System.EventHandler(this.textBoxBlacklistedTags_TextChanged);
            blacklistCard.Controls.Add(blacklistTitle, 0, 0);
            blacklistCard.Controls.Add(this.labelBlacklistedTags, 0, 1);
            blacklistCard.Controls.Add(this.textBoxBlacklistedTags, 0, 2);

            // File size card
            sizeCard.Margin = new System.Windows.Forms.Padding(4, 0, 0, 6);
            sizeTitle.AutoSize = false;
            sizeTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            sizeTitle.Height = 18;
            sizeHint.AutoSize = false;
            sizeHint.Dock = System.Windows.Forms.DockStyle.Fill;
            sizeHint.Height = 18;
            sizeControls.BackColor = UiTheme.Surface;
            sizeControls.Dock = System.Windows.Forms.DockStyle.Top;
            sizeControls.AutoSize = true;
            sizeControls.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            sizeControls.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight;
            sizeControls.WrapContents = false;
            sizeControls.Margin = new System.Windows.Forms.Padding(0);
            this.checkBoxFileSizeLimit.Text = "Enable limit";
            this.checkBoxFileSizeLimit.CheckedChanged += new System.EventHandler(this.checkBoxFileSizeLimit_CheckedChanged);
            UiTheme.StyleCheckBox(this.checkBoxFileSizeLimit);
            this.checkBoxFileSizeLimit.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.checkBoxFileSizeLimit.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.numericUpDownFileSizeMB.DecimalPlaces = 2;
            this.numericUpDownFileSizeMB.Minimum = 0;
            this.numericUpDownFileSizeMB.Maximum = 100000;
            this.numericUpDownFileSizeMB.Value = 50;
            this.numericUpDownFileSizeMB.Enabled = false;
            this.numericUpDownFileSizeMB.Size = new System.Drawing.Size(96, 22);
            this.numericUpDownFileSizeMB.BackColor = UiTheme.Raised;
            this.numericUpDownFileSizeMB.ForeColor = UiTheme.Text;
            this.numericUpDownFileSizeMB.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.numericUpDownFileSizeMB.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.numericUpDownFileSizeMB.Margin = new System.Windows.Forms.Padding(0, 4, 6, 0);
            this.numericUpDownFileSizeMB.ValueChanged += new System.EventHandler(this.numericUpDownFileSizeMB_ValueChanged);
            this.labelFileSizeMB.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            sizeControls.Controls.Add(this.checkBoxFileSizeLimit);
            sizeControls.Controls.Add(this.numericUpDownFileSizeMB);
            sizeControls.Controls.Add(this.labelFileSizeMB);
            sizeCard.Controls.Add(sizeTitle, 0, 0);
            sizeCard.Controls.Add(sizeHint, 0, 1);
            sizeCard.Controls.Add(sizeControls, 0, 2);

            // Download speed card
            speedCard.Margin = new System.Windows.Forms.Padding(4, 0, 0, 6);
            speedTitle.AutoSize = false;
            speedTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            speedTitle.Height = 18;
            speedHint.AutoSize = false;
            speedHint.Dock = System.Windows.Forms.DockStyle.Fill;
            speedHint.Height = 18;
            speedControls.BackColor = UiTheme.Surface;
            speedControls.Dock = System.Windows.Forms.DockStyle.Top;
            speedControls.AutoSize = true;
            speedControls.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            speedControls.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight;
            speedControls.WrapContents = false;
            speedControls.Margin = new System.Windows.Forms.Padding(0);
            this.numericUpDownParallel.Minimum = 1;
            this.numericUpDownParallel.Maximum = 8;
            this.numericUpDownParallel.Value = 4;
            this.numericUpDownParallel.Size = new System.Drawing.Size(56, 22);
            this.numericUpDownParallel.BackColor = UiTheme.Raised;
            this.numericUpDownParallel.ForeColor = UiTheme.Text;
            this.numericUpDownParallel.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.numericUpDownParallel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.numericUpDownParallel.Margin = new System.Windows.Forms.Padding(0, 4, 6, 0);
            this.numericUpDownParallel.ValueChanged += new System.EventHandler(this.numericUpDownParallel_ValueChanged);
            speedControls.Controls.Add(this.numericUpDownParallel);
            speedControls.Controls.Add(UiTheme.CreateLabel("posts at once", 8F, false, UiTheme.Muted));
            speedCard.Controls.Add(speedTitle, 0, 0);
            speedCard.Controls.Add(speedHint, 0, 1);
            speedCard.Controls.Add(speedControls, 0, 2);

            rightColumn.Controls.Add(blacklistCard, 0, 0);
            rightColumn.Controls.Add(sizeCard, 0, 1);
            rightColumn.Controls.Add(speedCard, 0, 2);

            content.Controls.Add(leftColumn, 0, 0);
            content.Controls.Add(rightColumn, 1, 0);
            scrollHost.Controls.Add(content);
            root.Controls.Add(header, 0, 0);
            root.Controls.Add(scrollHost, 0, 1);
            root.Controls.Add(footer, 0, 2);

            footer.BackColor = UiTheme.Canvas;
            footer.Dock = System.Windows.Forms.DockStyle.Fill;
            footer.Margin = new System.Windows.Forms.Padding(0);
            footer.ColumnCount = 2;
            footer.RowCount = 1;
            footer.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            footer.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 140F));
            this.buttonLogs.Size = new System.Drawing.Size(140, 32);
            this.buttonLogs.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.buttonLogs.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.buttonLogs.Click += new System.EventHandler(this.buttonLogs_Click);
            this.button1.Size = new System.Drawing.Size(132, 32);
            this.button1.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.button1.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.button1.Click += new System.EventHandler(this.button1_Click);
            footer.Controls.Add(this.buttonLogs, 0, 0);
            footer.Controls.Add(this.button1, 1, 0);

            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = UiTheme.Canvas;
            this.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.ClientSize = new System.Drawing.Size(760, 560);
            this.MinimumSize = new System.Drawing.Size(640, 460);
            this.Controls.Add(root);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.Sizable;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = true;
            this.Name = "SettingsForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Settings";
            this.Load += new System.EventHandler(this.SettingsForm_Load);
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownFileSizeMB)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownParallel)).EndInit();
            this.ResumeLayout(false);
        }

        /// <summary>
        /// Creates a compact, self-sizing card container.
        /// </summary>
        private static System.Windows.Forms.TableLayoutPanel CreateCardLayout(int rowCount)
        {
            var card = new System.Windows.Forms.TableLayoutPanel
            {
                BackColor = UiTheme.Surface,
                Dock = System.Windows.Forms.DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = rowCount,
                Padding = new System.Windows.Forms.Padding(10),
                Margin = new System.Windows.Forms.Padding(0)
            };

            card.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));

            for (var i = 0; i < rowCount; i++)
            {
                card.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            }

            return card;
        }

        /// <summary>
        /// Creates a vertical flow for radio choices.
        /// </summary>
        private static System.Windows.Forms.FlowLayoutPanel CreateChoicesLayout()
        {
            var choices = new System.Windows.Forms.FlowLayoutPanel
            {
                BackColor = UiTheme.Surface,
                Dock = System.Windows.Forms.DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink,
                FlowDirection = System.Windows.Forms.FlowDirection.TopDown,
                WrapContents = false,
                Margin = new System.Windows.Forms.Padding(0)
            };

            return choices;
        }

        private static void StyleChoice(System.Windows.Forms.RadioButton radioButton)
        {
            UiTheme.StyleRadioButton(radioButton);
            radioButton.Font = new System.Drawing.Font("Segoe UI", 8F);
            radioButton.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
        }

        private static void StyleInput(System.Windows.Forms.TextBox textBox, bool multiline = false)
        {
            UiTheme.StyleInput(textBox, multiline);
            textBox.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            textBox.Margin = new System.Windows.Forms.Padding(0, 2, 0, 3);
        }

        #endregion

        private System.Windows.Forms.RadioButton radioButton2;
        private System.Windows.Forms.RadioButton radioButton1;
        private System.Windows.Forms.Button button1;
        private System.Windows.Forms.Button buttonLogs;
        private System.Windows.Forms.TextBox textBox2;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TextBox textBox1;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.RadioButton radioButtonGgApi;
        private System.Windows.Forms.RadioButton radioButtonGgParser;
        private System.Windows.Forms.TextBox textBoxGgApiKey;
        private System.Windows.Forms.Label labelGgApiKey;
        private System.Windows.Forms.NumericUpDown numericUpDownFileSizeMB;
        private System.Windows.Forms.NumericUpDown numericUpDownParallel;
        private System.Windows.Forms.CheckBox checkBoxFileSizeLimit;
        private System.Windows.Forms.Label labelFileSizeMB;
        private System.Windows.Forms.Label labelBlacklistedTags;
        private System.Windows.Forms.TextBox textBoxBlacklistedTags;
    }
}
