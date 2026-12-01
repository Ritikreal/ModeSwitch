using System;
using System.Collections.Generic;

namespace ModeSwitch {
    public static class ProfileNames {
        public const string Everyday = "Everyday";
        public const string Gaming = "Gaming";
        public const string Development = "Development";
        public const string Custom = "Custom";

        public static readonly string[] All = new string[] { Everyday, Gaming, Development, Custom };

        public static bool IsValid(string name) {
            return name == Everyday || name == Gaming || name == Development || name == Custom;
        }

        public static string Normalize(string name) {
            if (string.IsNullOrEmpty(name)) return Everyday;
            for (int i = 0; i < All.Length; i++) {
                if (string.Equals(All[i], name.Trim(), StringComparison.OrdinalIgnoreCase)) {
                    return All[i];
                }
            }
            return null;
        }
    }

    public static class PowerPreferenceNames {
        public const string BatterySaver = "BatterySaver";
        public const string Balanced = "Balanced";
        public const string Performance = "Performance";
        public const string Custom = "Custom";

        public static readonly string[] All = new string[] { BatterySaver, Balanced, Performance, Custom };

        public static string Normalize(string name) {
            if (string.IsNullOrEmpty(name)) return Balanced;
            string cleaned = name.Replace(" ", "").Trim();
            if (string.Equals(cleaned, "BestPowerEfficiency", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(cleaned, "BatterySaver", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(cleaned, "PowerSaver", StringComparison.OrdinalIgnoreCase)) {
                return BatterySaver;
            }
            if (string.Equals(cleaned, "Balanced", StringComparison.OrdinalIgnoreCase)) {
                return Balanced;
            }
            if (string.Equals(cleaned, "BestPerformance", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(cleaned, "Performance", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(cleaned, "HighPerformance", StringComparison.OrdinalIgnoreCase)) {
                return Performance;
            }
            if (string.Equals(cleaned, "Custom", StringComparison.OrdinalIgnoreCase)) {
                return Custom;
            }
            return Balanced;
        }

        public static string DisplayLabel(string name) {
            string norm = Normalize(name);
            if (norm == BatterySaver) return "Battery Saver";
            if (norm == Performance) return "Performance";
            if (norm == Custom) return "Custom";
            return "Balanced";
        }
    }

    public class PowerSourceProfileSettings {
        public string powerMode { get; set; }
        public int refreshRateHz { get; set; }
        public int gameMode { get; set; }
        public int gameDVR { get; set; }
        public string notifications { get; set; }
        // Null means preserve this device's current sleep setting.
        // 0 means Never. Windows sleep policy accepts whole minutes only.
        public int? sleepAfterMinutes { get; set; }
        // Opt-in app-controlled idle sleep; 0 = disabled, 15 = experimental 15-second sleep.
        public int sleepAfterSeconds { get; set; }

        public PowerSourceProfileSettings() {
            powerMode = PowerPreferenceNames.Balanced;
            refreshRateHz = 0;
            gameMode = 1;
            gameDVR = 1;
            notifications = "Normal";
            sleepAfterMinutes = null;
            sleepAfterSeconds = 0;
        }

        public PowerSourceProfileSettings Clone() {
            return new PowerSourceProfileSettings {
                powerMode = this.powerMode,
                refreshRateHz = this.refreshRateHz,
                gameMode = this.gameMode,
                gameDVR = this.gameDVR,
                notifications = this.notifications,
                sleepAfterMinutes = this.sleepAfterMinutes,
                sleepAfterSeconds = this.sleepAfterSeconds
            };
        }
    }

    public class ProfileDefinition {
        public string description { get; set; }
        public string powerOverlay { get; set; }
        public int gameMode { get; set; }
        public int gameDVR { get; set; }
        public string notifications { get; set; }
        public bool allowOllama { get; set; }
        public bool allowDocker { get; set; }
        public PowerSourceProfileSettings ac { get; set; }
        public PowerSourceProfileSettings dc { get; set; }

        public ProfileDefinition() {
            description = "";
            powerOverlay = PowerPreferenceNames.Balanced;
            gameMode = 1;
            gameDVR = 1;
            notifications = "Normal";
            allowOllama = false;
            allowDocker = false;
            ac = new PowerSourceProfileSettings();
            dc = new PowerSourceProfileSettings();
        }
    }

    public class AppRule {
        public string name { get; set; }
        public string processName { get; set; }
        public string targetProfile { get; set; }
        public bool restoreOnExit { get; set; }
        public bool enabled { get; set; }

        public AppRule() {
            name = "";
            processName = "";
            targetProfile = ProfileNames.Gaming;
            restoreOnExit = true;
            enabled = true;
        }
    }

    public class AutomationConfig {
        public bool enabled { get; set; }
        public bool reapplyOnPowerSourceChange { get; set; }
        public bool switchOnChargerChange { get; set; }
        public string acProfile { get; set; }
        public string dcProfile { get; set; }
        public bool batteryLowEnabled { get; set; }
        public int batteryLowThreshold { get; set; }
        public string batteryLowProfile { get; set; }
        public bool restorePreviousOnAppExit { get; set; }
        public bool pauseOnManualOverride { get; set; }

        public AutomationConfig() {
            enabled = true;
            reapplyOnPowerSourceChange = true;
            switchOnChargerChange = false;
            acProfile = ProfileNames.Everyday;
            dcProfile = ProfileNames.Everyday;
            batteryLowEnabled = true;
            batteryLowThreshold = 20;
            batteryLowProfile = ProfileNames.Everyday;
            restorePreviousOnAppExit = true;
            pauseOnManualOverride = true;
        }
    }

    public class CustomPowerPreferenceConfig {
        public string acPowerMode { get; set; }
        public string dcPowerMode { get; set; }
        public int acRefreshRateHz { get; set; }
        public int dcRefreshRateHz { get; set; }

        public CustomPowerPreferenceConfig() {
            acPowerMode = PowerPreferenceNames.Performance;
            dcPowerMode = PowerPreferenceNames.BatterySaver;
            acRefreshRateHz = 0;
            dcRefreshRateHz = 0;
        }
    }

    public class AppConfig {
        public bool sleepDefaultsMigrated { get; set; }
        public string activeProfile { get; set; }
        public string previousProfile { get; set; }
        public string activePowerPreference { get; set; }
        public bool autostartWithWindows { get; set; }
        public bool startMinimized { get; set; }
        public bool minimizeToTray { get; set; }
        public string wslMemoryLimit { get; set; }
        public int wslProcessors { get; set; }
        public List<string> gamingCloseApprovedApps { get; set; }
        public bool promptBeforeClosingGamingApps { get; set; }
        public CustomPowerPreferenceConfig customPowerPreference { get; set; }
        public AutomationConfig automation { get; set; }
        public List<AppRule> appRules { get; set; }
        public Dictionary<string, ProfileDefinition> profiles { get; set; }

        public AppConfig() {
            activeProfile = ProfileNames.Everyday;
            previousProfile = ProfileNames.Everyday;
            activePowerPreference = PowerPreferenceNames.Balanced;
            autostartWithWindows = false;
            startMinimized = false;
            minimizeToTray = true;
            wslMemoryLimit = "8GB";
            wslProcessors = 8;
            gamingCloseApprovedApps = new List<string> { "Discord", "Spotify", "Free Download Manager" };
            promptBeforeClosingGamingApps = true;
            customPowerPreference = new CustomPowerPreferenceConfig();
            automation = new AutomationConfig();
            appRules = new List<AppRule>();
            profiles = new Dictionary<string, ProfileDefinition>(StringComparer.OrdinalIgnoreCase);
        }
    }

    public class HardwareCapabilities {
        public bool SupportsOverlaySchemes { get; set; }
        public List<string> AvailableSchemes { get; set; }
        public List<string> SupportedPowerModes { get; set; }
        public bool HasAmdPowerSlider { get; set; }
        public int DisplayWidth { get; set; }
        public int DisplayHeight { get; set; }
        public int CurrentRefreshRateHz { get; set; }
        public List<int> SupportedRefreshRatesHz { get; set; }
        public bool IsAtlasOS { get; set; }
        public string WindowsVersion { get; set; }
        public List<string> DetectedDevTools { get; set; }
        public List<string> ActiveComPorts { get; set; }
        public bool HasDockerInstalled { get; set; }
        public bool HasOllamaInstalled { get; set; }

        public HardwareCapabilities() {
            AvailableSchemes = new List<string>();
            SupportedPowerModes = new List<string>();
            SupportedRefreshRatesHz = new List<int>();
            DetectedDevTools = new List<string>();
            ActiveComPorts = new List<string>();
            WindowsVersion = "Unknown";
        }
    }

    public class SystemMetrics {
        public DateTime Timestamp { get; set; }
        public double CpuPercent { get; set; }
        public long RamUsedMb { get; set; }
        public long RamTotalMb { get; set; }
        public double RamPercent { get; set; }
        public bool HasBattery { get; set; }
        public bool IsPluggedIn { get; set; }
        public int BatteryPercent { get; set; }
        public string BatteryChargeState { get; set; }
        public int BatterySecondsRemaining { get; set; }
        public string ActiveSchemeName { get; set; }
        public string ActiveSchemeGuid { get; set; }
        public string ActivePowerMode { get; set; }
        public string ActiveOverlayGuid { get; set; }
        public int DisplayWidth { get; set; }
        public int DisplayHeight { get; set; }
        public int RefreshRateHz { get; set; }
        public bool DockerRunning { get; set; }
        public bool OllamaRunning { get; set; }
        public List<string> ActiveComPorts { get; set; }
        public string DefenderState { get; set; }
        public string FirewallState { get; set; }
        public string WindowsUpdateState { get; set; }
        public string AmdPmfState { get; set; }

        public SystemMetrics() {
            ActiveComPorts = new List<string>();
            BatteryChargeState = "Unknown";
            ActiveSchemeName = "Unknown";
            ActiveSchemeGuid = "";
            ActivePowerMode = "Unknown";
            ActiveOverlayGuid = "";
            DefenderState = "Unknown";
            FirewallState = "Unknown";
            WindowsUpdateState = "Unknown";
            AmdPmfState = "Unknown";
        }
    }

    public class SleepBaselineInfo {
        public long acSeconds { get; set; }
        public long dcSeconds { get; set; }
    }

    public class BaselineSnapshot {
        // Per-scheme original sleep settings, captured once before any changes.
        public Dictionary<string, SleepBaselineInfo> sleepBaselines { get; set; }
        public string recordedAt { get; set; }
        public string activeSchemeGuid { get; set; }
        public string activeOverlayGuid { get; set; }
        public string activeOverlayAcGuid { get; set; }
        public string activeOverlayDcGuid { get; set; }
        public int displayWidth { get; set; }
        public int displayHeight { get; set; }
        public int displayRefreshRateHz { get; set; }
        public bool gameModeExisted { get; set; }
        public int allowAutoGameMode { get; set; }
        public bool gameDvrExisted { get; set; }
        public int gameDvrEnabled { get; set; }
        public bool appCaptureExisted { get; set; }
        public int appCaptureEnabled { get; set; }
        public bool notificationSoundExisted { get; set; }
        public int notificationSoundValue { get; set; }
        public bool autostartExisted { get; set; }
        public string autostartValue { get; set; }
    }

    public class SwitchResult {
        public bool Success { get; set; }
        public string ProfileName { get; set; }
        public string Message { get; set; }
        public string AppliedPowerMode { get; set; }
        public int AppliedRefreshRateHz { get; set; }
        public bool RefreshRateChanged { get; set; }
        public string RefreshRateNote { get; set; }
    }
}
