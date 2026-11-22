using System;
using System.Drawing;
using System.Windows.Forms;

namespace ModeSwitch {
    public class SettingsForm : Form {
        private CheckBox chkStartWithWindows;
        private CheckBox chkMinimizeToTray;
        private ComboBox cmbDefaultProfile;
        private CheckBox chkNotificationSounds;
        private Button btnResetDefaults;
        private Button btnClose;

        public SettingsForm() {
            InitializeComponent();
        }

        private void InitializeComponent() {
            Text = "ModeSwitch Settings";
            Size = new Size(380, 360);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(18, 18, 20); // Dark graphite
            ForeColor = Color.FromArgb(244, 244, 245);
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            Label lblTitle = new Label {
                Text = "Settings",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = Color.FromArgb(250, 250, 250),
                Location = new Point(20, 18),
                AutoSize = true
            };
            Controls.Add(lblTitle);

            chkStartWithWindows = new CheckBox {
                Text = "Start ModeSwitch with Windows",
                Location = new Point(24, 60),
                Size = new Size(320, 24),
                ForeColor = Color.FromArgb(228, 228, 231)
            };
            Controls.Add(chkStartWithWindows);

            chkMinimizeToTray = new CheckBox {
                Text = "Minimize to system tray on close",
                Location = new Point(24, 94),
                Size = new Size(320, 24),
                Checked = true,
                ForeColor = Color.FromArgb(228, 228, 231)
            };
            Controls.Add(chkMinimizeToTray);

            chkNotificationSounds = new CheckBox {
                Text = "Show notification banners on profile switch",
                Location = new Point(24, 128),
                Size = new Size(320, 24),
                Checked = true,
                ForeColor = Color.FromArgb(228, 228, 231)
            };
            Controls.Add(chkNotificationSounds);

            Label lblDef = new Label {
                Text = "Default Profile on startup:",
                Location = new Point(22, 168),
                AutoSize = true,
                ForeColor = Color.FromArgb(161, 161, 170)
            };
            Controls.Add(lblDef);

            cmbDefaultProfile = new ComboBox {
                Location = new Point(24, 192),
                Size = new Size(310, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(28, 28, 32),
                ForeColor = Color.FromArgb(244, 244, 245),
                FlatStyle = FlatStyle.Flat
            };
            cmbDefaultProfile.Items.AddRange(new object[] { "Everyday", "Gaming", "Development" });
            cmbDefaultProfile.SelectedIndex = 0;
            Controls.Add(cmbDefaultProfile);

            btnResetDefaults = new Button {
                Text = "Restore Windows Defaults",
                Location = new Point(24, 240),
                Size = new Size(180, 30),
                BackColor = Color.FromArgb(39, 39, 42),
                ForeColor = Color.FromArgb(244, 244, 245),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnResetDefaults.FlatAppearance.BorderColor = Color.FromArgb(63, 63, 70);
            btnResetDefaults.Click += async (s, e) => {
                DialogResult dr = MessageBox.Show(
                    "Are you sure you want to reset all managed settings to initial Windows defaults?",
                    "ModeSwitch", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (dr == DialogResult.Yes) {
                    btnResetDefaults.Enabled = false;
                    btnResetDefaults.Text = "Restoring...";
                    await BackendBridge.ResetDefaultsAsync();
                    btnResetDefaults.Text = "Defaults Restored";
                    MessageBox.Show("Settings restored to stock Windows defaults.", "ModeSwitch", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    btnResetDefaults.Enabled = true;
                }
            };
            Controls.Add(btnResetDefaults);

            Label lblVer = new Label {
                Text = "ModeSwitch v2.0",
                Location = new Point(24, 285),
                AutoSize = true,
                ForeColor = Color.FromArgb(113, 113, 122),
                Font = new Font("Segoe UI", 8.5f)
            };
            Controls.Add(lblVer);

            btnClose = new Button {
                Text = "Close",
                Location = new Point(244, 275),
                Size = new Size(90, 30),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += (s, e) => Close();
            Controls.Add(btnClose);
        }
    }
}
