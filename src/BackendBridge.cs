using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ModeSwitch {
    public static class BackendBridge {
        private const int ProfileTimeoutMs = 45000;
        private const int MaxLoggedOutput = 8000;

        private static readonly string RootPath = AppDomain.CurrentDomain.BaseDirectory;
        private static readonly string ScriptPath = Path.Combine(RootPath, "core", "ProfileEngine.ps1");
        private static readonly SemaphoreSlim SwitchLock = new SemaphoreSlim(1, 1);

        public static string GetActiveProfile() {
            AppConfig cfg = ConfigStore.LoadConfig();
            return cfg.activeProfile ?? ProfileNames.Everyday;
        }

        public static async Task<SwitchResult> SwitchProfileAsync(string profileName, bool closeOptionalApps, string triggerSource) {
            string normalized = ProfileNames.Normalize(profileName);
            if (normalized == null) {
                ConfigStore.Log("Bridge", "Rejected invalid profile name: '" + (profileName ?? "<null>") + "'.");
                return new SwitchResult { Success = false, ProfileName = profileName, Message = "Invalid profile name." };
            }

            await SwitchLock.WaitAsync().ConfigureAwait(false);
            try {
                ConfigStore.EnsureBaselineCaptured(false);

                AppConfig cfg = ConfigStore.LoadConfig();
                bool pluggedIn = NativeSystem.IsPluggedIn();
                string powerSource = pluggedIn ? "AC" : "DC";

                ProfileDefinition def = null;
                cfg.profiles.TryGetValue(normalized, out def);
                PowerSourceProfileSettings srcSettings = def != null ? (pluggedIn ? def.ac : def.dc) : new PowerSourceProfileSettings();
                if (srcSettings == null) srcSettings = new PowerSourceProfileSettings();

                string resolvedPowerMode = ResolveEffectivePowerMode(cfg, srcSettings.powerMode, pluggedIn);
                int targetHz = srcSettings.refreshRateHz;
                if (srcSettings.powerMode == PowerPreferenceNames.Custom && cfg.customPowerPreference != null) {
                    int customHz = pluggedIn ? cfg.customPowerPreference.acRefreshRateHz : cfg.customPowerPreference.dcRefreshRateHz;
                    if (customHz > 0) targetHz = customHz;
                }

                string command =
                    ". '" + EscapePowerShellString(ScriptPath) + "'; " +
                    "if (-not (Apply-Profile -ProfileName '" + normalized + "' -PowerSource '" + powerSource + "'" +
                    (closeOptionalApps ? " -CloseOptionalApps" : "") + " -Quiet)) { exit 2 }";

                bool psOk = await RunPowerShellCommandAsync("profile:" + normalized + " (" + (triggerSource ?? "Manual") + ")", command).ConfigureAwait(false);
                if (!psOk) {
                    return new SwitchResult {
                        Success = false,
                        ProfileName = normalized,
                        Message = "ProfileEngine rejected or failed applying " + normalized + ". See logs\\modeswitch.log."
                    };
                }

                // The PowerShell engine has already applied the power preference.
                // Avoid repeating a second power-scheme change on every switch.

                string hzNote = "Keep current";
                bool hzChanged = false;
                int currentW, currentH, currentHz;
                NativeSystem.GetCurrentDisplayMode(out currentW, out currentH, out currentHz);
                if (targetHz > 0 && targetHz != currentHz) {
                    string hzMsg;
                    hzChanged = NativeSystem.SetDisplayRefreshRate(targetHz, out hzMsg);
                    hzNote = hzMsg;
                    ConfigStore.Log("Bridge", "Display refresh rate (" + targetHz + " Hz): " + hzMsg);
                }

                // Sync activePowerPreference in config.json without creating noisy backup on routine switch.
                AppConfig updated = ConfigStore.LoadConfig();
                updated.activePowerPreference = PowerPreferenceNames.Normalize(srcSettings.powerMode);
                ConfigStore.SaveConfig(updated, false, null);

                int curW, curH, curHz;
                NativeSystem.GetCurrentDisplayMode(out curW, out curH, out curHz);
                string activeOverlay = NativeSystem.MapOverlayToLabel(NativeSystem.GetActiveOverlayGuid());

                ConfigStore.Log("Bridge", "Verified switch -> Profile=" + updated.activeProfile + ", Source=" + powerSource + ", Power=" + activeOverlay + ", Display=" + curHz + "Hz.");

                return new SwitchResult {
                    Success = string.Equals(updated.activeProfile, normalized, StringComparison.OrdinalIgnoreCase),
                    ProfileName = updated.activeProfile,
                    AppliedPowerMode = activeOverlay,
                    AppliedRefreshRateHz = curHz,
                    RefreshRateChanged = hzChanged,
                    RefreshRateNote = hzNote,
                    Message = normalized + " active (" + powerSource + " · " + PowerPreferenceNames.DisplayLabel(activeOverlay) + " · " + curHz + " Hz)"
                };
            } finally {
                SwitchLock.Release();
            }
        }

        public static async Task<SwitchResult> SetPowerPreferenceAsync(string preference) {
            string norm = PowerPreferenceNames.Normalize(preference);
            await SwitchLock.WaitAsync().ConfigureAwait(false);
            try {
                ConfigStore.EnsureBaselineCaptured(false);
                AppConfig cfg = ConfigStore.LoadConfig();
                bool pluggedIn = NativeSystem.IsPluggedIn();
                string effectiveMode = ResolveEffectivePowerMode(cfg, norm, pluggedIn);

                string err = null;
                bool ok = await Task.Run(() => NativeSystem.SetPowerModePreference(effectiveMode, out err)).ConfigureAwait(false);
                if (!ok) {
                    ConfigStore.Log("Bridge", "Failed to apply power preference '" + norm + "': " + err);
                    return new SwitchResult { Success = false, Message = err ?? "Could not change power mode." };
                }

                int targetHz = 0;
                if (norm == PowerPreferenceNames.Custom && cfg.customPowerPreference != null) {
                    targetHz = pluggedIn ? cfg.customPowerPreference.acRefreshRateHz : cfg.customPowerPreference.dcRefreshRateHz;
                }
                string hzNote = "";
                if (targetHz > 0) {
                    string hzMsg;
                    NativeSystem.SetDisplayRefreshRate(targetHz, out hzMsg);
                    hzNote = " · " + hzMsg;
                }

                cfg.activePowerPreference = norm;
                ConfigStore.SaveConfig(cfg, false, null);

                string verified = NativeSystem.MapOverlayToLabel(NativeSystem.GetActiveOverlayGuid());
                ConfigStore.Log("Bridge", "Independent power preference set to " + norm + " (effective: " + verified + ").");
                return new SwitchResult {
                    Success = true,
                    ProfileName = cfg.activeProfile,
                    AppliedPowerMode = verified,
                    Message = "Power mode: " + PowerPreferenceNames.DisplayLabel(norm) + hzNote
                };
            } finally {
                SwitchLock.Release();
            }
        }

        public static async Task<SwitchResult> SetRefreshRateAsync(int hz) {
            await SwitchLock.WaitAsync().ConfigureAwait(false);
            try {
                ConfigStore.EnsureBaselineCaptured(false);
                string msg = null;
                bool ok = NativeSystem.SetDisplayRefreshRate(hz, out msg);
                int w, h, actualHz;
                NativeSystem.GetCurrentDisplayMode(out w, out h, out actualHz);
                ConfigStore.Log("Bridge", "Refresh rate request (" + hz + " Hz): ok=" + ok + " -> " + msg);
                return new SwitchResult {
                    Success = ok,
                    AppliedRefreshRateHz = actualHz,
                    RefreshRateChanged = ok,
                    RefreshRateNote = msg,
                    Message = msg
                };
            } finally {
                SwitchLock.Release();
            }
        }

        public static async Task<SwitchResult> RestorePreviousProfileAsync() {
            AppConfig cfg = ConfigStore.LoadConfig();
            string target = ProfileNames.Normalize(cfg.previousProfile);
            if (target == null || target == cfg.activeProfile) {
                return new SwitchResult {
                    Success = false,
                    Message = "No different previous profile recorded to restore."
                };
            }
            return await SwitchProfileAsync(target, false, "RestorePrevious").ConfigureAwait(false);
        }

        public static async Task<SwitchResult> RestoreOriginalWindowsSettingsAsync() {
            await SwitchLock.WaitAsync().ConfigureAwait(false);
            try {
                BaselineSnapshot snap = ConfigStore.LoadBaseline();
                if (snap == null) {
                    return new SwitchResult {
                        Success = false,
                        Message = "No captured original baseline found in backups\\original_baseline.json."
                    };
                }

                ConfigStore.CreateConfigBackup("before_baseline_restore");
                List<string> notes = new List<string>();
                List<string> failures = new List<string>();

                // 1. Power scheme
                Guid schemeGuid;
                if (Guid.TryParse(snap.activeSchemeGuid, out schemeGuid) && schemeGuid != Guid.Empty) {
                    string err;
                    if (NativeSystem.SetActivePowerScheme(schemeGuid, out err)) notes.Add("Power scheme restored");
                    else failures.Add("Power scheme: " + err);
                }

                // Restore the exact AC/DC sleep timeouts for every scheme this app modified.
                if (snap.sleepBaselines != null) {
                    foreach (KeyValuePair<string, SleepBaselineInfo> entry in snap.sleepBaselines) {
                        Guid originalScheme;
                        if (!Guid.TryParse(entry.Key, out originalScheme) || originalScheme == Guid.Empty || entry.Value == null) continue;
                        string sleepError;
                        if (NativeSystem.RestoreSleepPolicy(originalScheme,
                                entry.Value.acSeconds, entry.Value.dcSeconds, out sleepError)) {
                            notes.Add("Sleep timers restored (" + entry.Key + ")");
                        } else failures.Add("Sleep timers (" + entry.Key + "): " + sleepError);
                    }
                }

                // 2. Power mode overlay
                Guid overlayGuid;
                if (Guid.TryParse(snap.activeOverlayGuid, out overlayGuid)) {
                    string pref = NativeSystem.MapOverlayToLabel(overlayGuid);
                    string err;
                    if (NativeSystem.SetPowerModePreference(pref, out err)) notes.Add("Power overlay restored (" + pref + ")");
                    else failures.Add("Power overlay: " + err);
                }

                // 3. Registry settings (restore exact original state, delete if did not exist originally)
                RestoreRegDword(@"Software\Microsoft\GameBar", "AllowAutoGameMode", snap.gameModeExisted, snap.allowAutoGameMode, notes, failures);
                RestoreRegDword(@"System\GameConfigStore", "GameDVR_Enabled", snap.gameDvrExisted, snap.gameDvrEnabled, notes, failures);
                RestoreRegDword(@"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", snap.appCaptureExisted, snap.appCaptureEnabled, notes, failures);
                RestoreRegDword(@"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings", "NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND", snap.notificationSoundExisted, snap.notificationSoundValue, notes, failures);

                // 4. Refresh rate (only if resolution still matches captured baseline)
                if (snap.displayRefreshRateHz > 0) {
                    int w, h, curHz;
                    NativeSystem.GetCurrentDisplayMode(out w, out h, out curHz);
                    if (w == snap.displayWidth && h == snap.displayHeight && curHz != snap.displayRefreshRateHz) {
                        string hzMsg;
                        if (NativeSystem.SetDisplayRefreshRate(snap.displayRefreshRateHz, out hzMsg)) notes.Add(hzMsg);
                        else failures.Add("Display Hz: " + hzMsg);
                    }
                }

                // 5. Autostart state
                string autoErr;
                if (ConfigStore.SetAutostart(snap.autostartExisted, out autoErr)) {
                    AppConfig cfg = ConfigStore.LoadConfig();
                    cfg.autostartWithWindows = snap.autostartExisted;
                    cfg.activeProfile = ProfileNames.Everyday;
                    ConfigStore.SaveConfig(cfg, false, null);
                } else {
                    failures.Add("Autostart: " + autoErr);
                }

                string summary = "Restored: " + string.Join(", ", notes) +
                    (failures.Count > 0 ? " | Warnings: " + string.Join("; ", failures) : "");
                ConfigStore.Log("Baseline", summary);
                return new SwitchResult {
                    Success = failures.Count == 0,
                    ProfileName = ProfileNames.Everyday,
                    Message = summary
                };
            } finally {
                SwitchLock.Release();
            }
        }

        private static void RestoreRegDword(string subKey, string valueName, bool existed, int origValue, List<string> notes, List<string> failures) {
            string err;
            bool ok = existed
                ? NativeSystem.WriteRegistryDword(subKey, valueName, origValue, out err)
                : NativeSystem.DeleteRegistryValue(subKey, valueName, out err);
            if (ok) notes.Add(valueName + (existed ? "=" + origValue : " removed"));
            else failures.Add(valueName + ": " + err);
        }

        public static Task<bool> ToggleWorkloadAsync(string tool, bool start) {
            string func = null;
            if (tool == "Docker") func = start ? "Start-DockerWorkload" : "Stop-DockerWorkload";
            else if (tool == "Ollama") func = start ? "Start-OllamaWorkload" : "Stop-OllamaWorkload";
            if (func == null) return Task.FromResult(false);

            string cmd = ". '" + EscapePowerShellString(ScriptPath) + "'; if (-not (" + func + ")) { exit 2 }";
            return RunSerializedWorkloadAsync(func, cmd);
        }

        private static async Task<bool> RunSerializedWorkloadAsync(string func, string cmd) {
            await SwitchLock.WaitAsync().ConfigureAwait(false);
            try { return await RunPowerShellCommandAsync("workload:" + func, cmd).ConfigureAwait(false); }
            finally { SwitchLock.Release(); }
        }

        public static Task<bool> ResetDefaultsAsync() {
            return RestoreOriginalWindowsSettingsAsync().ContinueWith(t => t.Status == TaskStatus.RanToCompletion && t.Result != null && t.Result.Success);
        }

        private static string ResolveEffectivePowerMode(AppConfig cfg, string requestedMode, bool pluggedIn) {
            string norm = PowerPreferenceNames.Normalize(requestedMode);
            if (norm == PowerPreferenceNames.Custom && cfg.customPowerPreference != null) {
                return pluggedIn ? cfg.customPowerPreference.acPowerMode : cfg.customPowerPreference.dcPowerMode;
            }
            return norm;
        }

        private static async Task<bool> RunPowerShellCommandAsync(string label, string command) {
            if (!File.Exists(ScriptPath)) {
                ConfigStore.Log("Bridge", "ERROR: profile engine not found at " + ScriptPath);
                return false;
            }

            string wrapped = "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; $ProgressPreference = 'SilentlyContinue'; $ErrorActionPreference = 'Stop'; " + command;
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(wrapped));

            ProcessStartInfo psi = new ProcessStartInfo {
                FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe"),
                Arguments = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand " + encoded,
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = RootPath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            Stopwatch sw = Stopwatch.StartNew();
            Process process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            StringBuilder stdout = new StringBuilder();
            StringBuilder stderr = new StringBuilder();
            TaskCompletionSource<int> tcs = new TaskCompletionSource<int>();

            process.OutputDataReceived += (s, e) => { if (e.Data != null && stdout.Length < MaxLoggedOutput) stdout.AppendLine(e.Data); };
            process.ErrorDataReceived += (s, e) => { if (e.Data != null && stderr.Length < MaxLoggedOutput) stderr.AppendLine(e.Data); };
            process.Exited += (s, e) => {
                try { tcs.TrySetResult(process.ExitCode); } catch { tcs.TrySetResult(-1); }
            };

            try {
                ConfigStore.Log("Bridge", "Executing " + label + " asynchronously.");
                if (!process.Start()) {
                    ConfigStore.Log("Bridge", "ERROR: could not start PowerShell for " + label);
                    return false;
                }
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                Task completed = await Task.WhenAny(tcs.Task, Task.Delay(ProfileTimeoutMs)).ConfigureAwait(false);
                if (completed != tcs.Task) {
                    try { process.Kill(); process.WaitForExit(2000); } catch { }
                    ConfigStore.Log("Bridge", "TIMEOUT: " + label + " exceeded " + (ProfileTimeoutMs / 1000) + "s.");
                    return false;
                }

                int exitCode = await tcs.Task.ConfigureAwait(false);
                await Task.Run(() => process.WaitForExit()).ConfigureAwait(false);
                ConfigStore.Log("Bridge", "Finished " + label + " in " + sw.ElapsedMilliseconds + " ms (exit=" + exitCode + ").");
                if (stdout.Length > 0) ConfigStore.Log("Bridge", "stdout: " + stdout.ToString().Trim());
                if (stderr.Length > 0) ConfigStore.Log("Bridge", "stderr: " + stderr.ToString().Trim());
                return exitCode == 0;
            } catch (Exception ex) {
                ConfigStore.Log("Bridge", "EXCEPTION during " + label + ": " + ex.Message);
                return false;
            } finally {
                process.Dispose();
            }
        }

        private static string EscapePowerShellString(string value) {
            return (value ?? "").Replace("'", "''");
        }
    }
}
