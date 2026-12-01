using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ModeSwitch {
    public class AutomationStatusSnapshot {
        public bool Enabled { get; set; }
        public bool IsPaused { get; set; }
        public bool IsManualOverrideActive { get; set; }
        public string ActiveRuleReason { get; set; }
        public string AutoReturnProfile { get; set; }
        public string OverrideReason { get; set; }
    }

    public class AutomationService : IDisposable {
        private readonly Control _uiDispatcher;
        private readonly System.Windows.Forms.Timer _pollTimer;
        private readonly Action<AutomationStatusSnapshot> _onStatusChanged;
        private readonly Action<string, string> _onProfileAutoSwitched;
        private readonly Action<SystemMetrics> _onMetricsUpdated;

        private bool _isPaused;
        private bool _isManualOverride;
        private string _overrideConditionKey;
        private string _activeConditionKey;
        private string _activeRuleReason = "Idle";
        private string _autoReturnProfile;
        private bool _lastPluggedIn;
        private bool _batteryLowTriggered;
        private int _evaluating;
        private int _pendingPowerChange;
        private volatile bool _disposed;
        private bool _isWindowVisible = true;
        private DateTime _lastAutoSwitchAt = DateTime.MinValue;

        public AutomationService(
            Control uiDispatcher,
            Action<AutomationStatusSnapshot> onStatusChanged,
            Action<string, string> onProfileAutoSwitched,
            Action<SystemMetrics> onMetricsUpdated) {

            _uiDispatcher = uiDispatcher;
            _onStatusChanged = onStatusChanged;
            _onProfileAutoSwitched = onProfileAutoSwitched;
            _onMetricsUpdated = onMetricsUpdated;
            _lastPluggedIn = NativeSystem.IsPluggedIn();

            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

            _pollTimer = new System.Windows.Forms.Timer();
            _pollTimer.Interval = 2500;
            _pollTimer.Tick += OnTimerTick;
            _pollTimer.Start();
        }

        public void SetWindowVisible(bool visible) {
            _isWindowVisible = visible;
            UpdateTimerInterval();
        }

        public void SetPaused(bool paused) {
            _isPaused = paused;
            if (!paused) {
                _isManualOverride = false;
                _overrideConditionKey = null;
            }
            ConfigStore.Log("Automation", paused ? "Automation paused by user." : "Automation resumed by user.");
            NotifyStatus();
            if (!paused) TriggerEvaluate();
        }

        public void ClearManualOverride() {
            _isManualOverride = false;
            _overrideConditionKey = null;
            ConfigStore.Log("Automation", "Manual override cleared by user.");
            NotifyStatus();
            TriggerEvaluate();
        }

        public void NotifyManualProfileSwitch(string targetProfile) {
            AppConfig cfg = ConfigStore.LoadConfig();
            if (cfg.automation != null && cfg.automation.enabled && cfg.automation.pauseOnManualOverride && !string.IsNullOrEmpty(_activeConditionKey)) {
                _isManualOverride = true;
                _overrideConditionKey = _activeConditionKey;
                ConfigStore.Log("Automation", "Manual profile switch to " + targetProfile + " activated override for condition: " + _activeConditionKey);
            } else {
                _isManualOverride = false;
                _overrideConditionKey = null;
            }
            _autoReturnProfile = null;
            NotifyStatus();
        }

        public AutomationStatusSnapshot GetSnapshot() {
            AppConfig cfg = ConfigStore.LoadConfig();
            return new AutomationStatusSnapshot {
                Enabled = cfg.automation != null && cfg.automation.enabled,
                IsPaused = _isPaused,
                IsManualOverrideActive = _isManualOverride,
                ActiveRuleReason = _activeRuleReason,
                AutoReturnProfile = _autoReturnProfile,
                OverrideReason = _overrideConditionKey
            };
        }

        private void UpdateTimerInterval() {
            AppConfig cfg = ConfigStore.LoadConfig();
            bool hasRules = cfg.automation != null && cfg.automation.enabled && !_isPaused;
            if (_isWindowVisible) {
                _pollTimer.Interval = 2500;
            } else if (hasRules) {
                _pollTimer.Interval = 5000;
            } else {
                _pollTimer.Interval = 15000;
            }
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e) {
            if (e.Mode == PowerModes.StatusChange || e.Mode == PowerModes.Resume) {
                bool nowPluggedIn = NativeSystem.IsPluggedIn();
                bool changed = nowPluggedIn != _lastPluggedIn;
                _lastPluggedIn = nowPluggedIn;
                ConfigStore.Log("Automation", "PowerModeChanged event (" + e.Mode + "), PluggedIn=" + nowPluggedIn);
                if (changed || e.Mode == PowerModes.Resume) {
                    TriggerPowerEventEvaluation(changed);
                }
            }
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e) {
            TriggerMetricsRefresh();
        }

        private void OnTimerTick(object sender, EventArgs e) {
            UpdateTimerInterval();
            TriggerEvaluate();
        }

        public void TriggerMetricsRefresh() {
            Task.Run(() => {
                SystemMetrics m = NativeSystem.CollectMetrics();
                DispatchToUi(() => {
                    if (_onMetricsUpdated != null) _onMetricsUpdated(m);
                });
            });
        }

        private void TriggerPowerEventEvaluation(bool sourceChanged) {
            if (_disposed) return;
            if (sourceChanged) System.Threading.Interlocked.Exchange(ref _pendingPowerChange, 1);
            Task.Run(async () => {
                await EvaluateAsync(sourceChanged, true).ConfigureAwait(false);
            });
        }

        public void TriggerEvaluate() {
            if (_disposed) return;
            Task.Run(async () => {
                await EvaluateAsync(false, _isWindowVisible).ConfigureAwait(false);
            });
        }

        private async Task EvaluateAsync(bool powerSourceChanged, bool emitMetrics) {
            if (_disposed || System.Threading.Interlocked.CompareExchange(ref _evaluating, 1, 0) != 0) return;
            powerSourceChanged = System.Threading.Interlocked.Exchange(ref _pendingPowerChange, 0) != 0 || powerSourceChanged;
            try {
                AppConfig cfg = ConfigStore.LoadConfig();
                SystemMetrics metrics = NativeSystem.CollectMetrics();
                if (emitMetrics) {
                    DispatchToUi(() => {
                        if (_onMetricsUpdated != null) _onMetricsUpdated(metrics);
                    });
                }

                AutomationConfig auto = cfg.automation ?? new AutomationConfig();
                if (!auto.enabled || _isPaused) {
                    _activeRuleReason = _isPaused ? "Paused by user" : "Disabled";
                    NotifyStatus();
                    return;
                }

                // Update hysteresis state for low battery threshold.
                if (metrics.HasBattery && metrics.BatteryPercent >= 0 && metrics.BatteryPercent <= 100 && !metrics.IsPluggedIn && auto.batteryLowEnabled) {
                    if (metrics.BatteryPercent <= auto.batteryLowThreshold) _batteryLowTriggered = true;
                    else if (metrics.BatteryPercent >= auto.batteryLowThreshold + 4) _batteryLowTriggered = false;
                } else {
                    _batteryLowTriggered = false;
                }

                string desiredProfile = null;
                string conditionKey = null;
                string reason = "Idle";
                bool canRestoreOnClear = false;

                // Priority 1: Low battery threshold on DC
                if (_batteryLowTriggered) {
                    desiredProfile = ProfileNames.Normalize(auto.batteryLowProfile) ?? ProfileNames.Everyday;
                    conditionKey = "BatteryLow:" + auto.batteryLowThreshold;
                    reason = "Battery <= " + auto.batteryLowThreshold + "% (" + metrics.BatteryPercent + "%)";
                    canRestoreOnClear = false;
                }

                // Priority 2: Application process rules (only check processes when enabled rules exist)
                if (desiredProfile == null && cfg.appRules != null && cfg.appRules.Count > 0) {
                    List<AppRule> activeRules = new List<AppRule>();
                    for (int i = 0; i < cfg.appRules.Count; i++) {
                        AppRule r = cfg.appRules[i];
                        if (r != null && r.enabled && !string.IsNullOrWhiteSpace(r.processName)) {
                            activeRules.Add(r);
                        }
                    }
                    if (activeRules.Count > 0) {
                        HashSet<string> running = NativeSystem.GetRunningProcessNames();
                        for (int i = 0; i < activeRules.Count; i++) {
                            AppRule r = activeRules[i];
                            string proc = r.processName.Trim();
                            if (proc.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) {
                                proc = proc.Substring(0, proc.Length - 4);
                            }
                            if (running.Contains(proc)) {
                                desiredProfile = ProfileNames.Normalize(r.targetProfile) ?? ProfileNames.Everyday;
                                conditionKey = "AppRule:" + proc.ToLowerInvariant();
                                reason = "App running: " + (string.IsNullOrWhiteSpace(r.name) ? proc : r.name);
                                canRestoreOnClear = r.restoreOnExit && auto.restorePreviousOnAppExit;
                                break;
                            }
                        }
                    }
                }

                // Priority 3: Charger AC / DC switch rule
                if (desiredProfile == null && auto.switchOnChargerChange) {
                    desiredProfile = metrics.IsPluggedIn
                        ? (ProfileNames.Normalize(auto.acProfile) ?? ProfileNames.Everyday)
                        : (ProfileNames.Normalize(auto.dcProfile) ?? ProfileNames.Everyday);
                    conditionKey = "Charger:" + (metrics.IsPluggedIn ? "AC" : "DC");
                    reason = metrics.IsPluggedIn ? "Plugged in (AC)" : "On battery (DC)";
                }

                // Clear manual override automatically if the triggering condition disappeared or changed.
                if (_isManualOverride && _overrideConditionKey != conditionKey) {
                    _isManualOverride = false;
                    _overrideConditionKey = null;
                    ConfigStore.Log("Automation", "Condition changed; manual override automatically cleared.");
                }

                _activeConditionKey = conditionKey;
                _activeRuleReason = reason;

                if (_isManualOverride) {
                    _activeRuleReason = "Override active (" + reason + ")";
                    NotifyStatus();
                    return;
                }

                // If previous app-rule ended and we captured a return profile, restore it cleanly.
                if (desiredProfile == null && !string.IsNullOrEmpty(_autoReturnProfile)) {
                    string restoreTarget = _autoReturnProfile;
                    if (restoreTarget == cfg.activeProfile) _autoReturnProfile = null;
                    if (restoreTarget != cfg.activeProfile && CanAutoSwitchNow()) {
                        _lastAutoSwitchAt = DateTime.Now;
                        ConfigStore.Log("Automation", "Auto-rule cleared; restoring previous profile: " + restoreTarget);
                        SwitchResult res = await BackendBridge.SwitchProfileAsync(restoreTarget, false, "AutoRestore").ConfigureAwait(false);
                        if (res.Success) {
                            _autoReturnProfile = null;
                            DispatchToUi(() => {
                                if (_onProfileAutoSwitched != null) _onProfileAutoSwitched(res.ProfileName, "Rule ended -> restored " + restoreTarget);
                            });
                        }
                    }
                    NotifyStatus();
                    return;
                }

                // Switch if a rule specifies a different profile.
                if (desiredProfile != null && desiredProfile != cfg.activeProfile) {
                    if (CanAutoSwitchNow()) {
                        if (canRestoreOnClear && string.IsNullOrEmpty(_autoReturnProfile)) {
                            _autoReturnProfile = cfg.activeProfile;
                        }
                        _lastAutoSwitchAt = DateTime.Now;
                        ConfigStore.Log("Automation", "Triggering auto-switch to " + desiredProfile + " (" + reason + ")");
                        SwitchResult res = await BackendBridge.SwitchProfileAsync(desiredProfile, false, "Auto:" + reason).ConfigureAwait(false);
                        if (res.Success) {
                            DispatchToUi(() => {
                                if (_onProfileAutoSwitched != null) _onProfileAutoSwitched(res.ProfileName, reason);
                            });
                        }
                    }
                } else if (powerSourceChanged && auto.reapplyOnPowerSourceChange) {
                    // Reapply current profile's AC or DC power mode & refresh rate cleanly.
                    if (CanAutoSwitchNow()) {
                        _lastAutoSwitchAt = DateTime.Now;
                        ConfigStore.Log("Automation", "Reapplying " + cfg.activeProfile + " for power source change (" + (metrics.IsPluggedIn ? "AC" : "DC") + ").");
                        SwitchResult res = await BackendBridge.SwitchProfileAsync(cfg.activeProfile, false, "PowerSourceChange").ConfigureAwait(false);
                        if (!res.Success) System.Threading.Interlocked.Exchange(ref _pendingPowerChange, 1);
                        if (res.Success) {
                            DispatchToUi(() => {
                                if (_onProfileAutoSwitched != null) _onProfileAutoSwitched(res.ProfileName, (metrics.IsPluggedIn ? "AC" : "DC") + " config applied");
                            });
                        }
                    } else {
                        System.Threading.Interlocked.Exchange(ref _pendingPowerChange, 1);
                    }
                }

                NotifyStatus();
            } catch (Exception ex) {
                ConfigStore.Log("Automation", "Evaluation warning: " + ex.Message);
            } finally {
                System.Threading.Interlocked.Exchange(ref _evaluating, 0);
            }
        }

        private bool CanAutoSwitchNow() {
            return !_disposed && (DateTime.Now - _lastAutoSwitchAt).TotalSeconds >= 2.0;
        }

        private void NotifyStatus() {
            AutomationStatusSnapshot snap = GetSnapshot();
            DispatchToUi(() => {
                if (_onStatusChanged != null) _onStatusChanged(snap);
            });
        }

        private void DispatchToUi(Action action) {
            try {
                if (!_disposed && _uiDispatcher != null && !_uiDispatcher.IsDisposed && _uiDispatcher.IsHandleCreated) {
                    _uiDispatcher.BeginInvoke(action);
                }
            } catch { }
        }

        public void Dispose() {
            _disposed = true;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            if (_pollTimer != null) {
                _pollTimer.Stop();
                _pollTimer.Dispose();
            }
        }
    }
}
