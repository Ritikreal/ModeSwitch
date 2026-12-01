using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ModeSwitch {
    public class AutomationPanel : InvisibleScrollPanel {
        private Label lblAutoStatus;
        private Button btnPauseResume;
        private Button btnClearOverride;
        private CheckBox chkEnabled;
        private CheckBox chkReapplyOnPower;
        private CheckBox chkSwitchOnCharger;
        private ComboBox cmbAcProfile;
        private ComboBox cmbDcProfile;
        private CheckBox chkBatteryLow;
        private NumericUpDown numBatteryPct;
        private ComboBox cmbBatteryProfile;
        private CheckBox chkRestoreOnAppExit;
        private CheckBox chkPauseOnManual;
        private ListView lvRules;
        private ComboBox cmbProcessPick;
        private TextBox txtRuleName;
        private ComboBox cmbRuleProfile;
        private CheckBox chkRuleRestore;
        private Button btnAddRule;
        private Button btnToggleRule;
        private Button btnRemoveRule;
        private Button btnRefreshProcs;
        private Button btnSave;
        private Label lblSaveNote;

        private readonly AutomationService _automation;
        private List<AppRule> _workingRules = new List<AppRule>();

        public AutomationPanel(AutomationService automation) {
            _automation = automation;
            BackColor = Theme.Canvas;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            BuildUi();
            LoadFromConfig();
        }

        private void BuildUi() {
            TableLayoutPanel root = new TableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                BackColor = Theme.Canvas,
                Padding = new Padding(0, 4, 0, 12)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            Label pageTitle = Theme.CreateSectionTitle("Automation");
            pageTitle.Margin = new Padding(0, 8, 0, 4);
            root.Controls.Add(pageTitle);
            Label pageSubtitle = Theme.CreateMutedLabel("Manage charger, battery and application rules");
            pageSubtitle.Margin = new Padding(0, 0, 0, 12);
            root.Controls.Add(pageSubtitle);

            // Status & Override Card
            Panel statusCard = Theme.CreateCardPanel();
            statusCard.Dock = DockStyle.Top;
            statusCard.Height = 76;
            statusCard.Margin = new Padding(0, 0, 0, 10);

            Label statusTitle = Theme.CreateSectionTitle("Automation State & Manual Override");
            statusTitle.Location = new Point(14, 10);
            lblAutoStatus = new Label { Text = "Checking automation state...", Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(14, 34), Size = new Size(420, 28), AutoEllipsis = true };

            btnPauseResume = Theme.CreateButton("Pause", false);
            btnPauseResume.Size = new Size(92, 30);
            btnPauseResume.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnPauseResume.Location = new Point(statusCard.Width - 216, 22);
            btnPauseResume.Click += (s, e) => {
                AutomationStatusSnapshot snap = _automation.GetSnapshot();
                _automation.SetPaused(!snap.IsPaused);
            };

            btnClearOverride = Theme.CreateButton("Clear Override", false);
            btnClearOverride.Size = new Size(106, 30);
            btnClearOverride.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnClearOverride.Location = new Point(statusCard.Width - 118, 22);
            btnClearOverride.Click += (s, e) => _automation.ClearManualOverride();

            statusCard.Resize += (s, e) => {
                btnClearOverride.Left = statusCard.ClientSize.Width - btnClearOverride.Width - 12;
                btnPauseResume.Left = btnClearOverride.Left - btnPauseResume.Width - 6;
            };
            statusCard.Controls.Add(statusTitle);
            statusCard.Controls.Add(lblAutoStatus);
            statusCard.Controls.Add(btnPauseResume);
            statusCard.Controls.Add(btnClearOverride);
            root.Controls.Add(statusCard);

            // Power & Battery Automation Card
            Panel powerCard = Theme.CreateCardPanel();
            powerCard.Dock = DockStyle.Top;
            powerCard.Height = 218;
            powerCard.Margin = new Padding(0, 0, 0, 10);

            Label pTitle = Theme.CreateSectionTitle("Charger & Battery Rules");
            pTitle.Location = new Point(14, 10);
            powerCard.Controls.Add(pTitle);

            chkEnabled = new CheckBox { Text = "Enable automatic switching & power-source monitoring", ForeColor = Theme.TextPrimary, Location = new Point(14, 38), AutoSize = true };
            chkReapplyOnPower = new CheckBox { Text = "Reapply current profile's AC/DC power & refresh config on charger change", ForeColor = Theme.TextPrimary, Location = new Point(14, 62), AutoSize = true };
            chkSwitchOnCharger = new CheckBox { Text = "Switch profile on charger connect / disconnect:", ForeColor = Theme.TextPrimary, Location = new Point(14, 88), AutoSize = true };

            Label lblAc = new Label { Text = "AC:", ForeColor = Theme.TextSecondary, Location = new Point(310, 90), AutoSize = true };
            cmbAcProfile = Theme.CreateComboBox();
            cmbAcProfile.Items.AddRange(ProfileNames.All);
            cmbAcProfile.Location = new Point(340, 86);
            cmbAcProfile.Size = new Size(110, 26);

            Label lblDc = new Label { Text = "DC:", ForeColor = Theme.TextSecondary, Location = new Point(462, 90), AutoSize = true };
            cmbDcProfile = Theme.CreateComboBox();
            cmbDcProfile.Items.AddRange(ProfileNames.All);
            cmbDcProfile.Location = new Point(494, 86);
            cmbDcProfile.Size = new Size(110, 26);

            chkBatteryLow = new CheckBox { Text = "Battery at or below", ForeColor = Theme.TextPrimary, Location = new Point(14, 118), AutoSize = true };
            numBatteryPct = new NumericUpDown { Minimum = 5, Maximum = 95, Value = 20, BackColor = Theme.SurfaceAlt, ForeColor = Theme.TextPrimary, Location = new Point(150, 116), Size = new Size(56, 24) };
            Label lblPctSwitch = new Label { Text = "% switch to:", ForeColor = Theme.TextSecondary, Location = new Point(214, 120), AutoSize = true };
            cmbBatteryProfile = Theme.CreateComboBox();
            cmbBatteryProfile.Items.AddRange(ProfileNames.All);
            cmbBatteryProfile.Location = new Point(302, 116);
            cmbBatteryProfile.Size = new Size(118, 26);

            chkRestoreOnAppExit = new CheckBox { Text = "Restore previous profile when triggered app closes", ForeColor = Theme.TextPrimary, Location = new Point(14, 150), AutoSize = true };
            chkPauseOnManual = new CheckBox { Text = "Pause active rule when I switch manually", ForeColor = Theme.TextPrimary, Location = new Point(14, 176), AutoSize = true };

            powerCard.Controls.AddRange(new Control[] {
                chkEnabled, chkReapplyOnPower, chkSwitchOnCharger, lblAc, cmbAcProfile, lblDc, cmbDcProfile,
                chkBatteryLow, numBatteryPct, lblPctSwitch, cmbBatteryProfile, chkRestoreOnAppExit, chkPauseOnManual
            });
            root.Controls.Add(powerCard);

            // Application Rules Card
            Panel rulesCard = Theme.CreateCardPanel();
            rulesCard.Dock = DockStyle.Top;
            rulesCard.Height = 264;
            rulesCard.Margin = new Padding(0, 0, 0, 10);

            Label rTitle = Theme.CreateSectionTitle("Application Process Rules");
            rTitle.Location = new Point(14, 10);
            rulesCard.Controls.Add(rTitle);

            lvRules = new ListView {
                View = View.Details,
                FullRowSelect = true,
                GridLines = false,
                BackColor = Theme.SurfaceAlt,
                ForeColor = Theme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(14, 38),
                Size = new Size(640, 120),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            lvRules.OwnerDraw = true;
            lvRules.DrawColumnHeader += (sender, e) => {
                using (var b = new SolidBrush(Theme.SurfaceAlt)) e.Graphics.FillRectangle(b, e.Bounds);
                TextRenderer.DrawText(e.Graphics, e.Header.Text, Theme.FontBody, e.Bounds, Theme.TextPrimary, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
            lvRules.DrawItem += (sender, e) => { if (lvRules.View != View.Details) e.DrawDefault = true; };
            lvRules.DrawSubItem += (sender, e) => {
                using (var b = new SolidBrush(e.Item.Selected ? Theme.AccentBg : Theme.SurfaceAlt)) e.Graphics.FillRectangle(b,e.Bounds);
                TextRenderer.DrawText(e.Graphics,e.SubItem.Text,Theme.FontBody,e.Bounds,Theme.TextPrimary,TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
            lvRules.Columns.Add("State", 64);
            lvRules.Columns.Add("Label", 150);
            lvRules.Columns.Add("Process", 150);
            lvRules.Columns.Add("Target Profile", 120);
            lvRules.Columns.Add("Restore Exit", 95);
            // Fill the entire native header with real owner-drawn columns.
            Action fitRuleColumns = () => {
                int width = Math.Max(0, lvRules.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
                int[] weights = { 12, 22, 25, 23, 18 };
                int used = 0;
                for (int i = 0; i < 4; i++) {
                    lvRules.Columns[i].Width = width * weights[i] / 100;
                    used += lvRules.Columns[i].Width;
                }
                lvRules.Columns[4].Width = Math.Max(0, lvRules.ClientSize.Width - used);
            };
            lvRules.Resize += (sender, e) => fitRuleColumns();
            lvRules.HandleCreated += (sender, e) => fitRuleColumns();
            rulesCard.Controls.Add(lvRules);
            fitRuleColumns();

            Label lblProc = Theme.CreateMutedLabel("Process (without .exe):");
            lblProc.Location = new Point(14, 168);
            cmbProcessPick = new ThemedComboBox {
                DropDownStyle = ComboBoxStyle.DropDown,
                FlatStyle = FlatStyle.Flat,
                BackColor = Theme.SurfaceAlt,
                ForeColor = Theme.TextPrimary,
                Font = Theme.FontBody,
                Location = new Point(14, 186),
                Size = new Size(165, 26)
            };

            btnRefreshProcs = Theme.CreateButton("Scan", false);
            btnRefreshProcs.Size = new Size(56, 26);
            btnRefreshProcs.Location = new Point(184, 186);
            btnRefreshProcs.Click += (s, e) => PopulateRunningProcesses();

            Label lblRuleLabel = Theme.CreateMutedLabel("Label:");
            lblRuleLabel.Location = new Point(248, 168);
            txtRuleName = Theme.CreateTextBox();
            txtRuleName.Location = new Point(248, 186);
            txtRuleName.Size = new Size(130, 26);

            Label lblTarget = Theme.CreateMutedLabel("Target Profile:");
            lblTarget.Location = new Point(386, 168);
            cmbRuleProfile = Theme.CreateComboBox();
            cmbRuleProfile.Items.AddRange(ProfileNames.All);
            cmbRuleProfile.SelectedItem = ProfileNames.Gaming;
            cmbRuleProfile.Location = new Point(386, 186);
            cmbRuleProfile.Size = new Size(112, 26);

            chkRuleRestore = new CheckBox { Text = "Restore on exit", Checked = true, ForeColor = Theme.TextPrimary, Location = new Point(506, 188), AutoSize = true };

            btnAddRule = Theme.CreateButton("Add Rule", true);
            btnAddRule.Size = new Size(92, 28);
            btnAddRule.Location = new Point(14, 224);
            btnAddRule.Click += (s, e) => AddRuleFromInputs();

            btnToggleRule = Theme.CreateButton("Toggle Selected", false);
            btnToggleRule.Size = new Size(122, 28);
            btnToggleRule.Location = new Point(114, 224);
            btnToggleRule.Click += (s, e) => ToggleSelectedRule();

            btnRemoveRule = Theme.CreateButton("Remove Selected", false);
            btnRemoveRule.Size = new Size(130, 28);
            btnRemoveRule.Location = new Point(244, 224);
            btnRemoveRule.Click += (s, e) => RemoveSelectedRule();

            rulesCard.Controls.AddRange(new Control[] {
                lblProc, cmbProcessPick, btnRefreshProcs, lblRuleLabel, txtRuleName, lblTarget, cmbRuleProfile,
                chkRuleRestore, btnAddRule, btnToggleRule, btnRemoveRule
            });
            root.Controls.Add(rulesCard);

            // Save Row
            Panel saveRow = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Theme.Canvas };
            btnSave = Theme.CreateButton("Save Automation Settings", true);
            btnSave.Size = new Size(195, 34);
            btnSave.Location = new Point(0, 2);
            btnSave.Click += (s, e) => SaveToConfig();

            lblSaveNote = new Label { Text = "", ForeColor = Theme.AccentBright, Font = Theme.FontSmall, Location = new Point(208, 10), AutoSize = true };
            saveRow.Controls.Add(btnSave);
            saveRow.Controls.Add(lblSaveNote);
            root.Controls.Add(saveRow);

            Controls.Add(root);
            PopulateRunningProcesses();
        }

        private void PopulateRunningProcesses() {
            string currentText = cmbProcessPick.Text;
            cmbProcessPick.Items.Clear();
            List<string> procs = new List<string>(NativeSystem.GetRunningProcessNames());
            procs.Sort(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < procs.Count; i++) {
                cmbProcessPick.Items.Add(procs[i]);
            }
            cmbProcessPick.Text = currentText;
        }

        public void LoadFromConfig() {
            AppConfig cfg = ConfigStore.LoadConfig();
            AutomationConfig a = cfg.automation ?? new AutomationConfig();
            chkEnabled.Checked = a.enabled;
            chkReapplyOnPower.Checked = a.reapplyOnPowerSourceChange;
            chkSwitchOnCharger.Checked = a.switchOnChargerChange;
            cmbAcProfile.SelectedItem = ProfileNames.Normalize(a.acProfile) ?? ProfileNames.Everyday;
            cmbDcProfile.SelectedItem = ProfileNames.Normalize(a.dcProfile) ?? ProfileNames.Everyday;
            chkBatteryLow.Checked = a.batteryLowEnabled;
            numBatteryPct.Value = Math.Max(5, Math.Min(95, a.batteryLowThreshold));
            cmbBatteryProfile.SelectedItem = ProfileNames.Normalize(a.batteryLowProfile) ?? ProfileNames.Everyday;
            chkRestoreOnAppExit.Checked = a.restorePreviousOnAppExit;
            chkPauseOnManual.Checked = a.pauseOnManualOverride;

            _workingRules = new List<AppRule>();
            if (cfg.appRules != null) {
                for (int i = 0; i < cfg.appRules.Count; i++) {
                    AppRule r = cfg.appRules[i];
                    if (r != null) {
                        _workingRules.Add(new AppRule {
                            name = r.name,
                            processName = r.processName,
                            targetProfile = r.targetProfile,
                            restoreOnExit = r.restoreOnExit,
                            enabled = r.enabled
                        });
                    }
                }
            }
            RefreshRulesList();
            if (_automation != null) UpdateStatus(_automation.GetSnapshot());
        }

        private void RefreshRulesList() {
            lvRules.Items.Clear();
            for (int i = 0; i < _workingRules.Count; i++) {
                AppRule r = _workingRules[i];
                ListViewItem item = new ListViewItem(r.enabled ? "Active" : "Off");
                item.SubItems.Add(string.IsNullOrWhiteSpace(r.name) ? r.processName : r.name);
                item.SubItems.Add(r.processName);
                item.SubItems.Add(r.targetProfile);
                item.SubItems.Add(r.restoreOnExit ? "Yes" : "No");
                lvRules.Items.Add(item);
            }
        }

        private void AddRuleFromInputs() {
            string proc = (cmbProcessPick.Text ?? "").Trim();
            if (proc.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) proc = proc.Substring(0, proc.Length - 4);
            if (string.IsNullOrWhiteSpace(proc)) {
                lblSaveNote.ForeColor = Theme.Warning;
                lblSaveNote.Text = "Enter a valid process name (e.g. Code or steam).";
                return;
            }
            string label = string.IsNullOrWhiteSpace(txtRuleName.Text) ? proc : txtRuleName.Text.Trim();
            string target = cmbRuleProfile.SelectedItem != null ? cmbRuleProfile.SelectedItem.ToString() : ProfileNames.Gaming;

            _workingRules.Add(new AppRule {
                name = label,
                processName = proc,
                targetProfile = target,
                restoreOnExit = chkRuleRestore.Checked,
                enabled = true
            });
            txtRuleName.Text = "";
            cmbProcessPick.Text = "";
            RefreshRulesList();
            lblSaveNote.ForeColor = Theme.AccentBright;
            lblSaveNote.Text = "Rule added. Click 'Save Automation Settings' to persist.";
        }

        private void ToggleSelectedRule() {
            if (lvRules.SelectedIndices.Count == 0) return;
            int idx = lvRules.SelectedIndices[0];
            _workingRules[idx].enabled = !_workingRules[idx].enabled;
            RefreshRulesList();
        }

        private void RemoveSelectedRule() {
            if (lvRules.SelectedIndices.Count == 0) return;
            int idx = lvRules.SelectedIndices[0];
            _workingRules.RemoveAt(idx);
            RefreshRulesList();
        }

        private void SaveToConfig() {
            AppConfig cfg = ConfigStore.LoadConfig();
            cfg.automation.enabled = chkEnabled.Checked;
            cfg.automation.reapplyOnPowerSourceChange = chkReapplyOnPower.Checked;
            cfg.automation.switchOnChargerChange = chkSwitchOnCharger.Checked;
            cfg.automation.acProfile = cmbAcProfile.SelectedItem != null ? cmbAcProfile.SelectedItem.ToString() : ProfileNames.Everyday;
            cfg.automation.dcProfile = cmbDcProfile.SelectedItem != null ? cmbDcProfile.SelectedItem.ToString() : ProfileNames.Everyday;
            cfg.automation.batteryLowEnabled = chkBatteryLow.Checked;
            cfg.automation.batteryLowThreshold = (int)numBatteryPct.Value;
            cfg.automation.batteryLowProfile = cmbBatteryProfile.SelectedItem != null ? cmbBatteryProfile.SelectedItem.ToString() : ProfileNames.Everyday;
            cfg.automation.restorePreviousOnAppExit = chkRestoreOnAppExit.Checked;
            cfg.automation.pauseOnManualOverride = chkPauseOnManual.Checked;
            cfg.appRules = _workingRules;

            if (ConfigStore.SaveConfig(cfg, true, "automation")) {
                lblSaveNote.ForeColor = Theme.AccentBright;
                lblSaveNote.Text = "Automation settings saved.";
                if (_automation != null) _automation.TriggerEvaluate();
            } else {
                lblSaveNote.ForeColor = Theme.Danger;
                lblSaveNote.Text = "Failed to save config.json.";
            }
        }

        public void UpdateStatus(AutomationStatusSnapshot snap) {
            if (snap == null) return;
            string returnNote = !string.IsNullOrEmpty(snap.AutoReturnProfile)
                ? " · Return profile on exit: " + snap.AutoReturnProfile
                : "";
            lblAutoStatus.Text = string.Format("Status: {0}{1}", snap.ActiveRuleReason, returnNote);
            lblAutoStatus.ForeColor = snap.IsManualOverrideActive ? Theme.Warning : (snap.IsPaused ? Theme.TextMuted : Theme.AccentBright);
            btnPauseResume.Text = snap.IsPaused ? "Resume" : "Pause";
            btnClearOverride.Enabled = snap.IsManualOverrideActive;
        }
    }
}
