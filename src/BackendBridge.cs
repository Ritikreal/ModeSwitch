using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ModeSwitch {
    public static class BackendBridge {
        private static readonly string RootPath = AppDomain.CurrentDomain.BaseDirectory;
        private static readonly string ScriptPath = Path.Combine(RootPath, "core", "ProfileEngine.ps1");
        private static readonly string ConfigPath = Path.Combine(RootPath, "config.json");

        public static string GetActiveProfile() {
            try {
                if (File.Exists(ConfigPath)) {
                    string json = File.ReadAllText(ConfigPath);
                    Match m = Regex.Match(json, @"""activeProfile""\s*:\s*""(Everyday|Gaming|Development)""", RegexOptions.IgnoreCase);
                    if (m.Success) {
                        string value = m.Groups[1].Value;
                        return char.ToUpperInvariant(value[0]) + value.Substring(1).ToLowerInvariant();
                    }
                }
            } catch { }
            return "Unknown";
        }

        public static Task<bool> SwitchProfileAsync(string profileName) {
            if (profileName != "Everyday" && profileName != "Gaming" && profileName != "Development")
                return Task.FromResult(false);

            return Task.Run(() => RunEngineCommand(
                ". '" + EscapePowerShellString(ScriptPath) + "'; if (-not (Apply-Profile -ProfileName '" +
                profileName + "' -Quiet)) { exit 2 }"));
        }

        public static Task<bool> ResetDefaultsAsync() {
            // Reset is deliberately non-destructive until the app can restore a
            // captured baseline. Never overwrite user WSL or registry settings blindly.
            return Task.FromResult(false);
        }

        private static bool RunEngineCommand(string command) {
            try {
                if (!File.Exists(ScriptPath)) return false;
                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(
                    "$ErrorActionPreference='Stop'; " + command));
                ProcessStartInfo psi = new ProcessStartInfo {
                    FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe"),
                    Arguments = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand " + encoded,
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                using (Process proc = Process.Start(psi)) {
                    if (proc == null) return false;
                    if (!proc.WaitForExit(60000)) {
                        try { proc.Kill(); } catch { }
                        return false;
                    }
                    return proc.ExitCode == 0;
                }
            } catch {
                return false;
            }
        }

        private static string EscapePowerShellString(string value) {
            return value.Replace("'", "''");
        }
    }
}