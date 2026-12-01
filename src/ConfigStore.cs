using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace ModeSwitch {
    public static class ConfigStore {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "ModeSwitch";
        private const int MaxBackups = 15;

        public static readonly string RootPath = AppDomain.CurrentDomain.BaseDirectory;
        public static readonly string ConfigPath = Path.Combine(RootPath, "config.json");
        public static readonly string HistoryPath = Path.Combine(RootPath, "state_history.json");
        public static readonly string BackupDir = Path.Combine(RootPath, "backups");
        public static readonly string OriginalBaselinePath = Path.Combine(BackupDir, "original_baseline.json");
        public static readonly string LogDir = Path.Combine(RootPath, "logs");
        public static readonly string LogPath = Path.Combine(LogDir, "modeswitch.log");

        private static readonly object IoLock = new object();
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        private static JavaScriptSerializer CreateSerializer() {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = 4 * 1024 * 1024;
            return js;
        }

        public static void Log(string source, string message) {
            try {
                lock (IoLock) {
                    if (!Directory.Exists(LogDir)) Directory.CreateDirectory(LogDir);
                    File.AppendAllText(
                        LogPath,
                        "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] [" + source + "] " + message + Environment.NewLine,
                        Utf8NoBom);
                }
            } catch { }
        }

        public static AppConfig LoadConfig() {
            lock (IoLock) {
                AppConfig cfg = null;
                try {
                    if (File.Exists(ConfigPath)) {
                        string raw = File.ReadAllText(ConfigPath, Encoding.UTF8);
                        if (!string.IsNullOrWhiteSpace(raw)) {
                            cfg = CreateSerializer().Deserialize<AppConfig>(raw);
                        }
                    }
                } catch (Exception ex) {
                    Log("Config", "Error reading config.json, using safe defaults: " + ex.Message);
                }
                if (cfg == null) cfg = new AppConfig();
                EnsureDefaults(cfg);
                return cfg;
            }
        }

        public static bool SaveConfig(AppConfig cfg, bool createBackup, string backupReason) {
            if (cfg == null) return false;
            EnsureDefaults(cfg);
            SyncLegacyFields(cfg);

            lock (IoLock) {
                try {
                    if (createBackup && File.Exists(ConfigPath)) {
                        CreateConfigBackupInternal(backupReason ?? "update");
                    }
                    string json = FormatPrettyJson(CreateSerializer().Serialize(cfg));
                    WriteAtomic(ConfigPath, json);
                    return true;
                } catch (Exception ex) {
                    Log("Config", "Failed to save config.json: " + ex.Message);
                    return false;
                }
            }
        }

        public static void EnsureDefaults(AppConfig cfg) {
            string normActive = ProfileNames.Normalize(cfg.activeProfile);
            cfg.activeProfile = normActive ?? ProfileNames.Everyday;

            string normPrev = ProfileNames.Normalize(cfg.previousProfile);
            cfg.previousProfile = normPrev ?? ProfileNames.Everyday;

            cfg.activePowerPreference = PowerPreferenceNames.Normalize(cfg.activePowerPreference);
            if (string.IsNullOrWhiteSpace(cfg.wslMemoryLimit)) cfg.wslMemoryLimit = "8GB";
            if (cfg.wslProcessors <= 0) cfg.wslProcessors = 8;
            if (cfg.gamingCloseApprovedApps == null) {
                cfg.gamingCloseApprovedApps = new List<string> { "Discord", "Spotify", "Free Download Manager" };
            }
            if (cfg.customPowerPreference == null) cfg.customPowerPreference = new CustomPowerPreferenceConfig();
            cfg.customPowerPreference.acPowerMode = PowerPreferenceNames.Normalize(cfg.customPowerPreference.acPowerMode);
            cfg.customPowerPreference.dcPowerMode = PowerPreferenceNames.Normalize(cfg.customPowerPreference.dcPowerMode);

            if (cfg.automation == null) cfg.automation = new AutomationConfig();
            cfg.automation.acProfile = ProfileNames.Normalize(cfg.automation.acProfile) ?? ProfileNames.Everyday;
            cfg.automation.dcProfile = ProfileNames.Normalize(cfg.automation.dcProfile) ?? ProfileNames.Everyday;
            cfg.automation.batteryLowProfile = ProfileNames.Normalize(cfg.automation.batteryLowProfile) ?? ProfileNames.Everyday;
            if (cfg.automation.batteryLowThreshold < 5) cfg.automation.batteryLowThreshold = 5;
            if (cfg.automation.batteryLowThreshold > 95) cfg.automation.batteryLowThreshold = 95;

            if (cfg.appRules == null) cfg.appRules = new List<AppRule>();
            for (int i = 0; i < cfg.appRules.Count; i++) {
                AppRule r = cfg.appRules[i];
                if (r != null) {
                    r.targetProfile = ProfileNames.Normalize(r.targetProfile) ?? ProfileNames.Everyday;
                    if (r.processName != null) r.processName = r.processName.Trim();
                }
            }

            if (cfg.profiles == null) {
                cfg.profiles = new Dictionary<string, ProfileDefinition>(StringComparer.OrdinalIgnoreCase);
            }

            bool assignSleepDefaults = !cfg.sleepDefaultsMigrated;
            EnsureProfile(cfg.profiles, ProfileNames.Everyday,
                "Balanced, familiar Windows defaults without touching dev workloads.",
                PowerPreferenceNames.Balanced, 1, 1, "Normal", false, false,
                PowerPreferenceNames.Balanced, 0,
                PowerPreferenceNames.BatterySaver, 60, assignSleepDefaults);

            EnsureProfile(cfg.profiles, ProfileNames.Gaming,
                "Focused gaming setup: performance power, Game Mode on, GameDVR off.",
                PowerPreferenceNames.Performance, 1, 0, "FocusAssist", false, false,
                PowerPreferenceNames.Performance, 120,
                PowerPreferenceNames.Balanced, 60, assignSleepDefaults);

            EnsureProfile(cfg.profiles, ProfileNames.Development,
                "Developer workspace with hardware/tool detection; Docker & Ollama stay manual.",
                PowerPreferenceNames.Balanced, 1, 1, "Normal", false, false,
                PowerPreferenceNames.Balanced, 120,
                PowerPreferenceNames.BatterySaver, 60, assignSleepDefaults);

            EnsureProfile(cfg.profiles, ProfileNames.Custom,
                "User-defined AC/DC power mode, refresh rate, and Windows behavior.",
                PowerPreferenceNames.Custom, 1, 1, "Normal", false, false,
                PowerPreferenceNames.Performance, 0,
                PowerPreferenceNames.BatterySaver, 60, assignSleepDefaults);
            cfg.sleepDefaultsMigrated = true;
        }

        private static void EnsureProfile(
            Dictionary<string, ProfileDefinition> map,
            string key,
            string desc,
            string legacyOverlay,
            int gameMode,
            int gameDvr,
            string notifications,
            bool allowOllama,
            bool allowDocker,
            string acPowerMode,
            int acHz,
            string dcPowerMode,
            int dcHz,
            bool assignSleepDefaults) {

            ProfileDefinition def = null;
            if (!map.TryGetValue(key, out def) || def == null) {
                def = new ProfileDefinition {
                    description = desc,
                    powerOverlay = legacyOverlay,
                    gameMode = gameMode,
                    gameDVR = gameDvr,
                    notifications = notifications,
                    allowOllama = allowOllama,
                    allowDocker = allowDocker
                };
                // Only new profiles should receive default AC/DC settings.
                // ProfileDefinition itself creates generic Balanced settings, so clear
                // them here to allow the intended per-profile defaults to populate.
                def.ac = null;
                def.dc = null;
                map[key] = def;
            }
            if (string.IsNullOrWhiteSpace(def.description)) def.description = desc;

            if (def.ac == null) {
                def.ac = new PowerSourceProfileSettings {
                    powerMode = string.IsNullOrEmpty(def.powerOverlay) ? acPowerMode : PowerPreferenceNames.Normalize(def.powerOverlay),
                    refreshRateHz = acHz,
                    gameMode = def.gameMode,
                    gameDVR = def.gameDVR,
                    notifications = string.IsNullOrEmpty(def.notifications) ? notifications : def.notifications
                };
            }
            if (def.dc == null) {
                def.dc = new PowerSourceProfileSettings {
                    powerMode = dcPowerMode,
                    refreshRateHz = dcHz,
                    gameMode = def.gameMode,
                    gameDVR = def.gameDVR,
                    notifications = string.IsNullOrEmpty(def.notifications) ? notifications : def.notifications
                };
            }

            def.ac.powerMode = PowerPreferenceNames.Normalize(def.ac.powerMode);
            def.dc.powerMode = PowerPreferenceNames.Normalize(def.dc.powerMode);
            // Migration for older configs: preserve current Windows timeout unless explicitly configured.
            // Gaming: no idle sleep; Development: 30 minutes; Everyday: preserve until user sets it.
            if (assignSleepDefaults && key == ProfileNames.Everyday) {
                if (!def.ac.sleepAfterMinutes.HasValue) def.ac.sleepAfterMinutes = 30;
                if (!def.dc.sleepAfterMinutes.HasValue) def.dc.sleepAfterMinutes = 15;
            } else if (assignSleepDefaults && key == ProfileNames.Gaming) {
                if (!def.ac.sleepAfterMinutes.HasValue) def.ac.sleepAfterMinutes = 0;
                if (!def.dc.sleepAfterMinutes.HasValue) def.dc.sleepAfterMinutes = 0;
            } else if (assignSleepDefaults && key == ProfileNames.Development) {
                if (!def.ac.sleepAfterMinutes.HasValue) def.ac.sleepAfterMinutes = 30;
                if (!def.dc.sleepAfterMinutes.HasValue) def.dc.sleepAfterMinutes = 30;
            }
            if (def.ac.sleepAfterMinutes.HasValue && (def.ac.sleepAfterMinutes < 0 || def.ac.sleepAfterMinutes > 1440)) def.ac.sleepAfterMinutes = null;
            if (def.ac.sleepAfterSeconds != 15) def.ac.sleepAfterSeconds = 0;
            if (def.dc.sleepAfterMinutes.HasValue && (def.dc.sleepAfterMinutes < 0 || def.dc.sleepAfterMinutes > 1440)) def.dc.sleepAfterMinutes = null;
            if (def.dc.sleepAfterSeconds != 15) def.dc.sleepAfterSeconds = 0;
            if (string.IsNullOrEmpty(def.ac.notifications)) def.ac.notifications = "Normal";
            if (string.IsNullOrEmpty(def.dc.notifications)) def.dc.notifications = "Normal";
        }

        private static void SyncLegacyFields(AppConfig cfg) {
            foreach (KeyValuePair<string, ProfileDefinition> kv in cfg.profiles) {
                if (kv.Value != null && kv.Value.ac != null) {
                    kv.Value.powerOverlay = kv.Value.ac.powerMode;
                    kv.Value.gameMode = kv.Value.ac.gameMode;
                    kv.Value.gameDVR = kv.Value.ac.gameDVR;
                    kv.Value.notifications = kv.Value.ac.notifications;
                }
            }
        }

        public static BaselineSnapshot EnsureBaselineCaptured(bool forceOverwrite) {
            lock (IoLock) {
                try {
                    if (!forceOverwrite && File.Exists(OriginalBaselinePath)) {
                        string existingRaw = File.ReadAllText(OriginalBaselinePath, Encoding.UTF8);
                        BaselineSnapshot existing = CreateSerializer().Deserialize<BaselineSnapshot>(existingRaw);
                        if (existing != null && !string.IsNullOrEmpty(existing.recordedAt)) {
                            return existing;
                        }
                    }

                    BaselineSnapshot snap = CaptureCurrentSnapshot();
                    if (!Directory.Exists(BackupDir)) Directory.CreateDirectory(BackupDir);
                    string json = FormatPrettyJson(CreateSerializer().Serialize(snap));
                    WriteAtomic(OriginalBaselinePath, json);
                    Log("Backup", "Captured original Windows baseline to " + OriginalBaselinePath);
                    return snap;
                } catch (Exception ex) {
                    Log("Backup", "Failed to capture baseline: " + ex.Message);
                    return null;
                }
            }
        }

        public static BaselineSnapshot LoadBaseline() {
            lock (IoLock) {
                try {
                    if (!File.Exists(OriginalBaselinePath)) return null;
                    string raw = File.ReadAllText(OriginalBaselinePath, Encoding.UTF8);
                    return CreateSerializer().Deserialize<BaselineSnapshot>(raw);
                } catch {
                    return null;
                }
            }
        }

        private static BaselineSnapshot CaptureCurrentSnapshot() {
            BaselineSnapshot snap = new BaselineSnapshot();
            snap.recordedAt = DateTime.Now.ToString("o");
            snap.activeSchemeGuid = NativeSystem.GetActivePowerSchemeGuid().ToString();
            snap.activeOverlayGuid = NativeSystem.GetActiveOverlayGuid().ToString();

            int w, h, hz;
            NativeSystem.GetCurrentDisplayMode(out w, out h, out hz);
            snap.displayWidth = w;
            snap.displayHeight = h;
            snap.displayRefreshRateHz = hz;

            bool existed;
            int val;
            NativeSystem.ReadRegistryDword(@"Software\Microsoft\GameBar", "AllowAutoGameMode", out existed, out val);
            snap.gameModeExisted = existed;
            snap.allowAutoGameMode = val;

            NativeSystem.ReadRegistryDword(@"System\GameConfigStore", "GameDVR_Enabled", out existed, out val);
            snap.gameDvrExisted = existed;
            snap.gameDvrEnabled = val;

            NativeSystem.ReadRegistryDword(@"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", out existed, out val);
            snap.appCaptureExisted = existed;
            snap.appCaptureEnabled = val;

            NativeSystem.ReadRegistryDword(@"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings", "NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND", out existed, out val);
            snap.notificationSoundExisted = existed;
            snap.notificationSoundValue = val;

            try {
                using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, false)) {
                    object raw = runKey != null ? runKey.GetValue(RunValueName) : null;
                    snap.autostartExisted = raw != null;
                    snap.autostartValue = raw != null ? raw.ToString() : "";
                }
            } catch { }

            return snap;
        }

        public static string CreateConfigBackup(string reason) {
            lock (IoLock) {
                return CreateConfigBackupInternal(reason);
            }
        }

        private static string CreateConfigBackupInternal(string reason) {
            try {
                if (!File.Exists(ConfigPath)) return null;
                if (!Directory.Exists(BackupDir)) Directory.CreateDirectory(BackupDir);
                string safeReason = SanitizeTag(reason);
                string fileName = "config_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_" + safeReason + ".json";
                string target = Path.Combine(BackupDir, fileName);
                File.Copy(ConfigPath, target, true);
                PruneOldBackups();
                Log("Backup", "Created configuration backup: " + fileName);
                return target;
            } catch (Exception ex) {
                Log("Backup", "Failed to create config backup: " + ex.Message);
                return null;
            }
        }

        public static List<string> ListConfigBackups() {
            lock (IoLock) {
                List<string> results = new List<string>();
                try {
                    if (!Directory.Exists(BackupDir)) return results;
                    string[] files = Directory.GetFiles(BackupDir, "config_*.json");
                    Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                    Array.Reverse(files);
                    for (int i = 0; i < files.Length; i++) {
                        results.Add(Path.GetFileName(files[i]));
                    }
                } catch { }
                return results;
            }
        }

        public static bool RestoreConfigBackup(string fileName, out string message) {
            message = null;
            if (string.IsNullOrWhiteSpace(fileName)) {
                message = "No backup selected.";
                return false;
            }
            lock (IoLock) {
                try {
                    string safeName = Path.GetFileName(fileName);
                    string source = Path.Combine(BackupDir, safeName);
                    if (!File.Exists(source)) {
                        message = "Backup file not found: " + safeName;
                        return false;
                    }
                    string raw = File.ReadAllText(source, Encoding.UTF8);
                    AppConfig parsed = CreateSerializer().Deserialize<AppConfig>(raw);
                    if (parsed == null) {
                        message = "Selected backup is not valid ModeSwitch JSON.";
                        return false;
                    }
                    EnsureDefaults(parsed);
                    if (File.Exists(ConfigPath)) CreateConfigBackupInternal("pre_restore");
                    string formatted = FormatPrettyJson(CreateSerializer().Serialize(parsed));
                    WriteAtomic(ConfigPath, formatted);
                    message = "Restored configuration from " + safeName;
                    Log("Backup", message);
                    return true;
                } catch (Exception ex) {
                    message = "Restore failed: " + ex.Message;
                    Log("Backup", message);
                    return false;
                }
            }
        }

        public static bool IsAutostartEnabled() {
            try {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false)) {
                    return key != null && key.GetValue(RunValueName) != null;
                }
            } catch {
                return false;
            }
        }

        public static bool SetAutostart(bool enabled, out string error) {
            error = null;
            try {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath)) {
                    if (key == null) {
                        error = "Could not open HKCU Run key.";
                        return false;
                    }
                    if (enabled) {
                        string exePath = System.Windows.Forms.Application.ExecutablePath;
                        key.SetValue(RunValueName, "\"" + exePath + "\" --minimized", RegistryValueKind.String);
                    } else {
                        if (key.GetValue(RunValueName) != null) key.DeleteValue(RunValueName, false);
                    }
                }
                Log("Settings", "Autostart with Windows set to " + enabled);
                return true;
            } catch (Exception ex) {
                error = ex.Message;
                Log("Settings", "Failed to update autostart: " + ex.Message);
                return false;
            }
        }

        private static void PruneOldBackups() {
            try {
                string[] files = Directory.GetFiles(BackupDir, "config_*.json");
                if (files.Length <= MaxBackups) return;
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                int removeCount = files.Length - MaxBackups;
                for (int i = 0; i < removeCount; i++) {
                    try { File.Delete(files[i]); } catch { }
                }
            } catch { }
        }

        private static string SanitizeTag(string tag) {
            if (string.IsNullOrWhiteSpace(tag)) return "manual";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < tag.Length; i++) {
                char c = tag[i];
                if (char.IsLetterOrDigit(c) || c == '_' || c == '-') sb.Append(c);
            }
            return sb.Length > 0 ? sb.ToString() : "manual";
        }

        private static void WriteAtomic(string path, string content) {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, content, Utf8NoBom);
            if (File.Exists(path)) {
                File.Replace(tmp, path, null);
            } else {
                File.Move(tmp, path);
            }
        }

        public static string FormatPrettyJson(string json) {
            if (string.IsNullOrEmpty(json)) return "{}";
            StringBuilder sb = new StringBuilder(json.Length * 2);
            bool inQuotes = false;
            int indent = 0;
            for (int i = 0; i < json.Length; i++) {
                char ch = json[i];
                if (ch == '"' && !IsEscapedQuote(json, i)) {
                    inQuotes = !inQuotes;
                    sb.Append(ch);
                    continue;
                }
                if (inQuotes) {
                    sb.Append(ch);
                    continue;
                }
                if (ch == '{' || ch == '[') {
                    sb.Append(ch);
                    if (i + 1 < json.Length && json[i + 1] != '}' && json[i + 1] != ']') {
                        sb.AppendLine();
                        indent++;
                        AppendIndent(sb, indent);
                    }
                } else if (ch == '}' || ch == ']') {
                    if (i > 0 && json[i - 1] != '{' && json[i - 1] != '[') {
                        sb.AppendLine();
                        indent = Math.Max(0, indent - 1);
                        AppendIndent(sb, indent);
                    }
                    sb.Append(ch);
                } else if (ch == ',') {
                    sb.Append(ch);
                    sb.AppendLine();
                    AppendIndent(sb, indent);
                } else if (ch == ':') {
                    sb.Append(": ");
                } else if (!char.IsWhiteSpace(ch)) {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }

        private static bool IsEscapedQuote(string text, int index) {
            int backslashes = 0;
            for (int j = index - 1; j >= 0 && text[j] == '\\'; j--) {
                backslashes++;
            }
            return (backslashes % 2) == 1;
        }

        private static void AppendIndent(StringBuilder sb, int indent) {
            for (int i = 0; i < indent; i++) sb.Append("  ");
        }
    }
}
