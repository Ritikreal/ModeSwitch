using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ModeSwitch {
    public class MainForm : Form {
        private readonly bool _startMinimized;
        private HardwareCapabilities _caps = new HardwareCapabilities();
        private AutomationService _automation;
        private IdleSleepService _idleSleep;
        private SystemMetrics _lastMetrics;
        private Label _compactRam;
        private Label _compactBattery;
        private ProgressBar _compactRamBar;
        private MemoryHistoryGraph _memoryGraph;
        private System.Windows.Forms.Timer _awakeTimer;
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern uint SetThreadExecutionState(uint flags);
        private ComboBox _memoryPolicy;
        private ComboBox _memoryInterval, _memoryThreshold;
        private bool _memoryBusy;
        private DateTime _lastMemoryAttempt = DateTime.UtcNow;
        private Button _compactClean;

        private Label lblHeaderSummary;
        private Button btnRestorePrev;
        private Button btnQuickAuto;

        private Button tabProfiles, tabDashboard, tabAutomation, tabSettings;
        private Panel contentHost;
        private Panel pageProfiles;
        private DashboardPanel pageDashboard;
        private Panel pageMemory;
        private Button tabMemory;
        private Label memoryDetail;
        private MemoryHistoryGraph detailGraph;
        private AutomationPanel pageAutomation;
        private SettingsPanel pageSettings;

        private ProfileCard cardEveryday, cardGaming, cardDevelopment, cardCustom;
        private Button btnPowEfficiency, btnPowBalanced, btnPowPerf, btnPowCustom;
        private FlowLayoutPanel hzFlow;
        private Label lblStatus;

        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private ToolStripMenuItem trayEveryday, trayGaming, trayDev, trayCustom;
        private ToolStripMenuItem trayPowerMenu, trayHzMenu, trayAutoToggle;
        private Icon currentIcon;

        private bool _isSwitching;
        private bool _detailed;
        private TableLayoutPanel _shell;
        private Panel _navigation;
        private TableLayoutPanel _workspace;
        private FlowLayoutPanel _navFlow;
        private Button _viewToggle;
        private Control _powerSection, _displaySection;
        private Size _compactSize, _detailedSize;
        private float _uiScale = 1f;
        private Panel _header;
        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            try { int dark = Theme.IsLight ? 0 : 1; DwmSetWindowAttribute(Handle, 20, ref dark, 4); } catch { }
        }
        private ComboBox _appearance;
        private static string ReadAppearance() {
            try { return Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\ModeSwitch", "Appearance", "Dark")); } catch { return "Dark"; }
        }
        private bool _minimizeToTray = true;
        private bool _allowCloseExit;

        public MainForm() : this(false) { }

        public MainForm(bool startMinimized) {
            _startMinimized = startMinimized;
            Theme.ApplyAppearance(ReadAppearance());
            InitializeComponent();
            SetupTray();
            _automation = new AutomationService(
                this,
                OnAutomationStatusChanged,
                OnAutomationSwitchedProfile,
                OnMetricsUpdated);

            _idleSleep = new IdleSleepService(message => {
                if (!IsDisposed && IsHandleCreated) BeginInvoke(new Action(() => SetFooterStatus(message, Theme.Warning)));
            });
            _idleSleep.SetUiRestart(() => {
                if (!IsDisposed && IsHandleCreated)
                    BeginInvoke(new Action(() => _idleSleep.RestartAfterAttempt()));
            });
            BuildAuxiliaryTabs();
            SelectTab("Profiles");
            SetDetailedView(false);
            LoadInitialStateAsync();
        }

        private void InitializeComponent() {
            Text = "ModeSwitch";
            Size = new Size(1100, 720);
            MinimumSize = new Size(760, 560);
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Canvas;
            ForeColor = Theme.TextPrimary;
            Font = Theme.FontBody;
            DoubleBuffered = true;
            KeyPreview = true;
            KeyDown += async (sender, e) => {
                if (!e.Control || !e.Shift || e.Alt) return;
                string profile = e.KeyCode == Keys.D1 ? ProfileNames.Everyday : e.KeyCode == Keys.D2 ? ProfileNames.Gaming : e.KeyCode == Keys.D3 ? ProfileNames.Development : e.KeyCode == Keys.D4 ? ProfileNames.Custom : null;
                if (profile == null) return;
                e.SuppressKeyPress = true;
                await SwitchProfileAsync(profile, false);
            };

            string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "everyday.ico");
            if (File.Exists(iconPath)) {
                try { currentIcon = new Icon(iconPath); Icon = currentIcon; } catch { }
            }

            TableLayoutPanel root = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = Theme.Canvas,
                Padding = new Padding(20, 16, 20, 14)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            Controls.Add(root);
            _shell = root;

            // Header
            Panel header = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Canvas };
            Label eyebrow = new Label { Text = "MODESWITCH", Font = Theme.FontEyebrow, ForeColor = Theme.Accent, Location = new Point(0, 0), AutoSize = true };
            Label title = new Label { Text = "Your workspace", Font = Theme.FontTitle, ForeColor = Theme.TextPrimary, Location = new Point(-2, 16), AutoSize = true };
            lblHeaderSummary = new Label { Text = "Detecting hardware capabilities...", Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Location = new Point(0, 48), Size = new Size(440, 24), AutoEllipsis = true };

            btnRestorePrev = Theme.CreateButton("Restore previous", false);
            btnRestorePrev.Size = new Size(138, 36);
            btnRestorePrev.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnRestorePrev.Click += async (s, e) => await RestorePreviousAsync();

            btnQuickAuto = Theme.CreateButton("Auto: Active", false);
            btnQuickAuto.Size = new Size(128, 36);
            btnQuickAuto.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnQuickAuto.Click += (s, e) => {
                if (_automation == null) return;
                AutomationStatusSnapshot snap = _automation.GetSnapshot();
                if (snap.IsManualOverrideActive) _automation.ClearManualOverride();
                else _automation.SetPaused(!snap.IsPaused);
            };

            _viewToggle = Theme.CreateButton("Detailed view", false);
            _viewToggle.Size = new Size(138, 36);
            _viewToggle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _viewToggle.Click += (s, e) => SetDetailedView(!_detailed);
            header.Controls.AddRange(new Control[] { eyebrow, title, lblHeaderSummary, btnRestorePrev, btnQuickAuto, _viewToggle });
            _header = header;
            root.Controls.Add(header, 0, 0);
            _appearance = Theme.CreateComboBox();
            _appearance.Items.AddRange(new object[] { "Follow Windows", "Dark", "Light" });
            _appearance.SelectedItem = ReadAppearance();
            if (_appearance.SelectedIndex < 0) _appearance.SelectedItem = "Dark";
            _appearance.Size = new Size(138, 30);
            _appearance.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _appearance.AccessibleName = "Appearance settings";
            _appearance.SelectedIndexChanged += (s, e) => {
                try {
                    Microsoft.Win32.Registry.SetValue(@"HKEY_CURRENT_USER\Software\ModeSwitch", "Appearance", _appearance.SelectedItem.ToString());
                    MessageBox.Show("Appearance saved. Reopen ModeSwitch to apply the new palette.", "Appearance");
                } catch (Exception ex) { MessageBox.Show(ex.Message, "Appearance"); }
            };
            header.Controls.Add(_appearance);
            header.Resize += (sender, args) => LayoutHeader();


            // Segmented Tab Strip
            Panel tabStrip = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Canvas, Padding = new Padding(0, 4, 0, 6) };
            FlowLayoutPanel tabFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Theme.Canvas, WrapContents = false };
            tabProfiles = CreateNavButton("Profiles");
            tabDashboard = CreateNavButton("Overview");
            tabMemory = CreateNavButton("Memory");
            tabMemory.Click += (s, e) => SelectTab("Memory");
            tabAutomation = CreateNavButton("Automation");
            tabSettings = CreateNavButton("Settings");
            tabProfiles.Click += (s, e) => SelectTab("Profiles");
            tabDashboard.Click += (s, e) => SelectTab("Dashboard");
            tabAutomation.Click += (s, e) => SelectTab("Automation");
            tabSettings.Click += (s, e) => SelectTab("Settings");
            tabFlow.Controls.AddRange(new Control[] { tabProfiles, tabDashboard, tabMemory, tabAutomation, tabSettings });
            tabStrip.Controls.Add(tabFlow);
            _navigation = tabStrip;
            _navFlow = tabFlow;

            // Content Host
            contentHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Canvas };
            pageProfiles = BuildProfilesPage();
            contentHost.Controls.Add(pageProfiles);
            _workspace = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Canvas, Margin = new Padding(0) };
            _workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
            _workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _workspace.Controls.Add(_navigation, 0, 0);
            _workspace.Controls.Add(contentHost, 1, 0);
            _navFlow.FlowDirection = FlowDirection.TopDown;
            _navFlow.AutoScroll = true;
            _navFlow.BackColor = Theme.Canvas;
            root.Controls.Add(_workspace, 0, 2);

            // Footer Status Bar
            Panel footer = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Surface, Padding = new Padding(12, 0, 12, 0) };
            footer.Paint += (s, e) => {
                using (Pen p = new Pen(Theme.Border, 1f)) e.Graphics.DrawRectangle(p, 0, 0, footer.Width - 1, footer.Height - 1);
            };
            lblStatus = new Label {
                Text = "Initializing...",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = Theme.FontSmall,
                ForeColor = Theme.TextSecondary,
                AutoEllipsis = true
            };
            footer.Controls.Add(lblStatus);
            root.Controls.Add(footer, 0, 3);
            // Scale the complete constructed control tree once, including absolute table rows.
            using (Graphics graphics = CreateGraphics()) {
                float factor = graphics.DpiX / 96f;
                _uiScale = factor;
                if (Math.Abs(factor - 1f) > 0.01f) {
                    Scale(new SizeF(factor, factor));
                }
            }
            _detailedSize = Size;
            _compactSize = new Size((int)(720 * _uiScale), (int)(570 * _uiScale));
            LayoutHeader();
        }

        private void LayoutHeader() {
            if (_header == null || _appearance == null) return;
            int gap = (int)(8 * _uiScale);
            int right = _header.ClientSize.Width;
            _viewToggle.SetBounds(Math.Max(0,right-_viewToggle.Width),0,_viewToggle.Width,_viewToggle.Height);
            _appearance.Location = new Point(Math.Max(0,_viewToggle.Left-_appearance.Width-gap),0);
            btnQuickAuto.Location = new Point(Math.Max(0,right-btnQuickAuto.Width),_viewToggle.Height+gap);
            btnRestorePrev.Location = new Point(Math.Max(0,btnQuickAuto.Left-btnRestorePrev.Width-gap),btnQuickAuto.Top);
        }

        private void SetDetailedView(bool detailed) {
            if (_shell == null) return;
            SuspendLayout();
            _shell.SuspendLayout();
            _workspace.SuspendLayout();
            contentHost.SuspendLayout();
            try {
                if (_detailed && !detailed && WindowState == FormWindowState.Normal) _detailedSize = Size;
                _detailed = detailed;
                WindowState = FormWindowState.Normal;
                MaximizeBox = detailed;
                FormBorderStyle = detailed ? FormBorderStyle.Sizable : FormBorderStyle.FixedSingle;
                _navigation.Visible = detailed;
                _shell.RowStyles[1].Height = 0;
                _workspace.ColumnStyles[0].SizeType = SizeType.Absolute;
                _workspace.ColumnStyles[0].Width = detailed ? 160 * _uiScale : 0;
                _workspace.SetColumnSpan(contentHost, 1);
                _workspace.SetColumn(contentHost, detailed ? 1 : 0);
                if (!detailed) _workspace.SetColumnSpan(contentHost, 2);
                _shell.RowStyles[0].Height = (detailed ? 100 : 78) * _uiScale;
                _powerSection.Visible = detailed;
                _displaySection.Visible = detailed;
                _appearance.Visible = detailed;
                btnRestorePrev.Visible = detailed;
                btnQuickAuto.Visible = detailed;
                _viewToggle.Text = detailed ? "Switcher view" : "Detailed view";
                MinimumSize = new Size((int)(680 * _uiScale), (int)((detailed ? 480 : 370) * _uiScale));
                Rectangle work = Screen.FromControl(this).WorkingArea;
                Size desired = detailed ? _detailedSize : _compactSize;
                Size = new Size(Math.Min(work.Width, desired.Width), Math.Min(work.Height, desired.Height));
                if (!detailed) Location = new Point(work.Left + (work.Width - Width) / 2, work.Top + (work.Height - Height) / 2);
                SelectTab(detailed ? "Dashboard" : "Profiles");
            } finally {
                contentHost.ResumeLayout(true);
                _workspace.ResumeLayout(true);
                _shell.ResumeLayout(true);
                ResumeLayout(true);
                LayoutHeader();
                Invalidate(true);
                Update();
            }
        }



        private Button CreateNavButton(string text) {
            Button b = Theme.CreateButton(text, false);
            b.Width = 142;
            b.Height = 36;
            b.Margin = new Padding(0, 0, 8, 8);
            return b;
        }

        private Panel BuildProfilesPage() {
            Panel container = new InvisibleScrollPanel { Dock = DockStyle.Fill, BackColor = Theme.Canvas, AutoScroll = true };

            TableLayoutPanel layout = new TableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                BackColor = Theme.Canvas
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            cardEveryday = CreateCard("Everyday", "Everyday", "Balanced Windows experience");
            cardGaming = CreateCard("Gaming", "Gaming", "Focused gaming performance");
            cardDevelopment = CreateCard("Development", "Development", "Tools and serial devices");
            cardCustom = CreateCard("Custom", "Custom", "Your own system preferences");

            Label section = Theme.CreateSectionTitle("Choose your profile");
            section.Margin = new Padding(0, 8, 0, 12);
            layout.Controls.Add(section);
            TableLayoutPanel profileGrid = new TableLayoutPanel {
                Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2, RowCount = 2, Margin = new Padding(0), BackColor = Theme.Canvas
            };
            profileGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            profileGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            profileGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            profileGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            profileGrid.Controls.Add(cardEveryday, 0, 0);
            profileGrid.Controls.Add(cardGaming, 1, 0);
            profileGrid.Controls.Add(cardDevelopment, 0, 1);
            profileGrid.Controls.Add(cardCustom, 1, 1);
            layout.Controls.Add(profileGrid);

            // Independent Power Mode Quick Bar
            Panel powerBox = Theme.CreateCardPanel();
            powerBox.Dock = DockStyle.Top;
            powerBox.Height = 82;
            powerBox.Margin = new Padding(0, 6, 0, 6);
            Label lblPow = new Label { Text = "INDEPENDENT POWER PREFERENCE", Font = Theme.FontEyebrow, ForeColor = Theme.Accent, Location = new Point(14, 10), AutoSize = true };
            powerBox.Controls.Add(lblPow);

            FlowLayoutPanel powFlow = new FlowLayoutPanel { Location = new Point(12, 32), Size = new Size(680, 44), BackColor = Theme.Canvas, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            btnPowEfficiency = CreateQuickChip("Battery Saver", () => SwitchPowerPreferenceAsync(PowerPreferenceNames.BatterySaver));
            btnPowBalanced = CreateQuickChip("Balanced", () => SwitchPowerPreferenceAsync(PowerPreferenceNames.Balanced));
            btnPowPerf = CreateQuickChip("Performance", () => SwitchPowerPreferenceAsync(PowerPreferenceNames.Performance));
            btnPowCustom = CreateQuickChip("Custom", () => SwitchPowerPreferenceAsync(PowerPreferenceNames.Custom));
            powFlow.Controls.AddRange(new Control[] { btnPowEfficiency, btnPowBalanced, btnPowPerf, btnPowCustom });
            powerBox.Controls.Add(powFlow);
            layout.Controls.Add(powerBox);
            _powerSection = powerBox;

            // Display Refresh Rate Quick Bar
            Panel hzBox = Theme.CreateCardPanel();
            hzBox.Dock = DockStyle.Top;
            hzBox.Height = 82;
            hzBox.Margin = new Padding(0, 2, 0, 8);
            Label lblHz = new Label { Text = "DISPLAY REFRESH RATE", Font = Theme.FontEyebrow, ForeColor = Theme.Accent, Location = new Point(14, 10), AutoSize = true };
            hzBox.Controls.Add(lblHz);

            hzFlow = new FlowLayoutPanel { Location = new Point(12, 32), Size = new Size(680, 44), BackColor = Theme.Canvas, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            hzBox.Controls.Add(hzFlow);
            layout.Controls.Add(hzBox);
            _displaySection = hzBox;

            Panel memory = Theme.CreateCardPanel();
            memory.Dock = DockStyle.Top;
            memory.Height = 252;
            _compactRam = Theme.CreateMutedLabel("RAM usage · waiting for metrics");
            _compactRam.Location = new Point(14, 10);
            _compactRam.AutoSize = true;
            memory.Controls.Add(_compactRam);
            _compactRamBar = new ProgressBar { Location = new Point(14, 78), Size = new Size(361, 8), Maximum = 100, Style = ProgressBarStyle.Continuous };
            memory.Controls.Add(_compactRamBar);
            _compactBattery = Theme.CreateMutedLabel("");
            _compactBattery.Location = new Point(14, 100);
            memory.Controls.Add(_compactBattery);
            _compactClean = Theme.CreateButton("Clean memory", true);
            _compactClean.Location = new Point(14, 40);
            _compactClean.Size = new Size(145, 32);
            _compactClean.Click += async (sender, e) => await CleanCompactMemoryAsync();
            memory.Controls.Add(_compactClean);
            _memoryPolicy = Theme.CreateComboBox();
            _memoryPolicy.Items.AddRange(new object[] { "Manual only", "Every 15 minutes", "Every 30 minutes", "Every 60 minutes", "RAM above 80%", "RAM above 90%", "Custom interval", "Custom threshold" });
            int savedPolicy = 0;
            try { savedPolicy = Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\ModeSwitch", "MemoryPolicy", 0)); } catch { }
            _memoryPolicy.SelectedIndex = Math.Max(0, Math.Min(_memoryPolicy.Items.Count - 1, savedPolicy));
            _memoryPolicy.Location = new Point(175, 40);
            _memoryPolicy.Size = new Size(200, 30);
            _memoryPolicy.SelectedIndexChanged += (sender, e) => {
                _lastMemoryAttempt = DateTime.UtcNow;
                try { Microsoft.Win32.Registry.SetValue(@"HKEY_CURRENT_USER\Software\ModeSwitch", "MemoryPolicy", _memoryPolicy.SelectedIndex); } catch (Exception ex) { ConfigStore.Log("Memory", ex.Message); }
            };
            memory.Controls.Add(_memoryPolicy);
            _memoryInterval = CreateMemorySetting(memory, "Interval (min)", 14, new object[] { 5, 10, 15, 30, 60, 120 }, "MemoryInterval", 15);
            _memoryThreshold = CreateMemorySetting(memory, "RAM threshold (%)", 195, new object[] { 70, 75, 80, 85, 90, 95 }, "MemoryThreshold", 80);
            _memoryGraph = new MemoryHistoryGraph { Location = new Point(14, 184), Size = new Size(361, 52) };
            memory.Controls.Add(_memoryGraph);
            layout.Controls.Add(memory);
            container.Controls.Add(layout);
            return container;
        }

        private ComboBox CreateMemorySetting(Panel parent, string label, int x, object[] values, string key, int fallback) {
            Label caption = Theme.CreateMutedLabel(label);
            caption.Location = new Point(x, 124);
            parent.Controls.Add(caption);
            ComboBox combo = Theme.CreateComboBox();
            combo.Location = new Point(x, 146);
            combo.Size = new Size(165, 26);
            combo.Items.AddRange(values);
            int saved = fallback;
            try { saved = Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\ModeSwitch", key, fallback)); } catch { }
            combo.SelectedItem = combo.Items.Contains(saved) ? saved : fallback;
            combo.SelectedIndexChanged += (sender, e) => {
                _lastMemoryAttempt = DateTime.UtcNow;
                try { Microsoft.Win32.Registry.SetValue(@"HKEY_CURRENT_USER\Software\ModeSwitch", key, Convert.ToInt32(combo.SelectedItem)); } catch (Exception ex) { ConfigStore.Log("Memory", ex.Message); }
            };
            parent.Controls.Add(combo);
            return combo;
        }

        private ProfileCard CreateCard(string key, string title, string subtitle) {
            ProfileCard card = new ProfileCard {
                ProfileKey = key,
                Title = title,
                Subtitle = subtitle,
                IconSymbol = key == "Everyday" ? "EV" : (key == "Gaming" ? "GM" : (key == "Development" ? "DV" : "CS")),
                Dock = DockStyle.Top,
                Height = 96,
                Margin = new Padding(0, 0, 8, 10),
                AccessibleName = title,
                AccessibleDescription = subtitle,
                AccessibleRole = AccessibleRole.PushButton
            };
            card.Click += async (s, e) => await SwitchProfileAsync(key, false);
            return card;
        }

        private Button CreateQuickChip(string text, Func<Task> onClick) {
            Button b = Theme.CreateButton(text, false);
            b.Height = 28;
            b.AutoSize = true;
            b.MinimumSize = new Size(92, 28);
            b.Margin = new Padding(0, 0, 8, 0);
            b.Click += async (s, e) => await onClick();
            return b;
        }

        private void BuildAuxiliaryTabs() {
            pageMemory = new InvisibleScrollPanel { Dock = DockStyle.Fill, BackColor = Theme.Canvas, AutoScroll = true, Visible = false };
            Panel memoryCard = Theme.CreateCardPanel();
            memoryCard.Dock = DockStyle.Top;
            memoryCard.Height = 260;
            memoryDetail = Theme.CreateMutedLabel("Waiting for RAM readings");
            memoryDetail.Location = new Point(16, 16);
            memoryDetail.AutoSize = true;
            memoryCard.Controls.Add(memoryDetail);
            detailGraph = new MemoryHistoryGraph { Location = new Point(16, 48), Size = new Size(420, 110), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            memoryCard.Controls.Add(detailGraph);
            Button clean = Theme.CreateButton("Clean memory", true);
            clean.Location = new Point(16, 174);
            clean.Size = new Size(160, 36);
            clean.Click += async (s, e) => await CleanCompactMemoryAsync();
            memoryCard.Controls.Add(clean);
            Button policy = Theme.CreateButton("Cleanup settings", false);
            policy.Location = new Point(190, 174);
            policy.Size = new Size(160, 36);
            policy.Click += (s, e) => SelectTab("Profiles");
            memoryCard.Controls.Add(policy);
            pageMemory.Controls.Add(memoryCard);
            ScaleAuxiliaryPage(pageMemory);
            contentHost.Controls.Add(pageMemory);
            pageDashboard = new DashboardPanel(_caps) { Visible = false };
            pageAutomation = new AutomationPanel(_automation) { Visible = false };
            pageSettings = new SettingsPanel(
                _caps,
                () => {
                    RefreshUiFromConfig();
                    if (pageAutomation != null) pageAutomation.LoadFromConfig();
                },
                (ok, msg) => SetFooterStatus(msg, ok ? Theme.AccentBright : Theme.Warning));

            pageSettings.Visible = false;
            ScaleAuxiliaryPage(pageDashboard);
            ScaleAuxiliaryPage(pageAutomation);
            contentHost.Controls.Add(pageDashboard);
            contentHost.Controls.Add(pageAutomation);
            ScaleAuxiliaryPage(pageSettings);
            contentHost.Controls.Add(pageSettings);
        }

        private void ScaleAuxiliaryPage(Control page) {
            using (Graphics graphics = CreateGraphics()) {
                float factor = graphics.DpiX / 96f;
                if (Math.Abs(factor - 1f) > 0.01f) page.Scale(new SizeF(factor, factor));
            }
        }

        private void SelectTab(string tabName) {
            pageProfiles.Visible = tabName == "Profiles";
            if (pageMemory != null) pageMemory.Visible = tabName == "Memory";
            if (pageDashboard != null) pageDashboard.Visible = tabName == "Dashboard";
            if (pageAutomation != null) pageAutomation.Visible = tabName == "Automation";
            if (pageSettings != null) pageSettings.Visible = tabName == "Settings";

            Control selected = tabName == "Profiles" ? (Control)pageProfiles : tabName == "Dashboard" ? (Control)pageDashboard : tabName == "Automation" ? (Control)pageAutomation : tabName == "Memory" ? (Control)pageMemory : pageSettings;
            if (selected != null) { selected.Dock = DockStyle.Fill; selected.BringToFront(); selected.Invalidate(true); }
            StyleNavButton(tabProfiles, tabName == "Profiles");
            StyleNavButton(tabDashboard, tabName == "Dashboard");
            StyleNavButton(tabMemory, tabName == "Memory");
            StyleNavButton(tabAutomation, tabName == "Automation");
            StyleNavButton(tabSettings, tabName == "Settings");

            if (tabName == "Dashboard" && _automation != null) _automation.TriggerMetricsRefresh();
            if (tabName == "Settings" && pageSettings != null) pageSettings.Reload();
        }

        private static void StyleNavButton(Button btn, bool active) {
            btn.BackColor = active ? Theme.AccentBg : Theme.SurfaceAlt;
            btn.ForeColor = active ? Theme.AccentBright : Theme.TextSecondary;
            btn.FlatAppearance.BorderColor = active ? Theme.Accent : Theme.Border;
        }

        private async void LoadInitialStateAsync() {
            _caps = await Task.Run(() => NativeSystem.ProbeCapabilities());
            SystemMetrics m = await Task.Run(() => NativeSystem.CollectMetrics());
            if (IsDisposed) return;

            // Rebuild settings panel refresh rates with real detected capabilities
            contentHost.Controls.Remove(pageSettings);
            pageSettings.Dispose();
            pageSettings = new SettingsPanel(
                _caps,
                () => {
                    RefreshUiFromConfig();
                    if (pageAutomation != null) pageAutomation.LoadFromConfig();
                },
                (ok, msg) => SetFooterStatus(msg, ok ? Theme.AccentBright : Theme.Warning));
            pageSettings.Visible = StyleIsActive(tabSettings);
            ScaleAuxiliaryPage(pageSettings);
            contentHost.Controls.Add(pageSettings);

            RebuildRefreshRateChips();
            RebuildTrayRefreshMenu();
            RefreshUiFromConfig();
            OnMetricsUpdated(m);
            if (_automation != null) OnAutomationStatusChanged(_automation.GetSnapshot());
        }

        private static bool StyleIsActive(Button b) {
            return b != null && b.BackColor == Theme.AccentBg;
        }

        private void RebuildRefreshRateChips() {
            while (hzFlow.Controls.Count > 0) hzFlow.Controls[0].Dispose();
            List<int> rates = _caps != null && _caps.SupportedRefreshRatesHz != null ? _caps.SupportedRefreshRatesHz : new List<int>();
            if (rates.Count == 0) {
                hzFlow.Controls.Add(Theme.CreateMutedLabel("No switchable refresh rates reported."));
                return;
            }
            for (int i = 0; i < rates.Count; i++) {
                int hz = rates[i];
                Button b = CreateQuickChip(hz + " Hz", () => SwitchRefreshRateAsync(hz));
                b.Tag = hz;
                ScaleAuxiliaryPage(b);
                hzFlow.Controls.Add(b);
            }
        }

        private void RebuildTrayRefreshMenu() {
            if (trayHzMenu == null) return;
            while (trayHzMenu.DropDownItems.Count > 0) trayHzMenu.DropDownItems[0].Dispose();
            List<int> rates = _caps != null && _caps.SupportedRefreshRatesHz != null ? _caps.SupportedRefreshRatesHz : new List<int>();
            if (rates.Count == 0) {
                trayHzMenu.DropDownItems.Add("Unavailable").Enabled = false;
                return;
            }
            for (int i = 0; i < rates.Count; i++) {
                int hz = rates[i];
                ToolStripMenuItem item = new ToolStripMenuItem(hz + " Hz", null, async (s, e) => await SwitchRefreshRateAsync(hz));
                item.Tag = hz;
                trayHzMenu.DropDownItems.Add(item);
            }
        }

        private void KeepAwake() {
            if (SetThreadExecutionState(0x80000001U) == 0) {
                SetFooterStatus("Keep awake unavailable", Theme.Warning);
                return;
            }
            if (_awakeTimer == null) {
                _awakeTimer = new System.Windows.Forms.Timer { Interval = 1800000 };
                _awakeTimer.Tick += (s, e) => StopKeepAwake();
            }
            _awakeTimer.Stop();
            _awakeTimer.Start();
            SetFooterStatus("Automatic sleep prevented for 30 minutes", Theme.AccentBright);
        }

        private void StopKeepAwake() {
            if (_awakeTimer != null) _awakeTimer.Stop();
            SetThreadExecutionState(0x80000000U);
        }

        private void SetupTray() {
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Open ModeSwitch", null, (s, e) => RestoreWindow());
            trayMenu.Items.Add(new ToolStripSeparator());

            trayEveryday = new ToolStripMenuItem("Everyday", null, async (s, e) => await SwitchProfileAsync(ProfileNames.Everyday, false));
            trayGaming = new ToolStripMenuItem("Gaming", null, async (s, e) => await SwitchProfileAsync(ProfileNames.Gaming, false));
            trayDev = new ToolStripMenuItem("Development", null, async (s, e) => await SwitchProfileAsync(ProfileNames.Development, false));
            trayCustom = new ToolStripMenuItem("Custom", null, async (s, e) => await SwitchProfileAsync(ProfileNames.Custom, false));
            trayMenu.Items.AddRange(new ToolStripItem[] { trayEveryday, trayGaming, trayDev, trayCustom });

            trayMenu.Items.Add("Keep awake for 30 minutes", null, (s, e) => KeepAwake());
            trayMenu.Items.Add("Cancel keep awake", null, (s, e) => StopKeepAwake());
            trayMenu.Items.Add("Open diagnostic logs", null, (s, e) => {
                try {
                    string folder = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
                    System.IO.Directory.CreateDirectory(folder);
                    System.Diagnostics.Process.Start("explorer.exe", folder);
                } catch (Exception ex) { SetFooterStatus(ex.Message, Theme.Warning); }
            });
            trayMenu.Items.Add("Clean memory", null, async (s, e) => await CleanCompactMemoryAsync());
            trayMenu.Items.Add("Restore Previous Profile", null, async (s, e) => await RestorePreviousAsync());
            trayMenu.Items.Add(new ToolStripSeparator());

            trayPowerMenu = new ToolStripMenuItem("Power Mode");
            trayPowerMenu.DropDownItems.Add("Battery Saver", null, async (s, e) => await SwitchPowerPreferenceAsync(PowerPreferenceNames.BatterySaver));
            trayPowerMenu.DropDownItems.Add("Balanced", null, async (s, e) => await SwitchPowerPreferenceAsync(PowerPreferenceNames.Balanced));
            trayPowerMenu.DropDownItems.Add("Performance", null, async (s, e) => await SwitchPowerPreferenceAsync(PowerPreferenceNames.Performance));
            trayPowerMenu.DropDownItems.Add("Custom", null, async (s, e) => await SwitchPowerPreferenceAsync(PowerPreferenceNames.Custom));
            trayMenu.Items.Add(trayPowerMenu);

            trayHzMenu = new ToolStripMenuItem("Refresh Rate");
            trayHzMenu.DropDownItems.Add("Detecting...").Enabled = false;
            trayMenu.Items.Add(trayHzMenu);

            trayAutoToggle = new ToolStripMenuItem("Pause Automation", null, (s, e) => {
                if (_automation == null) return;
                AutomationStatusSnapshot snap = _automation.GetSnapshot();
                _automation.SetPaused(!snap.IsPaused);
            });
            trayMenu.Items.Add(trayAutoToggle);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Exit", null, (s, e) => {
                _allowCloseExit = true;
                Close();
            });

            trayIcon = new NotifyIcon {
                Text = "ModeSwitch",
                Visible = true,
                ContextMenuStrip = trayMenu
            };
            if (Icon != null) trayIcon.Icon = Icon;
            trayIcon.DoubleClick += (s, e) => RestoreWindow();
        }

        protected override void OnShown(EventArgs e) {
            base.OnShown(e);
            if (_startMinimized) {
                HideToTray();
            }
        }

        private void HideToTray() {
            Hide();
            ShowInTaskbar = false;
            if (_automation != null) _automation.SetWindowVisible(false);
        }

        private void RestoreWindow() {
            ShowInTaskbar = true;
            Show();
            WindowState = FormWindowState.Normal;
            BringToFront();
            Activate();
            if (_automation != null) {
                _automation.SetWindowVisible(true);
                _automation.TriggerMetricsRefresh();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e) {
            if (!_allowCloseExit && _minimizeToTray && e.CloseReason == CloseReason.UserClosing) {
                e.Cancel = true;
                HideToTray();
                return;
            }
            StopKeepAwake();
            if (_awakeTimer != null) _awakeTimer.Dispose();
            if (_idleSleep != null) _idleSleep.Dispose();
            if (_automation != null) _automation.Dispose();
            if (trayIcon != null) {
                trayIcon.Visible = false;
                trayIcon.Dispose();
            }
            if (trayMenu != null) trayMenu.Dispose();
            if (currentIcon != null) currentIcon.Dispose();

            base.OnFormClosing(e);
        }

        private void RefreshUiFromConfig() {
            AppConfig cfg = ConfigStore.LoadConfig();
            _minimizeToTray = cfg.minimizeToTray;
            if (_idleSleep != null) _idleSleep.Configure(cfg, NativeSystem.IsPluggedIn());

            string active = cfg.activeProfile ?? ProfileNames.Everyday;
            cardEveryday.IsActive = active == ProfileNames.Everyday;
            cardGaming.IsActive = active == ProfileNames.Gaming;
            cardDevelopment.IsActive = active == ProfileNames.Development;
            cardCustom.IsActive = active == ProfileNames.Custom;

            UpdateCardDetail(cfg, cardEveryday, ProfileNames.Everyday);
            UpdateCardDetail(cfg, cardGaming, ProfileNames.Gaming);
            UpdateCardDetail(cfg, cardDevelopment, ProfileNames.Development);
            UpdateCardDetail(cfg, cardCustom, ProfileNames.Custom);

            UpdatePowerPreferenceChips(cfg.activePowerPreference);

            if (trayEveryday != null) {
                trayEveryday.Checked = active == ProfileNames.Everyday;
                trayGaming.Checked = active == ProfileNames.Gaming;
                trayDev.Checked = active == ProfileNames.Development;
                trayCustom.Checked = active == ProfileNames.Custom;
            }

            UpdateIconsForProfile(active);
            SetFooterStatus("ACTIVE PROFILE   " + active.ToUpperInvariant() + "   ·   Previous: " + cfg.previousProfile, Theme.TextSecondary);
        }

        private static void UpdateCardDetail(AppConfig cfg, ProfileCard card, string key) {
            ProfileDefinition def = null;
            if (cfg.profiles.TryGetValue(key, out def) && def != null) {
                string acHz = def.ac.refreshRateHz > 0 ? def.ac.refreshRateHz + "Hz" : "Auto Hz";
                string dcHz = def.dc.refreshRateHz > 0 ? def.dc.refreshRateHz + "Hz" : "Auto Hz";
                card.SetDetail(string.Format("AC: {0} · {1}\nDC: {2} · {3}",
                    PowerPreferenceNames.DisplayLabel(def.ac.powerMode), acHz,
                    PowerPreferenceNames.DisplayLabel(def.dc.powerMode), dcHz));
            }
        }

        private void UpdateIconsForProfile(string active) {
            string assetIcon = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", active.ToLowerInvariant() + ".ico");
            if (!File.Exists(assetIcon)) assetIcon = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "everyday.ico");
            if (File.Exists(assetIcon)) {
                try {
                    Icon loaded = new Icon(assetIcon);
                    Icon prev = currentIcon;
                    currentIcon = loaded;
                    Icon = loaded;
                    if (trayIcon != null) {
                        trayIcon.Icon = loaded;
                        string src = (_lastMetrics != null && _lastMetrics.IsPluggedIn) ? "AC" : "DC";
                        trayIcon.Text = ("ModeSwitch - " + active + " (" + src + ")");
                    }
                    if (prev != null) prev.Dispose();
                } catch { }
            }
        }

        private void UpdatePowerPreferenceChips(string activePref) {
            string norm = PowerPreferenceNames.Normalize(activePref);
            StyleChip(btnPowEfficiency, norm == PowerPreferenceNames.BatterySaver);
            StyleChip(btnPowBalanced, norm == PowerPreferenceNames.Balanced);
            StyleChip(btnPowPerf, norm == PowerPreferenceNames.Performance);
            StyleChip(btnPowCustom, norm == PowerPreferenceNames.Custom);
        }

        private void UpdateRefreshRateHighlight(int currentHz) {
            for (int i = 0; i < hzFlow.Controls.Count; i++) {
                Button b = hzFlow.Controls[i] as Button;
                if (b != null && b.Tag is int) {
                    StyleChip(b, (int)b.Tag == currentHz);
                }
            }
            if (trayHzMenu != null) {
                for (int i = 0; i < trayHzMenu.DropDownItems.Count; i++) {
                    ToolStripMenuItem item = trayHzMenu.DropDownItems[i] as ToolStripMenuItem;
                    if (item != null && item.Tag is int) {
                        item.Checked = ((int)item.Tag == currentHz);
                    }
                }
            }
        }

        private static void StyleChip(Button b, bool active) {
            b.BackColor = active ? Theme.AccentBg : Theme.SurfaceAlt;
            b.ForeColor = active ? Theme.AccentBright : Theme.TextPrimary;
            b.FlatAppearance.BorderColor = active ? Theme.Accent : Theme.Border;
        }

        private async Task SwitchProfileAsync(string profileName, bool fromAutomation) {
            if (_isSwitching) return;

            bool closeOptionalApps = false;
            if (!fromAutomation && profileName == ProfileNames.Gaming) {
                AppConfig cfg = ConfigStore.LoadConfig();
                List<string> runningToClose = FindRunningApprovedGamingApps(cfg);
                if (runningToClose.Count > 0 && cfg.promptBeforeClosingGamingApps) {
                    DialogResult res = MessageBox.Show(
                        "Close approved background apps (" + string.Join(", ", runningToClose) + ") while entering Gaming mode?\r\n\r\nClick No to switch to Gaming without closing them.",
                        "Gaming Mode Optional Apps",
                        MessageBoxButtons.YesNoCancel,
                        MessageBoxIcon.Question);
                    if (res == DialogResult.Cancel) return;
                    closeOptionalApps = (res == DialogResult.Yes);
                }
            }

            if (string.Equals(BackendBridge.GetActiveProfile(), profileName, StringComparison.OrdinalIgnoreCase)) {
                SetFooterStatus(profileName + " is already selected.", Theme.AccentBright);
                return;
            }
            SetSwitchingState(true, "Applying " + profileName + "...");
            SwitchResult result = await BackendBridge.SwitchProfileAsync(profileName, closeOptionalApps, fromAutomation ? "Automation" : "Manual");
            SetSwitchingState(false, null);

            if (!fromAutomation && result.Success && _automation != null) {
                _automation.NotifyManualProfileSwitch(profileName);
            }

            RefreshUiFromConfig();
            if (_automation != null) _automation.TriggerMetricsRefresh();

            if (result.Success) {
                SetFooterStatus("ACTIVE: " + result.Message, Theme.AccentBright);
            } else {
                SetFooterStatus("SWITCH FAILED: " + result.Message, Theme.Danger);
                if (!fromAutomation) {
                    MessageBox.Show(result.Message, "Profile switch failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private static List<string> FindRunningApprovedGamingApps(AppConfig cfg) {
            List<string> matches = new List<string>();
            if (cfg.gamingCloseApprovedApps == null || cfg.gamingCloseApprovedApps.Count == 0) return matches;
            HashSet<string> running = NativeSystem.GetRunningProcessNames();
            for (int i = 0; i < cfg.gamingCloseApprovedApps.Count; i++) {
                string name = (cfg.gamingCloseApprovedApps[i] ?? "").Trim();
                string proc = name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name.Substring(0, name.Length - 4) : name;
                if (!string.IsNullOrEmpty(proc) && running.Contains(proc)) {
                    matches.Add(name);
                }
            }
            return matches;
        }

        private async Task SwitchPowerPreferenceAsync(string preference) {
            if (_isSwitching) return;
            SetSwitchingState(true, "Applying power mode " + PowerPreferenceNames.DisplayLabel(preference) + "...");
            SwitchResult res = await BackendBridge.SetPowerPreferenceAsync(preference);
            SetSwitchingState(false, null);
            RefreshUiFromConfig();
            if (_automation != null) _automation.TriggerMetricsRefresh();
            SetFooterStatus(res.Success ? res.Message : "Power mode failed: " + res.Message, res.Success ? Theme.AccentBright : Theme.Warning);
        }

        private async Task SwitchRefreshRateAsync(int hz) {
            if (_isSwitching) return;
            SetSwitchingState(true, "Switching display to " + hz + " Hz...");
            SwitchResult res = await BackendBridge.SetRefreshRateAsync(hz);
            SetSwitchingState(false, null);
            if (_automation != null) _automation.TriggerMetricsRefresh();
            SetFooterStatus(res.Success ? res.Message : "Refresh rate note: " + res.Message, res.Success ? Theme.AccentBright : Theme.Warning);
        }

        private async Task RestorePreviousAsync() {
            if (_isSwitching) return;
            SetSwitchingState(true, "Restoring previous profile...");
            SwitchResult res = await BackendBridge.RestorePreviousProfileAsync();
            SetSwitchingState(false, null);
            RefreshUiFromConfig();
            if (_automation != null) _automation.TriggerMetricsRefresh();
            SetFooterStatus(res.Message, res.Success ? Theme.AccentBright : Theme.Warning);
        }

        private void SetSwitchingState(bool busy, string statusText) {
            _isSwitching = busy;
            cardEveryday.Enabled = !busy;
            cardGaming.Enabled = !busy;
            cardDevelopment.Enabled = !busy;
            cardCustom.Enabled = !busy;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
            if (!string.IsNullOrEmpty(statusText)) SetFooterStatus(statusText, Theme.TextPrimary);
        }

        private void OnAutomationStatusChanged(AutomationStatusSnapshot snap) {
            if (IsDisposed || snap == null) return;
            if (snap.IsManualOverrideActive) {
                btnQuickAuto.Text = "Override Active";
                btnQuickAuto.ForeColor = Theme.Warning;
            } else if (snap.IsPaused || !snap.Enabled) {
                btnQuickAuto.Text = "Auto: Paused";
                btnQuickAuto.ForeColor = Theme.TextMuted;
            } else {
                btnQuickAuto.Text = "Auto: Active";
                btnQuickAuto.ForeColor = Theme.AccentBright;
            }
            if (trayAutoToggle != null) {
                trayAutoToggle.Text = snap.IsPaused ? "Resume Automation" : "Pause Automation";
            }
            if (pageAutomation != null) pageAutomation.UpdateStatus(snap);
        }

        private void OnAutomationSwitchedProfile(string profileName, string reason) {
            if (IsDisposed) return;
            RefreshUiFromConfig();
            SetFooterStatus("AUTO-SWITCHED -> " + profileName.ToUpperInvariant() + " (" + reason + ")", Theme.AccentBright);
        }

        private async Task CleanCompactMemoryAsync() {
            if (_memoryBusy || _compactClean == null) return;
            _memoryBusy = true;
            _lastMemoryAttempt = DateTime.UtcNow;
            _compactClean.Enabled = false;
            try {
                MemoryCleanupResult result = await Task.Run(() => MemoryCleaner.Clean(MemoryCleanupAreas.LowPriorityStandby));
                if (!IsDisposed) SetFooterStatus(result.Message, result.Success ? Theme.AccentBright : Theme.Warning);
            } catch (Exception ex) {
                if (!IsDisposed) SetFooterStatus(ex.Message, Theme.Warning);
            } finally {
                _memoryBusy = false;
                if (!IsDisposed) _compactClean.Enabled = true;
            }
        }

        private void OnMetricsUpdated(SystemMetrics m) {
            if (IsDisposed || m == null) return;
            _lastMetrics = m;
            if (memoryDetail != null) memoryDetail.Text = string.Format("RAM: {0:0}% · {1:N0} / {2:N0} MB", m.RamPercent, m.RamUsedMb, m.RamTotalMb);
            if (detailGraph != null && m.RamTotalMb > 0) detailGraph.AddSample(m.RamPercent);
            if (_compactRam != null) _compactRam.Text = string.Format("RAM: {0:0}% · {1:N0} / {2:N0} MB", m.RamPercent, m.RamUsedMb, m.RamTotalMb);
            if (_memoryGraph != null && m.RamTotalMb > 0) _memoryGraph.AddSample(m.RamPercent);
            if (_compactRamBar != null) _compactRamBar.Value = (int)Math.Max(0, Math.Min(100, m.RamPercent));
            if (_compactBattery != null) {
                _compactBattery.Visible = m.HasBattery;
                _compactBattery.Text = m.BatteryPercent >= 0 ? "Battery: " + m.BatteryPercent + "%" : "Battery status unavailable";
                if (m.IsPluggedIn) _compactBattery.Text += " · AC";
                else if (m.BatterySecondsRemaining > 0) _compactBattery.Text += " · " + TimeSpan.FromSeconds(m.BatterySecondsRemaining).ToString(@"h\:mm") + " remaining";
            }
            if (_memoryPolicy != null && !_memoryBusy && m.RamTotalMb > 0) {
                int policy = _memoryPolicy.SelectedIndex;
                double elapsed = (DateTime.UtcNow - _lastMemoryAttempt).TotalMinutes;
                bool due = (policy == 1 && elapsed >= 15) || (policy == 2 && elapsed >= 30) ||
                    (policy == 3 && elapsed >= 60) || (policy == 4 && elapsed >= 15 && m.RamPercent >= 80) ||
                    (policy == 5 && elapsed >= 15 && m.RamPercent >= 90) ||
                    (policy == 6 && _memoryInterval != null && elapsed >= Convert.ToInt32(_memoryInterval.SelectedItem)) ||
                    (policy == 7 && _memoryThreshold != null && elapsed >= 15 && m.RamPercent >= Convert.ToInt32(_memoryThreshold.SelectedItem));
                if (due) { var pending = CleanCompactMemoryAsync(); }
            }
            if (_idleSleep != null) _idleSleep.Configure((_awakeTimer != null && _awakeTimer.Enabled) ? null : ConfigStore.LoadConfig(), m.IsPluggedIn);
            string powerSrc = m.IsPluggedIn ? "Plugged in" : (m.HasBattery && m.BatteryPercent >= 0 ? m.BatteryPercent + "% Battery" : "DC");
            lblHeaderSummary.Text = string.Format("{0}   ·   {1}   ·   {2}x{3} @ {4} Hz",
                powerSrc,
                PowerPreferenceNames.DisplayLabel(m.ActivePowerMode),
                m.DisplayWidth, m.DisplayHeight, m.RefreshRateHz);

            UpdateRefreshRateHighlight(m.RefreshRateHz);
            if (pageDashboard != null) pageDashboard.UpdateMetrics(m, _caps);
        }

        private void SetFooterStatus(string text, Color color) {
            lblStatus.Text = text ?? "";
            lblStatus.ForeColor = color;
        }
    }
}
