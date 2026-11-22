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

        private Label lblTitle;
        private Button btnSettings;
        private Label lblStatus;
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;

        private bool isSwitching = false;
        private bool minimizeToTray = true;

        public MainForm() {
            InitializeComponent();
            SetupTray();
            RefreshProfileState();

            Shown += (s, e) => {
                TopMost = false;
                BringToFront();
                Activate();
            };
        }

        private void InitializeComponent() {
            Text = "ModeSwitch";
            Size = new Size(460, 400);
            MinimumSize = new Size(420, 360);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Normal;
            TopMost = false;
            ShowInTaskbar = true;
            Visible = true;
            BackColor = Color.FromArgb(18, 18, 20); // Dark Graphite / AMOLED
            ForeColor = Color.FromArgb(250, 250, 250);
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            // Load Icon if exists
            string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"assets\everyday.ico");
            if (File.Exists(iconPath)) {
                try { Icon = new Icon(iconPath); } catch {}
            }

            // Top Header Panel
            Panel topPanel = new Panel {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = Color.Transparent,
                Padding = new Padding(22, 16, 20, 10)
            };

            lblTitle = new Label {
                Text = "ModeSwitch",
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(250, 250, 250),
                AutoSize = true,
                Location = new Point(20, 16)
            };
            topPanel.Controls.Add(lblTitle);

            btnSettings = new Button {
                Text = "⚙",
                Font = new Font("Segoe UI", 12f),
                Size = new Size(34, 34),
                Location = new Point(Width - 74, 14),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(161, 161, 170),
                Cursor = Cursors.Hand
            };
            btnSettings.FlatAppearance.BorderSize = 0;
            btnSettings.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 39, 42);
            btnSettings.Click += (s, e) => {
                using (SettingsForm sf = new SettingsForm()) {
                    sf.ShowDialog(this);
                }
            };
            topPanel.Controls.Add(btnSettings);
            Controls.Add(topPanel);

            // Center Panel with 3 Profile Cards
            Panel centerPanel = new Panel {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(20, 0, 20, 0)
            };

            cardEveryday = new ProfileCard {
                ProfileKey = "Everyday",
                Title = "EVERYDAY",
                Subtitle = "For your everyday tasks.",
                IconSymbol = "🌿",
                Dock = DockStyle.Top,
                Margin = new Padding(0, 0, 0, 10)
            };
            cardEveryday.Click += (s, e) => SwitchToProfile("Everyday");

            Panel spacer1 = new Panel { Dock = DockStyle.Top, Height = 8 };

            cardGaming = new ProfileCard {
                ProfileKey = "Gaming",
                Title = "GAMING",
                Subtitle = "Optimized for gaming.",
                IconSymbol = "⚡",
                Dock = DockStyle.Top,
                Margin = new Padding(0, 0, 0, 10)
            };
            cardGaming.Click += (s, e) => SwitchToProfile("Gaming");

            Panel spacer2 = new Panel { Dock = DockStyle.Top, Height = 8 };

            cardDevelopment = new ProfileCard {
                ProfileKey = "Development",
                Title = "DEVELOPMENT",
                Subtitle = "Ready to build something.",
                IconSymbol = "🛠",
                Dock = DockStyle.Top
            };
            cardDevelopment.Click += (s, e) => SwitchToProfile("Development");

            centerPanel.Controls.Add(cardDevelopment);
            centerPanel.Controls.Add(spacer2);
            centerPanel.Controls.Add(cardGaming);
            centerPanel.Controls.Add(spacer1);
            centerPanel.Controls.Add(cardEveryday);
            Controls.Add(centerPanel);

            // Bottom Status Strip
            Panel bottomPanel = new Panel {
                Dock = DockStyle.Bottom,
                Height = 36,
                BackColor = Color.FromArgb(24, 24, 27),
                Padding = new Padding(20, 8, 20, 8)
            };

            lblStatus = new Label {
                Text = "Ready",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(161, 161, 170),
                Dock = DockStyle.Left,
                AutoSize = true
            };
            bottomPanel.Controls.Add(lblStatus);
            Controls.Add(bottomPanel);
        }

        private void SetupTray() {
            trayMenu = new ContextMenuStrip();
            ToolStripMenuItem itemOpen = new ToolStripMenuItem("Open ModeSwitch", null, (s, e) => RestoreWindow());
            ToolStripMenuItem itemEveryday = new ToolStripMenuItem("Everyday Mode", null, (s, e) => SwitchToProfile("Everyday"));
            ToolStripMenuItem itemGaming = new ToolStripMenuItem("Gaming Mode", null, (s, e) => SwitchToProfile("Gaming"));
            ToolStripMenuItem itemDev = new ToolStripMenuItem("Development Mode", null, (s, e) => SwitchToProfile("Development"));
            ToolStripMenuItem itemExit = new ToolStripMenuItem("Exit", null, (s, e) => {
                minimizeToTray = false;
                Close();
            });

            trayMenu.Items.Add(itemOpen);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(itemEveryday);
            trayMenu.Items.Add(itemGaming);
            trayMenu.Items.Add(itemDev);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(itemExit);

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
            cardEveryday.IsActive = (active == "Everyday");
            cardGaming.IsActive = (active == "Gaming");
            cardDevelopment.IsActive = (active == "Development");
            lblStatus.Text = "Active Profile: " + active;

            // Update tray icon color if available
            string assetIcon = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, string.Format(@"assets\{0}.ico", active.ToLower()));
            if (File.Exists(assetIcon)) {
                try {
                    Icon loaded = new Icon(assetIcon);
                    Icon = loaded;
                    trayIcon.Icon = loaded;
                    trayIcon.Text = "ModeSwitch - " + active;
                } catch {}
            }
        }

        private async void SwitchToProfile(string profileName) {
            if (isSwitching) return; // Prevent duplicate clicks

            string current = BackendBridge.GetActiveProfile();
            if (current == profileName) return; // Already active

            isSwitching = true;
            lblStatus.Text = "Switching to " + profileName + "...";
            Cursor = Cursors.WaitCursor;

            // Execute asynchronously on background thread - UI stays completely responsive!
            bool success = await BackendBridge.SwitchProfileAsync(profileName);

            Cursor = Cursors.Default;
            isSwitching = false;

            if (success) {
                RefreshProfileState();
            } else {
                lblStatus.Text = "Failed to switch to " + profileName;
            }
        }
    }
}
