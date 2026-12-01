using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ModeSwitch {
    public class SettingsPanel : InvisibleScrollPanel {
        private ComboBox cmbProfileEdit;
        private ComboBox cmbAcPower, cmbDcPower;
        private ComboBox cmbAcHz, cmbDcHz;
        private ComboBox cmbAcNotif, cmbDcNotif;
        private ComboBox cmbAcSleep, cmbDcSleep;
        private CheckBox chkAcGameMode, chkDcGameMode;
        private CheckBox chkAcSuppressDvr, chkDcSuppressDvr;

        private ComboBox cmbCustomAcPower, cmbCustomDcPower, cmbCustomAcHz, cmbCustomDcHz;
        private TextBox txtGamingApps;
        private CheckBox chkPromptGamingApps;

        private CheckBox chkAutostart, chkStartMinimized, chkMinToTray;
        private ComboBox cmbBackups;
        private Label lblBaselineStatus;
        private Label lblSettingsNote;

        private HardwareCapabilities _caps;
        private readonly Action _onConfigSaved;
        private readonly Action<bool, string> _onOperationMessage;

        public SettingsPanel(HardwareCapabilities caps, Action onConfigSaved, Action<bool, string> onOperationMessage) {
            _caps = caps ?? new HardwareCapabilities();
            _onConfigSaved = onConfigSaved;
            _onOperationMessage = onOperationMessage;
            BackColor = Theme.Canvas;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            BuildUi();
            Reload();
        }

        private void BuildUi() {
            TableLayoutPanel root = new TableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                BackColor = Theme.Canvas,
                Padding = new Padding(0, 4, 0, 14)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            Label pageTitle = Theme.CreateSectionTitle("Preferences");
            pageTitle.Margin = new Padding(0, 8, 0, 4);
            root.Controls.Add(pageTitle);
            Label pageSubtitle = Theme.CreateMutedLabel("Configure profiles, startup and safe restoration");
            pageSubtitle.Margin = new Padding(0, 0, 0, 12);
            root.Controls.Add(pageSubtitle);

            // 1. Per-Profile AC / DC Editor Card
            Panel profCard = Theme.CreateCardPanel();
            profCard.Dock = DockStyle.Top;
            profCard.Height = 290;
            profCard.Margin = new Padding(0, 0, 0, 10);

            Label pTitle = Theme.CreateSectionTitle("Profile AC / DC Configuration");
            pTitle.Location = new Point(14, 10);
            profCard.Controls.Add(pTitle);

            Label lblSelect = new Label { Text = "Editing profile:", ForeColor = Theme.TextSecondary, Location = new Point(250, 13), AutoSize = true };
            cmbProfileEdit = Theme.CreateComboBox();
            cmbProfileEdit.Items.AddRange(ProfileNames.All);
            cmbProfileEdit.SelectedItem = ProfileNames.Everyday;
            cmbProfileEdit.Location = new Point(352, 9);
            cmbProfileEdit.Size = new Size(140, 26);
            cmbProfileEdit.SelectedIndexChanged += (s, e) => LoadSelectedProfileFields();
            profCard.Controls.Add(lblSelect);
            profCard.Controls.Add(cmbProfileEdit);

            // AC column
            Label lblAcHdr = new Label { Text = "PLUGGED IN (AC)", Font = Theme.FontEyebrow, ForeColor = Theme.Accent, Location = new Point(14, 46), AutoSize = true };
            profCard.Controls.Add(lblAcHdr);
            cmbAcPower = AddLabeledCombo(profCard, "Power Mode:", 14, 68, new object[] { "BatterySaver", "Balanced", "Performance", "Custom" });
            cmbAcHz = AddHzCombo(profCard, "Refresh Rate:", 14, 98);
            cmbAcNotif = AddLabeledCombo(profCard, "Notifications:", 14, 128, new object[] { "Normal", "FocusAssist" });
            cmbAcSleep = AddSleepCombo(profCard, 14, 158);
            chkAcGameMode = new CheckBox { Text = "Enable Windows Game Mode", ForeColor = Theme.TextPrimary, Location = new Point(14, 193), AutoSize = true };
            chkAcSuppressDvr = new CheckBox { Text = "Suppress GameDVR capture", ForeColor = Theme.TextPrimary, Location = new Point(14, 217), AutoSize = true };
            profCard.Controls.Add(chkAcGameMode);
            profCard.Controls.Add(chkAcSuppressDvr);

            // DC column
            Label lblDcHdr = new Label { Text = "ON BATTERY (DC)", Font = Theme.FontEyebrow, ForeColor = Theme.Accent, Location = new Point(336, 46), AutoSize = true };
            profCard.Controls.Add(lblDcHdr);
            cmbDcPower = AddLabeledCombo(profCard, "Power Mode:", 336, 68, new object[] { "BatterySaver", "Balanced", "Performance", "Custom" });
            cmbDcHz = AddHzCombo(profCard, "Refresh Rate:", 336, 98);
            cmbDcNotif = AddLabeledCombo(profCard, "Notifications:", 336, 128, new object[] { "Normal", "FocusAssist" });
            cmbDcSleep = AddSleepCombo(profCard, 336, 158);
            chkDcGameMode = new CheckBox { Text = "Enable Windows Game Mode", ForeColor = Theme.TextPrimary, Location = new Point(336, 193), AutoSize = true };
            chkDcSuppressDvr = new CheckBox { Text = "Suppress GameDVR capture", ForeColor = Theme.TextPrimary, Location = new Point(336, 217), AutoSize = true };
            profCard.Controls.Add(chkDcGameMode);
            profCard.Controls.Add(chkDcSuppressDvr);

            Button btnSaveProfile = Theme.CreateButton("Save Profile Settings", true);
            btnSaveProfile.Size = new Size(176, 30);
            btnSaveProfile.Location = new Point(14, 249);
            btnSaveProfile.Click += (s, e) => SaveSelectedProfileFields();
            profCard.Controls.Add(btnSaveProfile);
            root.Controls.Add(profCard);

            // 2. Custom Power Preference & Gaming Apps Card
            Panel custCard = Theme.CreateCardPanel();
            custCard.Dock = DockStyle.Top;
            custCard.Height = 166;
            custCard.Margin = new Padding(0, 0, 0, 10);

            Label cTitle = Theme.CreateSectionTitle("Custom Power Preference & Gaming Apps");
            cTitle.Location = new Point(14, 10);
            custCard.Controls.Add(cTitle);

            cmbCustomAcPower = AddLabeledCombo(custCard, "Custom AC Mode:", 14, 42, new object[] { "BatterySaver", "Balanced", "Performance" });
            cmbCustomDcPower = AddLabeledCombo(custCard, "Custom DC Mode:", 336, 42, new object[] { "BatterySaver", "Balanced", "Performance" });
            cmbCustomAcHz = AddHzCombo(custCard, "Custom AC Hz:", 14, 72);
            cmbCustomDcHz = AddHzCombo(custCard, "Custom DC Hz:", 336, 72);

            Label lblGApps = Theme.CreateMutedLabel("Gaming optional apps (comma-separated):");
            lblGApps.Location = new Point(14, 104);
            txtGamingApps = Theme.CreateTextBox();
            txtGamingApps.Location = new Point(14, 124);
            txtGamingApps.Size = new Size(340, 26);

            chkPromptGamingApps = new CheckBox { Text = "Prompt before closing approved apps", ForeColor = Theme.TextPrimary, Location = new Point(366, 126), AutoSize = true };
            custCard.Controls.AddRange(new Control[] { lblGApps, txtGamingApps, chkPromptGamingApps });
            root.Controls.Add(custCard);

            // 3. Startup, Tray & Backups / Baseline Restoration Card
            Panel sysCard = Theme.CreateCardPanel();
            sysCard.Dock = DockStyle.Top;
            sysCard.Height = 208;
            sysCard.Margin = new Padding(0, 0, 0, 8);

            Label sTitle = Theme.CreateSectionTitle("Startup, Backups & Safe Restoration");
            sTitle.Location = new Point(14, 10);
            sysCard.Controls.Add(sTitle);

            chkAutostart = new CheckBox { Text = "Start ModeSwitch with Windows", ForeColor = Theme.TextPrimary, Location = new Point(14, 38), AutoSize = true };
            chkStartMinimized = new CheckBox { Text = "Start minimized to tray", ForeColor = Theme.TextPrimary, Location = new Point(250, 38), AutoSize = true };
            chkMinToTray = new CheckBox { Text = "Minimize to tray on close", ForeColor = Theme.TextPrimary, Location = new Point(445, 38), AutoSize = true };
            sysCard.Controls.AddRange(new Control[] { chkAutostart, chkStartMinimized, chkMinToTray });

            Button btnSavePrefs = Theme.CreateButton("Save All Preferences", true);
            btnSavePrefs.Size = new Size(165, 30);
            btnSavePrefs.Location = new Point(14, 68);
            btnSavePrefs.Click += (s, e) => SaveGeneralAndCustomSettings();
            sysCard.Controls.Add(btnSavePrefs);

            Button btnBackupNow = Theme.CreateButton("Backup Config Now", false);
            btnBackupNow.Size = new Size(146, 30);
            btnBackupNow.Location = new Point(188, 68);
            btnBackupNow.Click += (s, e) => {
                string path = ConfigStore.CreateConfigBackup("manual");
                RefreshBackupDropdown();
                ShowNote(path != null, path != null ? "Backup saved." : "Could not create backup.");
            };
            sysCard.Controls.Add(btnBackupNow);

            Button btnOpenLog = Theme.CreateButton("Open Log", false);
            btnOpenLog.Size = new Size(92, 30);
            btnOpenLog.Location = new Point(342, 68);
            btnOpenLog.Click += (s, e) => OpenLogFile();
            sysCard.Controls.Add(btnOpenLog);

            cmbBackups = Theme.CreateComboBox();
            cmbBackups.Location = new Point(14, 108);
            cmbBackups.Size = new Size(280, 26);
            Button btnRestoreBackup = Theme.CreateButton("Restore Selected Backup", false);
            btnRestoreBackup.Size = new Size(176, 28);
            btnRestoreBackup.Location = new Point(304, 106);
            btnRestoreBackup.Click += (s, e) => RestoreSelectedBackup();

            Button btnCaptureBaseline = Theme.CreateButton("Capture Baseline", false);
            btnCaptureBaseline.Size = new Size(136, 30);
            btnCaptureBaseline.Location = new Point(14, 144);
            btnCaptureBaseline.Click += (s, e) => {
                if (MessageBox.Show("Replace the original baseline with the current Windows settings? This changes what Restore Original will restore.", "Confirm baseline replacement", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                BaselineSnapshot snap = ConfigStore.EnsureBaselineCaptured(true);
                UpdateBaselineLabel();
                ShowNote(snap != null, snap != null ? "Captured current Windows settings as baseline." : "Baseline capture failed.");
            };

            Button btnRestoreOriginal = Theme.CreateButton("Restore Original Windows Settings", false);
            btnRestoreOriginal.Size = new Size(236, 30);
            btnRestoreOriginal.Location = new Point(158, 144);
            btnRestoreOriginal.Click += async (s, e) => {
                DialogResult ans = MessageBox.Show(
                    "Restore ONLY the Windows settings captured in original_baseline.json (power scheme, power mode overlay, display Hz, Game Mode, GameDVR, notification sound, autostart)?\r\n\r\nSecurity, drivers, WSL, Docker and Ollama are never touched.",
                    "Confirm Baseline Restore", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (ans != DialogResult.Yes) return;
                btnRestoreOriginal.Enabled = false;
                SwitchResult res = await BackendBridge.RestoreOriginalWindowsSettingsAsync();
                btnRestoreOriginal.Enabled = true;
                ShowNote(res.Success, res.Message);
                if (_onConfigSaved != null) _onConfigSaved();
            };

            lblBaselineStatus = new Label { Text = "", ForeColor = Theme.TextMuted, Font = Theme.FontSmall, Location = new Point(14, 180), Size = new Size(630, 20) };
            lblSettingsNote = new Label { Text = "", ForeColor = Theme.AccentBright, Font = Theme.FontSmall, Dock = DockStyle.Top, Height = 22 };

            sysCard.Controls.AddRange(new Control[] {
                cmbBackups, btnRestoreBackup, btnCaptureBaseline, btnRestoreOriginal, lblBaselineStatus
            });
            root.Controls.Add(sysCard);
            root.Controls.Add(lblSettingsNote);

            Controls.Add(root);
        }

        private ComboBox AddLabeledCombo(Panel parent, string labelText, int x, int y, object[] items) {
            Label lbl = new Label { Text = labelText, ForeColor = Theme.TextSecondary, Location = new Point(x, y + 4), AutoSize = true };
            ComboBox cb = Theme.CreateComboBox();
            cb.Items.AddRange(items);
            cb.Location = new Point(x + 112, y);
            cb.Size = new Size(165, 26);
            parent.Controls.Add(lbl);
            parent.Controls.Add(cb);
            return cb;
        }

        private ComboBox AddSleepCombo(Panel parent, int x, int y) {
            Label label = new Label {
                Text = "Sleep after:",
                ForeColor = Theme.TextSecondary,
                Location = new Point(x, y + 4),
                AutoSize = true
            };
            ComboBox combo = Theme.CreateComboBox();
            combo.Items.AddRange(new object[] {
                "Keep current", "Never", "1 minute", "5 minutes", "15 minutes",
                "15 seconds (experimental)",
                "30 minutes", "60 minutes", "120 minutes"
            });
            combo.Location = new Point(x + 112, y);
            combo.Size = new Size(165, 26);
            parent.Controls.Add(label);
            parent.Controls.Add(combo);
            return combo;
        }

        private static void SelectSleep(ComboBox combo, int? minutes, int seconds) {
            string value = seconds == 15 ? "15 seconds (experimental)" : !minutes.HasValue ? "Keep current" :
                minutes.Value == 0 ? "Never" : minutes.Value + (minutes.Value == 1 ? " minute" : " minutes");
            if (!combo.Items.Contains(value) && minutes.HasValue) combo.Items.Add(value);
            combo.SelectedItem = value;
        }

        private static int? ParseSleep(ComboBox combo) {
            string selected = Convert.ToString(combo.SelectedItem);
            if (string.IsNullOrEmpty(selected) || selected == "Keep current") return null;
            if (selected == "Never") return 0;
            if (selected == "15 seconds (experimental)") return null;
            string first = selected.Split(' ')[0];
            int minutes;
            if (!int.TryParse(first, out minutes) || minutes < 0 || minutes > 1440) return null;
            return minutes;
        }

        private ComboBox AddHzCombo(Panel parent, string labelText, int x, int y) {
            Label lbl = new Label { Text = labelText, ForeColor = Theme.TextSecondary, Location = new Point(x, y + 4), AutoSize = true };
            ComboBox cb = Theme.CreateComboBox();
            PopulateHzItems(cb);
            cb.Location = new Point(x + 112, y);
            cb.Size = new Size(165, 26);
            parent.Controls.Add(lbl);
            parent.Controls.Add(cb);
            return cb;
        }

        private void PopulateHzItems(ComboBox cb) {
            cb.Items.Clear();
            cb.Items.Add("Keep current (0)");
            if (_caps != null && _caps.SupportedRefreshRatesHz != null) {
                for (int i = 0; i < _caps.SupportedRefreshRatesHz.Count; i++) {
                    cb.Items.Add(_caps.SupportedRefreshRatesHz[i] + " Hz");
                }
            }
        }

        private static void SelectHz(ComboBox cb, int hz) {
            if (hz <= 0) {
                cb.SelectedIndex = 0;
                return;
            }
            string target = hz + " Hz";
            for (int i = 0; i < cb.Items.Count; i++) {
                if (string.Equals(cb.Items[i].ToString(), target, StringComparison.OrdinalIgnoreCase)) {
                    cb.SelectedIndex = i;
                    return;
                }
            }
            cb.SelectedIndex = 0;
        }

        private static int ParseHz(ComboBox cb) {
            if (cb.SelectedItem == null) return 0;
            string s = cb.SelectedItem.ToString();
            if (s.StartsWith("Keep", StringComparison.OrdinalIgnoreCase)) return 0;
            string digits = s.Replace("Hz", "").Trim();
            int val;
            return int.TryParse(digits, out val) ? val : 0;
        }

        public void Reload() {
            AppConfig cfg = ConfigStore.LoadConfig();
            LoadSelectedProfileFields();

            CustomPowerPreferenceConfig cp = cfg.customPowerPreference ?? new CustomPowerPreferenceConfig();
            cmbCustomAcPower.SelectedItem = cp.acPowerMode;
            cmbCustomDcPower.SelectedItem = cp.dcPowerMode;
            SelectHz(cmbCustomAcHz, cp.acRefreshRateHz);
            SelectHz(cmbCustomDcHz, cp.dcRefreshRateHz);

            txtGamingApps.Text = cfg.gamingCloseApprovedApps != null ? string.Join(", ", cfg.gamingCloseApprovedApps) : "";
            chkPromptGamingApps.Checked = cfg.promptBeforeClosingGamingApps;

            chkAutostart.Checked = ConfigStore.IsAutostartEnabled() || cfg.autostartWithWindows;
            chkStartMinimized.Checked = cfg.startMinimized;
            chkMinToTray.Checked = cfg.minimizeToTray;

            RefreshBackupDropdown();
            UpdateBaselineLabel();
        }

        private void LoadSelectedProfileFields() {
            AppConfig cfg = ConfigStore.LoadConfig();
            string key = cmbProfileEdit.SelectedItem != null ? cmbProfileEdit.SelectedItem.ToString() : ProfileNames.Everyday;
            ProfileDefinition def = null;
            if (!cfg.profiles.TryGetValue(key, out def) || def == null) return;

            PowerSourceProfileSettings ac = def.ac ?? new PowerSourceProfileSettings();
            PowerSourceProfileSettings dc = def.dc ?? new PowerSourceProfileSettings();

            cmbAcPower.SelectedItem = PowerPreferenceNames.Normalize(ac.powerMode);
            cmbDcPower.SelectedItem = PowerPreferenceNames.Normalize(dc.powerMode);
            SelectHz(cmbAcHz, ac.refreshRateHz);
            SelectSleep(cmbAcSleep, ac.sleepAfterMinutes, ac.sleepAfterSeconds);
            SelectHz(cmbDcHz, dc.refreshRateHz);
            SelectSleep(cmbDcSleep, dc.sleepAfterMinutes, dc.sleepAfterSeconds);
            cmbAcNotif.SelectedItem = ac.notifications == "FocusAssist" ? "FocusAssist" : "Normal";
            cmbDcNotif.SelectedItem = dc.notifications == "FocusAssist" ? "FocusAssist" : "Normal";
            chkAcGameMode.Checked = ac.gameMode != 0;
            chkDcGameMode.Checked = dc.gameMode != 0;
            chkAcSuppressDvr.Checked = ac.gameDVR == 0;
            chkDcSuppressDvr.Checked = dc.gameDVR == 0;
        }

        private void SaveSelectedProfileFields() {
            if (Convert.ToString(cmbAcSleep.SelectedItem) == "15 seconds (experimental)" ||
                Convert.ToString(cmbDcSleep.SelectedItem) == "15 seconds (experimental)") {
                if (MessageBox.Show(
                    "EXPERIMENTAL: This will put the laptop to sleep after only 15 seconds without mouse or keyboard activity. It can interrupt reading, downloads, games, remote sessions and unsaved work. It works only while ModeSwitch is running.\r\n\r\nEnable this setting?",
                    "Confirm 15-second idle sleep", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;
            }
            AppConfig cfg = ConfigStore.LoadConfig();
            string key = cmbProfileEdit.SelectedItem != null ? cmbProfileEdit.SelectedItem.ToString() : ProfileNames.Everyday;
            ProfileDefinition def = cfg.profiles[key];

            def.ac = new PowerSourceProfileSettings {
                powerMode = cmbAcPower.SelectedItem != null ? cmbAcPower.SelectedItem.ToString() : PowerPreferenceNames.Balanced,
                refreshRateHz = ParseHz(cmbAcHz),
                sleepAfterMinutes = ParseSleep(cmbAcSleep),
                sleepAfterSeconds = Convert.ToString(cmbAcSleep.SelectedItem) == "15 seconds (experimental)" ? 15 : 0,
                notifications = cmbAcNotif.SelectedItem != null ? cmbAcNotif.SelectedItem.ToString() : "Normal",
                gameMode = chkAcGameMode.Checked ? 1 : 0,
                gameDVR = chkAcSuppressDvr.Checked ? 0 : 1
            };
            def.dc = new PowerSourceProfileSettings {
                powerMode = cmbDcPower.SelectedItem != null ? cmbDcPower.SelectedItem.ToString() : PowerPreferenceNames.BatterySaver,
                refreshRateHz = ParseHz(cmbDcHz),
                sleepAfterMinutes = ParseSleep(cmbDcSleep),
                sleepAfterSeconds = Convert.ToString(cmbDcSleep.SelectedItem) == "15 seconds (experimental)" ? 15 : 0,
                notifications = cmbDcNotif.SelectedItem != null ? cmbDcNotif.SelectedItem.ToString() : "Normal",
                gameMode = chkDcGameMode.Checked ? 1 : 0,
                gameDVR = chkDcSuppressDvr.Checked ? 0 : 1
            };

            bool ok = ConfigStore.SaveConfig(cfg, true, "profile_" + key.ToLowerInvariant());
            ShowNote(ok, ok ? "Saved AC/DC configuration for " + key + "." : "Failed to save profile settings.");
            if (ok && _onConfigSaved != null) _onConfigSaved();
        }

        private void SaveGeneralAndCustomSettings() {
            AppConfig cfg = ConfigStore.LoadConfig();
            cfg.customPowerPreference.acPowerMode = cmbCustomAcPower.SelectedItem != null ? cmbCustomAcPower.SelectedItem.ToString() : PowerPreferenceNames.Performance;
            cfg.customPowerPreference.dcPowerMode = cmbCustomDcPower.SelectedItem != null ? cmbCustomDcPower.SelectedItem.ToString() : PowerPreferenceNames.BatterySaver;
            cfg.customPowerPreference.acRefreshRateHz = ParseHz(cmbCustomAcHz);
            cfg.customPowerPreference.dcRefreshRateHz = ParseHz(cmbCustomDcHz);

            List<string> apps = new List<string>();
            string[] parts = (txtGamingApps.Text ?? "").Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++) {
                string clean = parts[i].Trim();
                if (!string.IsNullOrEmpty(clean)) apps.Add(clean);
            }
            cfg.gamingCloseApprovedApps = apps;
            cfg.promptBeforeClosingGamingApps = chkPromptGamingApps.Checked;

            string autoErr;
            bool autoOk = ConfigStore.SetAutostart(chkAutostart.Checked, out autoErr);
            cfg.autostartWithWindows = autoOk ? chkAutostart.Checked : ConfigStore.IsAutostartEnabled();
            cfg.startMinimized = chkStartMinimized.Checked;
            cfg.minimizeToTray = chkMinToTray.Checked;

            bool ok = ConfigStore.SaveConfig(cfg, true, "preferences");
            RefreshBackupDropdown();
            if (!autoOk) {
                ShowNote(false, "Saved JSON, but startup registry failed: " + autoErr);
            } else {
                ShowNote(ok, ok ? "All preferences and custom power settings saved." : "Could not save config.json.");
            }
            if (ok && _onConfigSaved != null) _onConfigSaved();
        }

        private void RefreshBackupDropdown() {
            cmbBackups.Items.Clear();
            List<string> list = ConfigStore.ListConfigBackups();
            for (int i = 0; i < list.Count; i++) {
                cmbBackups.Items.Add(list[i]);
            }
            if (cmbBackups.Items.Count > 0) cmbBackups.SelectedIndex = 0;
        }

        private void RestoreSelectedBackup() {
            if (cmbBackups.SelectedItem == null) {
                ShowNote(false, "Select a configuration backup first.");
                return;
            }
            string file = cmbBackups.SelectedItem.ToString();
            string msg;
            bool ok = ConfigStore.RestoreConfigBackup(file, out msg);
            if (ok) {
                Reload();
                if (_onConfigSaved != null) _onConfigSaved();
            }
            ShowNote(ok, msg);
        }

        private void UpdateBaselineLabel() {
            BaselineSnapshot snap = ConfigStore.LoadBaseline();
            lblBaselineStatus.Text = snap == null
                ? "Original baseline: Not yet captured (will auto-capture on first switch)."
                : string.Format("Baseline captured {0} · {1}x{2}@{3}Hz · Overlay {4}",
                    snap.recordedAt, snap.displayWidth, snap.displayHeight, snap.displayRefreshRateHz,
                    NativeSystem.MapOverlayToLabel(ParseGuidSafe(snap.activeOverlayGuid)));
        }

        private static Guid ParseGuidSafe(string value) {
            Guid g;
            return Guid.TryParse(value, out g) ? g : Guid.Empty;
        }

        private void OpenLogFile() {
            try {
                if (!File.Exists(ConfigStore.LogPath)) {
                    ShowNote(false, "Log file does not exist yet: " + ConfigStore.LogPath);
                    return;
                }
                Process.Start(new ProcessStartInfo { FileName = ConfigStore.LogPath, UseShellExecute = true });
            } catch (Exception ex) {
                ShowNote(false, "Could not open log: " + ex.Message);
            }
        }

        private void ShowNote(bool ok, string text) {
            lblSettingsNote.ForeColor = ok ? Theme.AccentBright : Theme.Warning;
            lblSettingsNote.Text = text ?? "";
            if (_onOperationMessage != null) _onOperationMessage(ok, text);
        }
    }
}
