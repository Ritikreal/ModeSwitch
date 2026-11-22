using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ModeSwitch {
    public static class BackendBridge {
        private static readonly string ScriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "core/ProfileEngine.ps1");
        private static readonly string ConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");

        public static string GetActiveProfile() {
            try {
                if (File.Exists(ConfigPath)) {
                    string json = File.ReadAllText(ConfigPath);
                    Match m = Regex.Match(json, @"""activeProfile""\s*:\s*""([^""]+)""");
                    if (m.Success) return m.Groups[1].Value;
                }
            } catch {
                // Failed to read profile config, default to Everyday
            }
            return "Everyday";
        }

        public static Task<bool> SwitchProfileAsync(string profileName) {
            return Task.Run(() => {
                try {
                    string command = string.Format(". '{0}; Apply-Profile -ProfileName '{1}' -Quiet", ScriptPath, profileName);
                    ProcessStartInfo psi = new ProcessStartInfo {
                        FileName = "powershell.exe",
                        Arguments = "-NoProfile -ExecutionPolicy Bypass -NonInteractive -WindowStyle Hidden -Command " + command,
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    using (Process proc = Process.Start(psi)) {
                        proc.WaitForExit();
                        return proc.ExitCode == 0;
                    }
                } catch {
                    return false;
                }
            });
        }

        public static Task<bool> ResetDefaultsAsync() {
            return Task.Run(() => {
                try {
                    string command = string.Format(". '{0}; Reset-ToDefaults", ScriptPath);
                    ProcessStartInfo psi = new ProcessStartInfo {
                        FileName = "powershell.exe",
                        Arguments = "-NoProfile -ExecutionPolicy Bypass -NonInteractive -WindowStyle Hidden -Command " + command,
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    using (Process proc = Process.Start(psi)) {
                        proc.WaitForExit();
                        return proc.ExitCode == 0;
                    }
                } catch {
                    return false;
                }
            });
        }
    }
}