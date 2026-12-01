using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ModeSwitch {
    public class DashboardPanel : InvisibleScrollPanel {
        private Label lblCpuValue;
        private Label lblRamValue;
        private Label lblBatteryValue;
        private Label lblPowerValue;
        private Label lblDisplayValue;
        private Label lblToolsList;
        private Label lblComPorts;
        private Label lblSafetyStatus;
        private Label lblDockerStatus;
        private Label lblOllamaStatus;
        private Button btnDockerToggle;
        private Button btnOllamaToggle;
        private Button btnRefresh;
        private Button btnCleanMemory;
        private Label lblMemoryResult;
        private CheckBox chkLowStandby, chkWorkingSets, chkModifiedPages, chkAllStandby;
        private HardwareCapabilities _caps;
        private SystemMetrics _lastMetrics;

        public DashboardPanel(HardwareCapabilities caps) {
            _caps = caps ?? new HardwareCapabilities();
            BackColor = Theme.Canvas;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            BuildUi();
        }

        private void BuildUi() {
            TableLayoutPanel root = new TableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                BackColor = Theme.Canvas,
                Padding = new Padding(0, 4, 0, 8)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            Label pageTitle = Theme.CreateSectionTitle("System dashboard");
            pageTitle.Margin = new Padding(0, 8, 0, 4);
            root.Controls.Add(pageTitle);
            Label pageSubtitle = Theme.CreateMutedLabel("Live hardware readings and manual workloads");
            pageSubtitle.Margin = new Padding(0, 0, 0, 12);
            root.Controls.Add(pageSubtitle);

            // 2x2 Metrics Grid
            TableLayoutPanel grid = new TableLayoutPanel {
                Dock = DockStyle.Top,
                Height = 240,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Theme.Canvas,
                Margin = new Padding(0, 0, 0, 10)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            grid.Controls.Add(CreateMetricTile("CPU & MEMORY", out lblCpuValue, out lblRamValue), 0, 0);
            grid.Controls.Add(CreateMetricTile("BATTERY & POWER SOURCE", out lblBatteryValue, out lblPowerValue), 1, 0);
            grid.Controls.Add(CreateMetricTile("DISPLAY & REFRESH RATE", out lblDisplayValue, out lblComPorts), 0, 1);

            Panel safetyTile = Theme.CreateCardPanel();
            safetyTile.Dock = DockStyle.Fill;
            safetyTile.Margin = new Padding(5, 5, 0, 5);
            Label safetyEyebrow = new Label { Text = "SYSTEM INTEGRITY & OS", Font = Theme.FontEyebrow, ForeColor = Theme.Accent, Location = new Point(12, 10), AutoSize = true };
            lblSafetyStatus = new Label { Text = "Checking services...", Font = Theme.FontSmall, ForeColor = Theme.TextPrimary, Location = new Point(12, 30), Size = new Size(340, 52) };
            safetyTile.Controls.Add(safetyEyebrow);
            safetyTile.Controls.Add(lblSafetyStatus);
            grid.Controls.Add(safetyTile, 1, 1);

            root.Controls.Add(grid);

            // Detected Dev Tools & Manual Workloads Card
            Panel devCard = Theme.CreateCardPanel();
            devCard.Dock = DockStyle.Top;
            devCard.Height = 178;
            devCard.Margin = new Padding(0, 0, 0, 10);

            Label devTitle = Theme.CreateSectionTitle("Detected Development Environment");
            devTitle.Location = new Point(14, 12);
            devCard.Controls.Add(devTitle);

            btnRefresh = Theme.CreateButton("Refresh", false);
            btnRefresh.Size = new Size(86, 28);
            btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnRefresh.Location = new Point(devCard.Width - 102, 10);
            btnRefresh.Click += async (s, e) => {
                btnRefresh.Enabled = false;
                try {
                    var caps = await Task.Run(() => NativeSystem.ProbeCapabilities());
                    var metrics = await Task.Run(() => NativeSystem.CollectMetrics());
                    if (!IsDisposed) UpdateMetrics(metrics, caps);
                } finally { if (!IsDisposed) btnRefresh.Enabled = true; }
            };
            devCard.Resize += (s, e) => { btnRefresh.Left = devCard.ClientSize.Width - btnRefresh.Width - 14; };
            devCard.Controls.Add(btnRefresh);

            lblToolsList = new Label {
                Text = "Scanning installed tools...",
                Font = Theme.FontBody,
                ForeColor = Theme.TextSecondary,
                Location = new Point(14, 42),
                Size = new Size(640, 38)
            };
            devCard.Controls.Add(lblToolsList);

            Panel sep = new Panel { BackColor = Theme.Border, Location = new Point(14, 86), Height = 1, Width = 640, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            devCard.Controls.Add(sep);

            Label workloadNote = Theme.CreateMutedLabel("Docker and Ollama remain off unless you explicitly start them.");
            workloadNote.Location = new Point(14, 96);
            devCard.Controls.Add(workloadNote);

            lblDockerStatus = new Label { Text = "Docker: Checking...", Font = Theme.FontBodyBold, ForeColor = Theme.TextPrimary, Location = new Point(14, 124), Size = new Size(190, 24) };
            btnDockerToggle = Theme.CreateButton("Start", false);
            btnDockerToggle.Size = new Size(78, 28);
            btnDockerToggle.Location = new Point(210, 120);
            btnDockerToggle.Click += async (s, e) => {
                bool start = _lastMetrics == null || !_lastMetrics.DockerRunning;
                btnDockerToggle.Enabled = false;
                await BackendBridge.ToggleWorkloadAsync("Docker", start);
                btnDockerToggle.Enabled = true;
                var metrics = await Task.Run(() => NativeSystem.CollectMetrics());
                if (!IsDisposed) UpdateMetrics(metrics, _caps);
            };

            lblOllamaStatus = new Label { Text = "Ollama: Checking...", Font = Theme.FontBodyBold, ForeColor = Theme.TextPrimary, Location = new Point(320, 124), Size = new Size(190, 24) };
            btnOllamaToggle = Theme.CreateButton("Start", false);
            btnOllamaToggle.Size = new Size(78, 28);
            btnOllamaToggle.Location = new Point(516, 120);
            btnOllamaToggle.Click += async (s, e) => {
                bool start = _lastMetrics == null || !_lastMetrics.OllamaRunning;
                btnOllamaToggle.Enabled = false;
                await BackendBridge.ToggleWorkloadAsync("Ollama", start);
                btnOllamaToggle.Enabled = true;
                var metrics = await Task.Run(() => NativeSystem.CollectMetrics());
                if (!IsDisposed) UpdateMetrics(metrics, _caps);
            };

            devCard.Controls.Add(lblDockerStatus);
            devCard.Controls.Add(btnDockerToggle);
            devCard.Controls.Add(lblOllamaStatus);
            devCard.Controls.Add(btnOllamaToggle);
            root.Controls.Add(devCard);

            // Memory tools share this Dashboard; no separate Mem Reduct window or background cleaner.
            Panel memoryCard = Theme.CreateCardPanel();
            memoryCard.Dock = DockStyle.Top;
            memoryCard.Height = 174;
            memoryCard.Margin = new Padding(0, 0, 0, 12);
            Label memoryTitle = Theme.CreateSectionTitle("Memory management");
            memoryTitle.Location = new Point(14, 10);
            memoryCard.Controls.Add(memoryTitle);
            Label memoryHint = Theme.CreateMutedLabel(
                "Mem Reduct-style manual cleanup · Windows cache is normally useful · No automatic cleaning");
            memoryHint.Location = new Point(14, 36);
            memoryHint.AutoSize = true;
            memoryCard.Controls.Add(memoryHint);

            chkLowStandby = new CheckBox {
                Text = "Low-priority standby cache (recommended)", Checked = true,
                Location = new Point(14, 61), AutoSize = true, ForeColor = Theme.TextPrimary
            };
            chkWorkingSets = new CheckBox {
                Text = "Process working sets (advanced)", Checked = false,
                Location = new Point(340, 61), AutoSize = true, ForeColor = Theme.TextPrimary
            };
            chkModifiedPages = new CheckBox {
                Text = "Modified pages (advanced)", Checked = false,
                Location = new Point(14, 88), AutoSize = true, ForeColor = Theme.TextPrimary
            };
            chkAllStandby = new CheckBox {
                Text = "Entire standby cache (advanced)", Checked = false,
                Location = new Point(340, 88), AutoSize = true, ForeColor = Theme.TextPrimary
            };
            chkAllStandby.CheckedChanged += (sender, e) => {
                if (chkAllStandby.Checked) chkLowStandby.Checked = false;
            };
            chkLowStandby.CheckedChanged += (sender, e) => {
                if (chkLowStandby.Checked) chkAllStandby.Checked = false;
            };
            memoryCard.Controls.AddRange(new Control[] {
                chkLowStandby, chkWorkingSets, chkModifiedPages, chkAllStandby
            });

            btnCleanMemory = Theme.CreateButton("Clean selected memory", true);
            btnCleanMemory.Size = new Size(195, 32);
            btnCleanMemory.Location = new Point(14, 122);
            btnCleanMemory.Click += async (sender, e) => await CleanMemoryAsync();
            memoryCard.Controls.Add(btnCleanMemory);
            lblMemoryResult = new Label {
                Text = MemoryCleaner.IsElevated
                    ? "Ready · Use only when needed; Windows usually manages memory automatically."
                    : "Monitoring available. Cleanup requires running ModeSwitch as administrator.",
                Font = Theme.FontSmall,
                ForeColor = Theme.TextSecondary,
                Location = new Point(221, 122),
                Size = new Size(550, 42),
                AutoEllipsis = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            memoryCard.Controls.Add(lblMemoryResult);
            root.Controls.Add(memoryCard);

            Controls.Add(root);
        }

        private Panel CreateMetricTile(string heading, out Label lblPrimary, out Label lblSecondary) {
            Panel tile = Theme.CreateCardPanel();
            tile.Dock = DockStyle.Fill;
            tile.Margin = new Padding(0, 5, 5, 5);

            Label lblHead = new Label { Text = heading, Font = Theme.FontEyebrow, ForeColor = Theme.Accent, Location = new Point(12, 10), AutoSize = true };
            lblPrimary = new Label { Text = "--", Font = Theme.FontMetric, ForeColor = Theme.TextPrimary, Location = new Point(12, 30), Size = new Size(340, 28), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, AutoEllipsis = true };
            lblSecondary = new Label { Text = "--", Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(12, 60), Size = new Size(340, 22), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, AutoEllipsis = true };

            tile.Controls.Add(lblHead);
            tile.Controls.Add(lblPrimary);
            tile.Controls.Add(lblSecondary);
            return tile;
        }

        private async Task CleanMemoryAsync() {
            MemoryCleanupAreas selected = MemoryCleanupAreas.None;
            if (chkLowStandby.Checked) selected |= MemoryCleanupAreas.LowPriorityStandby;
            if (chkWorkingSets.Checked) selected |= MemoryCleanupAreas.WorkingSets;
            if (chkModifiedPages.Checked) selected |= MemoryCleanupAreas.ModifiedPages;
            if (chkAllStandby.Checked) selected |= MemoryCleanupAreas.AllStandby;
            if (selected == MemoryCleanupAreas.None) {
                lblMemoryResult.Text = "Choose at least one memory region.";
                return;
            }
            if (!MemoryCleaner.IsElevated) {
                MessageBox.Show("Restart ModeSwitch as administrator to use memory cleanup. Monitoring and profile switching do not require elevation.",
                    "Administrator access needed", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if ((selected & ~MemoryCleanupAreas.LowPriorityStandby) != 0) {
                DialogResult confirm = MessageBox.Show(
                    "Advanced memory cleanup can discard useful cached pages, cause application stutter and increase disk activity. Windows will refill memory as needed. Continue?",
                    "Confirm advanced memory cleanup", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                if (confirm != DialogResult.Yes) return;
            }
            btnCleanMemory.Enabled = false;
            lblMemoryResult.Text = "Cleaning selected memory regions...";
            try {
                MemoryCleanupResult result = await Task.Run(() => MemoryCleaner.Clean(selected));
                if (IsDisposed) return;
                lblMemoryResult.Text = result.Message + " " + string.Join("; ", result.Details.ToArray());
                lblMemoryResult.ForeColor = result.Success ? Theme.AccentBright : Theme.Warning;
                SystemMetrics fresh = await Task.Run(() => NativeSystem.CollectMetrics());
                if (!IsDisposed) UpdateMetrics(fresh, _caps);
            } catch (Exception ex) {
                if (!IsDisposed) {
                    lblMemoryResult.Text = "Memory cleanup failed: " + ex.Message;
                    lblMemoryResult.ForeColor = Theme.Warning;
                }
            } finally {
                if (!IsDisposed) btnCleanMemory.Enabled = true;
            }
        }

        public void UpdateMetrics(SystemMetrics m, HardwareCapabilities caps) {
            if (caps != null) _caps = caps;
            if (m == null) return;
            _lastMetrics = m;

            lblCpuValue.Text = string.Format("CPU {0:0.0}%   ·   RAM {1:0.0}%", m.CpuPercent, m.RamPercent);
            double usedGb = m.RamUsedMb / 1024.0;
            double totalGb = m.RamTotalMb / 1024.0;
            lblRamValue.Text = string.Format("{0:0.0} / {1:0.0} GB memory in use", usedGb, totalGb);

            if (m.HasBattery) {
                string rem = m.BatterySecondsRemaining > 0
                    ? string.Format(" ({0}h {1}m left)", m.BatterySecondsRemaining / 3600, (m.BatterySecondsRemaining % 3600) / 60)
                    : "";
                lblBatteryValue.Text = string.Format("{0}% · {1}", m.BatteryPercent, m.IsPluggedIn ? "Plugged in" : "On battery");
                lblPowerValue.Text = string.Format("{0}{1} · Mode: {2}", m.BatteryChargeState, rem, PowerPreferenceNames.DisplayLabel(m.ActivePowerMode));
            } else {
                lblBatteryValue.Text = m.IsPluggedIn ? "AC Power" : "Battery N/A";
                lblPowerValue.Text = string.Format("Scheme: {0} · Mode: {1}", m.ActiveSchemeName, PowerPreferenceNames.DisplayLabel(m.ActivePowerMode));
            }

            string ratesText = (_caps != null && _caps.SupportedRefreshRatesHz.Count > 0)
                ? string.Join("/", _caps.SupportedRefreshRatesHz) + " Hz"
                : "N/A";
            lblDisplayValue.Text = string.Format("{0}x{1} @ {2} Hz", m.DisplayWidth, m.DisplayHeight, m.RefreshRateHz);
            string portsText = (m.ActiveComPorts != null && m.ActiveComPorts.Count > 0) ? string.Join(", ", m.ActiveComPorts) : "None";
            lblComPorts.Text = string.Format("Supported: {0} · COM: {1}", ratesText, portsText);

            string osTag = (_caps != null && _caps.IsAtlasOS) ? "AtlasOS" : "Standard";
            lblSafetyStatus.Text = string.Format(
                "{0} ({1})\r\nDefender: {2} · Firewall: {3} · Update: {4} · AMD PMF: {5}",
                _caps != null ? _caps.WindowsVersion : "Windows",
                osTag,
                m.DefenderState, m.FirewallState, m.WindowsUpdateState, m.AmdPmfState);

            List<string> tools = (_caps != null && _caps.DetectedDevTools != null) ? _caps.DetectedDevTools : new List<string>();
            lblToolsList.Text = tools.Count > 0
                ? "Installed tools: " + string.Join(" · ", tools)
                : "No standard dev CLI tools detected in PATH/default directories.";

            bool hasDocker = _caps != null && _caps.HasDockerInstalled;
            lblDockerStatus.Text = !hasDocker ? "Docker: Not installed" : (m.DockerRunning ? "Docker: Running" : "Docker: Off");
            lblDockerStatus.ForeColor = m.DockerRunning ? Theme.AccentBright : Theme.TextSecondary;
            btnDockerToggle.Visible = hasDocker;
            btnDockerToggle.Text = m.DockerRunning ? "Close" : "Start";

            bool hasOllama = _caps != null && _caps.HasOllamaInstalled;
            lblOllamaStatus.Text = !hasOllama ? "Ollama: Not installed" : (m.OllamaRunning ? "Ollama: Running" : "Ollama: Off");
            lblOllamaStatus.ForeColor = m.OllamaRunning ? Theme.AccentBright : Theme.TextSecondary;
            btnOllamaToggle.Visible = hasOllama;
            btnOllamaToggle.Text = m.OllamaRunning ? "Close" : "Start";
        }
    }
}
