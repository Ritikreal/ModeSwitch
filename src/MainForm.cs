using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace ModeSwitch {
    public class MainForm : Form {
        private ProfileCard cardEveryday;
        private ProfileCard cardGaming;
        private ProfileCard cardDevelopment;
        private Label lblStatus;
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private bool isSwitching = false;
        private bool minimizeToTray = true;

        private static readonly Color Canvas = Color.FromArgb(14, 15, 17);
        private static readonly Color Surface = Color.FromArgb(21, 23, 26);
        private static readonly Color Muted = Color.FromArgb(145, 151, 160);
        private static readonly Color Primary = Color.FromArgb(245, 247, 249);
        private static readonly Color Accent = Color.FromArgb(52, 211, 153);

        public MainForm() {
            InitializeComponent();
            SetupTray();
            RefreshProfileState();
        }

        private void InitializeComponent() {
            Text = "ModeSwitch";
            Size = new Size(960, 620);
            MinimumSize = new Size(780, 540);
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Canvas;
            ForeColor = Primary;
            Font = new Font("Segoe UI", 10f, FontStyle.Regular);
            ShowInTaskbar = true;

            string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"assets\everyday.ico");
            if (File.Exists(iconPath)) {
                try { Icon = new Icon(iconPath); } catch { }
            }

            TableLayoutPanel root = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                BackColor = Canvas,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(26, 22, 26, 18)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 104f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));

            Panel header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            Label eyebrow = new Label {
                Text = "MODESWITCH  /  WORKSPACE",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Accent,
                AutoSize = true,
                Location = new Point(2, 0)
            };
            Label title = new Label {
                Text = "Choose your workspace",
                Font = new Font("Segoe UI", 21f, FontStyle.Bold),
                ForeColor = Primary,
                AutoSize = true,
                Location = new Point(0, 23)
            };
            Label subtitle = new Label {
                Text = "Switch your PC setup to match what you're doing.",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                ForeColor = Muted,
                AutoSize = true,
                Location = new Point(2, 61)
            };
            Button settings = new Button {
                Text = "⚙",
                Font = new Font("Segoe UI Symbol", 15f, FontStyle.Regular),
                Size = new Size(42, 42),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(header.Width - 44, 16),
                FlatStyle = FlatStyle.Flat,
                BackColor = Surface,
                ForeColor = Color.FromArgb(190, 196, 204),
                Cursor = Cursors.Hand
            };
            settings.FlatAppearance.BorderColor = Color.FromArgb(43, 47, 53);
            settings.FlatAppearance.BorderSize = 1;
            settings.FlatAppearance.MouseOverBackColor = Color.FromArgb(34, 39, 43);
            settings.Click += (s, e) => {
                using (SettingsForm sf = new SettingsForm()) { sf.ShowDialog(this); }
            };
            header.Controls.Add(eyebrow);
            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            header.Controls.Add(settings);
            header.Resize += (s, e) => settings.Left = header.ClientSize.Width - settings.Width;

            TableLayoutPanel cards = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                BackColor = Canvas,
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(0, 8, 0, 8),
                GrowStyle = TableLayoutPanelGrowStyle.FixedSize
            };
            for (int i = 0; i < 3; i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3333f));
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            cardEveryday = CreateCard("Everyday", "A balanced setup for browsing, classes, calls and daily work.", "☼");
            cardGaming = CreateCard("Gaming", "Prioritize a smooth gaming session while keeping core protections intact.", "◈");
            cardDevelopment = CreateCard("Development", "Keep your coding tools ready without starting heavy services unnecessarily.", "⌘");
            cardEveryday.Margin = new Padding(0, 0, 9, 0);
            cardGaming.Margin = new Padding(5, 0, 5, 0);
            cardDevelopment.Margin = new Padding(9, 0, 0, 0);
            cardEveryday.Click += (s, e) => SwitchToProfile("Everyday");
            cardGaming.Click += (s, e) => SwitchToProfile("Gaming");
            cardDevelopment.Click += (s, e) => SwitchToProfile("Development");
            cards.Controls.Add(cardEveryday, 0, 0);
            cards.Controls.Add(cardGaming, 1, 0);
            cards.Controls.Add(cardDevelopment, 2, 0);

            Panel footer = new Panel {
                Dock = DockStyle.Fill,
                BackColor = Surface,
                Padding = new Padding(14, 0, 14, 0)
            };
            lblStatus = new Label {
                Text = "Checking current profile…",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = Muted
            };
            footer.Controls.Add(lblStatus);

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(cards, 0, 1);
            root.Controls.Add(footer, 0, 2);
            Controls.Add(root);
        }

        private ProfileCard CreateCard(string key, string description, string symbol) {
            return new ProfileCard {
                ProfileKey = key,
                Title = key,
                Subtitle = description,
                IconSymbol = symbol,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };
        }

        private void SetupTray() {
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Open ModeSwitch", null, (s, e) => RestoreWindow());
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Everyday Mode", null, (s, e) => SwitchToProfile("Everyday"));
            trayMenu.Items.Add("Gaming Mode", null, (s, e) => SwitchToProfile("Gaming"));
            trayMenu.Items.Add("Development Mode", null, (s, e) => SwitchToProfile("Development"));
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Exit", null, (s, e) => { minimizeToTray = false; Close(); });

            trayIcon = new NotifyIcon {
                Text = "ModeSwitch",
                Visible = true,
                ContextMenuStrip = trayMenu
            };
            if (Icon != null) trayIcon.Icon = Icon;
            trayIcon.DoubleClick += (s, e) => RestoreWindow();
        }

        private void RestoreWindow() {
            Show();
            WindowState = FormWindowState.Normal;
            BringToFront();
            Activate();
        }

        protected override void OnFormClosing(FormClosingEventArgs e) {
            if (minimizeToTray && e.CloseReason == CloseReason.UserClosing) {
                e.Cancel = true;
                Hide();
            } else {
                if (trayIcon != null) {
                    trayIcon.Visible = false;
                    trayIcon.Dispose();
                }
                base.OnFormClosing(e);
            }
        }

        private void RefreshProfileState() {
            string active = BackendBridge.GetActiveProfile();
            cardEveryday.IsActive = string.Equals(active, "Everyday", StringComparison.OrdinalIgnoreCase);
            cardGaming.IsActive = string.Equals(active, "Gaming", StringComparison.OrdinalIgnoreCase);
            cardDevelopment.IsActive = string.Equals(active, "Development", StringComparison.OrdinalIgnoreCase);
            lblStatus.Text = "CURRENT PROFILE     " + (string.IsNullOrEmpty(active) ? "Unknown" : active);

            string assetIcon = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                string.Format(@"assets\{0}.ico", (active ?? "everyday").ToLowerInvariant()));
            if (File.Exists(assetIcon)) {
                try {
                    Icon loaded = new Icon(assetIcon);
                    Icon = loaded;
                    if (trayIcon != null) trayIcon.Icon = loaded;
                    if (trayIcon != null) trayIcon.Text = "ModeSwitch - " + active;
                } catch { }
            }
        }

        private async void SwitchToProfile(string profileName) {
            if (isSwitching || string.Equals(BackendBridge.GetActiveProfile(), profileName, StringComparison.OrdinalIgnoreCase)) return;
            isSwitching = true;
            lblStatus.Text = "APPLYING PROFILE     " + profileName.ToUpperInvariant() + "…";
            Cursor = Cursors.WaitCursor;
            cardEveryday.Enabled = cardGaming.Enabled = cardDevelopment.Enabled = false;
            bool success = await BackendBridge.SwitchProfileAsync(profileName);
            Cursor = Cursors.Default;
            isSwitching = false;
            cardEveryday.Enabled = cardGaming.Enabled = cardDevelopment.Enabled = true;
            if (success) RefreshProfileState();
            else lblStatus.Text = "SWITCH FAILED     " + profileName + " · Check the application log";
        }
    }
}
