using System;
using System.Drawing;
using System.Windows.Forms;

namespace ModeSwitch {
    public class SettingsForm : Form {
        private Button btnEveryday;
        private Button btnClose;
        private Label lblStatus;

        public SettingsForm() {
            InitializeComponent();
        }

        private void InitializeComponent() {
            Text = "ModeSwitch Settings";
            Size = new Size(430, 300);
            MinimumSize = new Size(430, 300);
            MaximumSize = new Size(430, 300);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(15, 16, 18);
            ForeColor = Color.FromArgb(245, 246, 247);
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            Label eyebrow = new Label {
                Text = "PREFERENCES",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = Color.FromArgb(16, 185, 129),
                Location = new Point(24, 22),
                AutoSize = true
            };
            Controls.Add(eyebrow);

            Label title = new Label {
                Text = "Settings",
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                ForeColor = Color.FromArgb(250, 250, 250),
                Location = new Point(22, 42),
                AutoSize = true
            };
            Controls.Add(title);

            Label description = new Label {
                Text = "ModeSwitch only changes the settings described by each profile.\r\nYour security, drivers, services and existing workloads are preserved.",
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(161, 163, 170),
                Location = new Point(24, 88),
                Size = new Size(370, 42)
            };
            Controls.Add(description);

            Panel divider = new Panel {
                BackColor = Color.FromArgb(42, 44, 49),
                Location = new Point(24, 146),
                Size = new Size(366, 1)
            };
            Controls.Add(divider);

            btnEveryday = new Button {
                Text = "Switch to Everyday",
                Location = new Point(24, 164),
                Size = new Size(170, 36),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.FromArgb(8, 18, 14),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnEveryday.FlatAppearance.BorderSize = 0;
            btnEveryday.Click += async (s, e) => {
                btnEveryday.Enabled = false;
                btnEveryday.Text = "Applying...";
                bool success = await BackendBridge.SwitchProfileAsync("Everyday");
                btnEveryday.Enabled = true;
                btnEveryday.Text = "Switch to Everyday";
                lblStatus.Text = success
                    ? "Everyday profile applied."
                    : "Switch failed. Check logs\\modeswitch.log.";
            };
            Controls.Add(btnEveryday);

            btnClose = new Button {
                Text = "Close",
                Location = new Point(300, 164),
                Size = new Size(90, 36),
                BackColor = Color.FromArgb(32, 34, 38),
                ForeColor = Color.FromArgb(235, 236, 238),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnClose.FlatAppearance.BorderColor = Color.FromArgb(55, 58, 64);
            btnClose.Click += (s, e) => Close();
            Controls.Add(btnClose);

            lblStatus = new Label {
                Text = "No background services are started automatically.",
                Location = new Point(24, 222),
                Size = new Size(366, 24),
                ForeColor = Color.FromArgb(130, 134, 143),
                Font = new Font("Segoe UI", 8.5f)
            };
            Controls.Add(lblStatus);
        }
    }
}