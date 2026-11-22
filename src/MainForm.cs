using System;
using System.Drawing;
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

        private static readonly Color Surface = Color.FromArgb(23, 24, 27);
        private static readonly Color Muted = Color.FromArgb(153, 156, 165);
        private static readonly Color Accent = Color.FromArgb(16, 185, 129);

        public MainForm() {
            InitializeComponent();
            SetupTray();
            RefreshProfileState();
        }

        private void InitializeComponent() {
            Text = "ModeSwitch";
            Size = new Size(540, 540);
            MinimumSize = new Size(440, 480);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            TopMost = false;
            ShowInTaskbar = true;
            BackColor = Color.FromArgb(15, 16, 18);
            ForeColor = Color.FromArgb(245, 246, 247);
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            DoubleBuffered = true;

            string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "everyday.ico");
            if (File.Exists(iconPath)) {
                try { Icon = new Icon(iconPath); } catch { }
            }

            TableLayoutPanel layout = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = BackColor,
                Padding = new Padding(22, 18, 22, 16)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            Controls.Add(layout);

            Panel header = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            Label eyebrow = new Label {
                Text = "WINDOWS PROFILES",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = Accent,
                AutoSize = true,
                Location = new Point(2, 0)
            };
            Label title = new Label {
                Text = "Choose your workspace",
                Font = new Font("Segoe UI", 17f, FontStyle.Bold),
                ForeColor = Color.FromArgb(250, 250, 250),
                AutoSize = true,
                Location = new Point(0, 20)
            };
            Label subtitle = new Label {
                Text = "Switch modes without losing control of your PC.",
                Font = new Font("Segoe UI", 9f),
                ForeColor = Muted,
                AutoSize = true,
                Location = new Point(2, 53)
            };
            Button settings = new Button {
                Text = "⚙",
                Font = new Font("Segoe UI Symbol", 14f),
                Size = new Size(38, 38),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(header.Width - 40, 10),
                FlatStyle = FlatStyle.Flat,
                BackColor = Surface,
                ForeColor = Color.FromArgb(210, 212, 216),
                Cursor = Cursors.Hand
            };
            settings.FlatAppearance.BorderColor = Color.FromArgb(48, 50, 55);
            settings.FlatAppearance.MouseOverBackColor = Color.FromArgb(38, 41, 45);
            settings.Click += (s, e) => {
                using (SettingsForm form = new SettingsForm()) { form.ShowDialog(this); }
            };
            header.Resize += (s, e) => settings.Left = header.ClientSize.Width - settings.Width;
            header.Controls.Add(eyebrow);
            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            header.Controls.Add(settings);
            layout.Controls.Add(header, 0, 0);

            TableLayoutPanel cards = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 5, 0, 5)
            };
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 33.333f));
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 33.333f));
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 33.334f));

            cardEveryday = CreateCard("Everyday", "EVERYDAY", "Balanced, familiar Windows settings", "01", "Everyday");
            cardGaming = CreateCard("Gaming", "GAMING", "A focused setup for playing", "02", "Gaming");
            cardDevelopment = CreateCard("Development", "DEVELOPMENT", "Tools ready when you need them", "03", "Development");
            cards.Controls.Add(cardEveryday, 0, 0);
            cards.Controls.Add(cardGaming, 0, 1);
            cards.Controls.Add(cardDevelopment, 0, 2);
            layout.Controls.Add(cards, 0, 1);

            Panel footer = new Panel {
                Dock = DockStyle.Fill,
                BackColor = Surface,
                Padding = new Padding(12, 0, 12, 0)
            };
            lblStatus = new Label {
                Text = "Checking profile...",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Muted,
                AutoEllipsis = true
            };
            footer.Controls.Add(lblStatus);
            layout.Controls.Add(footer, 0, 2);
        }

        private ProfileCard CreateCard(string key, string title, string subtitle, string icon, string target) {
            ProfileCard card = new ProfileCard {
                ProfileKey = key,
                Title = title,
                Subtitle = subtitle,
                IconSymbol = icon,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 5, 0, 5),
                TabStop = true
            };
            card.Click += (s, e) => SwitchToProfile(target);
            return card;
        }

        private void SetupTray() {
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Open ModeSwitch", null, (s, e) => RestoreWindow());
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Everyday", null, (s, e) => SwitchToProfile("Everyday"));
            trayMenu.Items.Add("Gaming", null, (s, e) => SwitchToProfile("Gaming"));
            trayMenu.Items.Add("Development", null, (s, e) => SwitchToProfile("Development"));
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
                return;
            }
            if (trayIcon != null) {
                trayIcon.Visible = false;
                trayIcon.Dispose();
            }
            if (trayMenu != null) trayMenu.Dispose();
            base.OnFormClosing(e);
        }

        private void RefreshProfileState() {
            string active = BackendBridge.GetActiveProfile();
            cardEveryday.IsActive = active == "Everyday";
            cardGaming.IsActive = active == "Gaming";
            cardDevelopment.IsActive = active == "Development";
            lblStatus.Text = active == "Unknown" ? "Profile state unavailable · check config.json" : "ACTIVE PROFILE     " + active.ToUpperInvariant();

            string assetIcon = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", active.ToLowerInvariant() + ".ico");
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
            if (isSwitching) return;
            string current = BackendBridge.GetActiveProfile();
            if (current == profileName) {
                lblStatus.Text = profileName.ToUpperInvariant() + " IS ALREADY ACTIVE";
                return;
            }

            isSwitching = true;
            SetCardsEnabled(false);
            lblStatus.Text = "APPLYING " + profileName.ToUpperInvariant() + "  ·  PLEASE WAIT";
            Cursor = Cursors.WaitCursor;

            bool success = await BackendBridge.SwitchProfileAsync(profileName);

            Cursor = Cursors.Default;
            isSwitching = false;
            SetCardsEnabled(true);
            RefreshProfileState();

            if (success && BackendBridge.GetActiveProfile() == profileName) {
                lblStatus.Text = "PROFILE ACTIVE     " + profileName.ToUpperInvariant();
            } else {
                lblStatus.Text = "SWITCH FAILED     " + profileName.ToUpperInvariant() + "  ·  SEE LOGS";
                MessageBox.Show("ModeSwitch could not verify that " + profileName + " was applied. Your active profile has not been assumed to change. Check logs\\modeswitch.log for details.",
                    "Profile switch failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SetCardsEnabled(bool enabled) {
            cardEveryday.Enabled = enabled;
            cardGaming.Enabled = enabled;
            cardDevelopment.Enabled = enabled;
        }
    }
}