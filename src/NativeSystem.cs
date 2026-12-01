using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Ports;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ModeSwitch {
    public static class NativeSystem {
        public static readonly Guid SchemeBalanced = new Guid("381b4222-f694-41f0-9685-ff5bb260df2e");
        public static readonly Guid SchemeHighPerf = new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
        public static readonly Guid SchemePowerSaver = new Guid("a1841308-3541-4fab-bc81-f71556f20b4a");

        public static readonly Guid OverlayEfficiency = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a");
        public static readonly Guid OverlayBalanced = Guid.Empty;
        public static readonly Guid OverlayPerformance = new Guid("ded574b5-45a0-4f42-8737-46345c09c238");

        private const int ENUM_CURRENT_SETTINGS = -1;
        private const int CDS_UPDATEREGISTRY = 0x01;
        private const int CDS_TEST = 0x02;
        private const int DISP_CHANGE_SUCCESSFUL = 0;
        private const int DM_BITSPERPEL = 0x40000;
        private const int DM_PELSWIDTH = 0x80000;
        private const int DM_PELSHEIGHT = 0x100000;
        private const int DM_DISPLAYFREQUENCY = 0x400000;

        private static long _lastIdleTime;
        private static long _lastKernelTime;
        private static long _lastUserTime;
        private static bool _hasCpuSample;
        private static readonly object CpuLock = new object();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(out long idleTime, out long kernelTime, out long userTime);

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr hMem);

        [DllImport("powrprof.dll")]
        private static extern uint PowerGetActiveScheme(IntPtr UserRootPowerKey, out IntPtr ActivePolicyGuid);

        [DllImport("powrprof.dll")]
        private static extern uint PowerSetActiveScheme(IntPtr UserRootPowerKey, ref Guid SchemeGuid);

        private static readonly Guid SleepSubgroup = new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20");
        private static readonly Guid SleepTimeoutSetting = new Guid("29f6c1db-86da-48c5-9fdb-f2b67b1f44da");
        [DllImport("powrprof.dll")]
        private static extern uint PowerWriteACValueIndex(IntPtr root, ref Guid scheme, ref Guid group, ref Guid setting, uint value);
        [DllImport("powrprof.dll")]
        private static extern uint PowerWriteDCValueIndex(IntPtr root, ref Guid scheme, ref Guid group, ref Guid setting, uint value);

        public static bool RestoreSleepPolicy(Guid scheme, long acSeconds, long dcSeconds, out string error) {
            error = null;
            if (scheme == Guid.Empty || acSeconds < 0 || dcSeconds < 0 || acSeconds > uint.MaxValue || dcSeconds > uint.MaxValue) {
                error = "Invalid original sleep policy snapshot.";
                return false;
            }
            try {
                Guid group = SleepSubgroup, setting = SleepTimeoutSetting;
                uint ac = PowerWriteACValueIndex(IntPtr.Zero, ref scheme, ref group, ref setting, (uint)acSeconds);
                uint dc = PowerWriteDCValueIndex(IntPtr.Zero, ref scheme, ref group, ref setting, (uint)dcSeconds);
                if (ac == 0 && dc == 0) return true;
                error = "AC=" + ac + ", DC=" + dc;
                return false;
            } catch (Exception ex) {
                error = ex.Message;
                return false;
            }
        }

        [DllImport("powrprof.dll")]
        private static extern uint PowerGetActualOverlayScheme(out Guid ActualOverlayGuid);

        [DllImport("powrprof.dll")]
        private static extern uint PowerGetEffectiveOverlayScheme(out Guid EffectiveOverlayGuid);

        [DllImport("powrprof.dll")]
        private static extern uint PowerGetOverlaySchemes(out IntPtr OverlayArray, out uint OverlayCount);

        [DllImport("powrprof.dll")]
        private static extern uint PowerSetActiveOverlayScheme(Guid OverlaySchemeGuid);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DEVMODE {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
            public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplaySettingsEx(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode, int dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int ChangeDisplaySettingsEx(string lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, int dwFlags, IntPtr lParam);

        public static bool IsPluggedIn() {
            return SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Online;
        }

        public static Guid GetActivePowerSchemeGuid() {
            IntPtr pGuid = IntPtr.Zero;
            try {
                if (PowerGetActiveScheme(IntPtr.Zero, out pGuid) == 0 && pGuid != IntPtr.Zero) {
                    return (Guid)Marshal.PtrToStructure(pGuid, typeof(Guid));
                }
            } catch {
            } finally {
                if (pGuid != IntPtr.Zero) LocalFree(pGuid);
            }
            return Guid.Empty;
        }

        public static bool SetActivePowerScheme(Guid schemeGuid, out string error) {
            error = null;
            try {
                uint rc = PowerSetActiveScheme(IntPtr.Zero, ref schemeGuid);
                if (rc == 0) {
                    Guid current = GetActivePowerSchemeGuid();
                    if (current == schemeGuid) return true;
                }
                error = "PowerSetActiveScheme returned code " + rc;
            } catch (Exception ex) {
                error = ex.Message;
            }
            return false;
        }

        public static Guid GetActiveOverlayGuid() {
            Guid actual;
            try {
                if (PowerGetActualOverlayScheme(out actual) == 0) return actual;
                Guid effective;
                if (PowerGetEffectiveOverlayScheme(out effective) == 0) return effective;
            } catch { }
            return Guid.Empty;
        }

        public static List<Guid> GetSupportedOverlayGuids() {
            List<Guid> list = new List<Guid>();
            IntPtr arr = IntPtr.Zero;
            uint count = 0;
            try {
                if (PowerGetOverlaySchemes(out arr, out count) == 0 && arr != IntPtr.Zero) {
                    int size = Marshal.SizeOf(typeof(Guid));
                    for (uint i = 0; i < count; i++) {
                        Guid g = (Guid)Marshal.PtrToStructure(IntPtr.Add(arr, (int)(i * size)), typeof(Guid));
                        list.Add(g);
                    }
                }
            } catch {
            } finally {
                if (arr != IntPtr.Zero) LocalFree(arr);
            }
            return list;
        }

        public static Guid MapPowerPreferenceToOverlay(string preference) {
            string norm = PowerPreferenceNames.Normalize(preference);
            if (norm == PowerPreferenceNames.BatterySaver) return OverlayEfficiency;
            if (norm == PowerPreferenceNames.Performance) return OverlayPerformance;
            return OverlayBalanced;
        }

        public static string GetEffectivePowerModeLabel() {
            // Classic ACPI laptops use plan GUIDs instead of the newer overlay scheme.
            List<Guid> overlays = GetSupportedOverlayGuids();
            if (overlays.Count == 0) {
                Guid scheme = GetActivePowerSchemeGuid();
                if (scheme == SchemePowerSaver) return PowerPreferenceNames.BatterySaver;
                if (scheme == SchemeHighPerf) return PowerPreferenceNames.Performance;
                if (scheme == SchemeBalanced) return PowerPreferenceNames.Balanced;
                return PowerPreferenceNames.Custom;
            }
            return MapOverlayToLabel(GetActiveOverlayGuid());
        }

        public static string MapOverlayToLabel(Guid overlay) {
            if (overlay == OverlayEfficiency) return PowerPreferenceNames.BatterySaver;
            if (overlay == OverlayPerformance) return PowerPreferenceNames.Performance;
            if (overlay == OverlayBalanced) return PowerPreferenceNames.Balanced;
            return overlay.ToString();
        }

        public static bool SetPowerModePreference(string preference, out string error) {
            error = null;
            string norm = PowerPreferenceNames.Normalize(preference);
            Guid target = MapPowerPreferenceToOverlay(norm);

            // Ensure Balanced base scheme is active if Windows overlays are supported (Modern Standby requires Balanced base).
            List<Guid> supportedOverlays = GetSupportedOverlayGuids();
            if (supportedOverlays.Count > 0) {
                Guid currentScheme = GetActivePowerSchemeGuid();
                if (currentScheme != SchemeBalanced) {
                    string schemeErr;
                    SetActivePowerScheme(SchemeBalanced, out schemeErr);
                }

                if (target != Guid.Empty && !supportedOverlays.Contains(target)) {
                    error = "Power overlay " + target + " is not supported on this device.";
                    return false;
                }

                try {
                    uint rc = PowerSetActiveOverlayScheme(target);
                    if (rc != 0) {
                        error = "PowerSetActiveOverlayScheme failed with Win32 error " + rc;
                        return false;
                    }
                    Guid verified = GetActiveOverlayGuid();
                    if (verified != target) {
                        error = "Power overlay verification mismatch: expected " + target + ", got " + verified;
                        return false;
                    }
                    return true;
                } catch (Exception ex) {
                    error = ex.Message;
                    return false;
                }
            }

            // Fallback for legacy ACPI systems with classic power plans.
            Guid legacyPlan = SchemeBalanced;
            if (norm == PowerPreferenceNames.BatterySaver) legacyPlan = SchemePowerSaver;
            else if (norm == PowerPreferenceNames.Performance) legacyPlan = SchemeHighPerf;
            return SetActivePowerScheme(legacyPlan, out error);
        }

        public static void GetCurrentDisplayMode(out int width, out int height, out int hz) {
            width = 0; height = 0; hz = 0;
            try {
                string dev = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.DeviceName : null;
                DEVMODE dm = CreateDevMode();
                if (EnumDisplaySettingsEx(dev, ENUM_CURRENT_SETTINGS, ref dm, 0)) {
                    width = dm.dmPelsWidth;
                    height = dm.dmPelsHeight;
                    hz = dm.dmDisplayFrequency;
                }
            } catch { }
        }

        public static List<int> GetSupportedRefreshRates(int targetWidth, int targetHeight) {
            HashSet<int> rates = new HashSet<int>();
            try {
                string dev = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.DeviceName : null;
                DEVMODE cur = CreateDevMode();
                if (!EnumDisplaySettingsEx(dev, ENUM_CURRENT_SETTINGS, ref cur, 0)) {
                    return new List<int>();
                }
                if (targetWidth <= 0) targetWidth = cur.dmPelsWidth;
                if (targetHeight <= 0) targetHeight = cur.dmPelsHeight;
                int targetBpp = cur.dmBitsPerPel;

                DEVMODE mode = CreateDevMode();
                int i = 0;
                while (EnumDisplaySettingsEx(dev, i++, ref mode, 0)) {
                    if (mode.dmPelsWidth == targetWidth && mode.dmPelsHeight == targetHeight &&
                        (targetBpp <= 0 || mode.dmBitsPerPel == targetBpp) && mode.dmDisplayFrequency > 1) {
                        rates.Add(mode.dmDisplayFrequency);
                    }
                    mode = CreateDevMode();
                }
            } catch { }
            List<int> sorted = new List<int>(rates);
            sorted.Sort();
            return sorted;
        }

        public static bool SetDisplayRefreshRate(int targetHz, out string message) {
            message = null;
            if (targetHz <= 0) {
                message = "Keep current";
                return true;
            }
            try {
                string dev = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.DeviceName : null;
                DEVMODE cur = CreateDevMode();
                if (!EnumDisplaySettingsEx(dev, ENUM_CURRENT_SETTINGS, ref cur, 0)) {
                    message = "Could not query current display settings.";
                    return false;
                }

                if (cur.dmDisplayFrequency == targetHz) {
                    message = targetHz + " Hz already active";
                    return true;
                }

                List<int> supported = GetSupportedRefreshRates(cur.dmPelsWidth, cur.dmPelsHeight);
                if (!supported.Contains(targetHz)) {
                    message = targetHz + " Hz is not supported at " + cur.dmPelsWidth + "x" + cur.dmPelsHeight +
                        " (supported: " + string.Join(", ", supported) + " Hz).";
                    return false;
                }

                DEVMODE candidate = CreateDevMode();
                bool found = false;
                int i = 0;
                while (EnumDisplaySettingsEx(dev, i++, ref candidate, 0)) {
                    if (candidate.dmPelsWidth == cur.dmPelsWidth &&
                        candidate.dmPelsHeight == cur.dmPelsHeight &&
                        candidate.dmBitsPerPel == cur.dmBitsPerPel &&
                        candidate.dmDisplayOrientation == cur.dmDisplayOrientation &&
                        candidate.dmDisplayFrequency == targetHz) {
                        found = true;
                        break;
                    }
                    candidate = CreateDevMode();
                }

                if (!found) {
                    candidate = cur;
                    candidate.dmDisplayFrequency = targetHz;
                }

                candidate.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT | DM_BITSPERPEL | DM_DISPLAYFREQUENCY;
                int testRc = ChangeDisplaySettingsEx(dev, ref candidate, IntPtr.Zero, CDS_TEST, IntPtr.Zero);
                if (testRc != DISP_CHANGE_SUCCESSFUL) {
                    message = "Display driver rejected " + targetHz + " Hz test (code " + testRc + ").";
                    return false;
                }

                int applyRc = ChangeDisplaySettingsEx(dev, ref candidate, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);
                if (applyRc != DISP_CHANGE_SUCCESSFUL) {
                    message = "ChangeDisplaySettingsEx failed with code " + applyRc + ".";
                    return false;
                }

                int verifyW, verifyH, verifyHz;
                GetCurrentDisplayMode(out verifyW, out verifyH, out verifyHz);
                if (verifyHz != targetHz) {
                    message = "Display refresh verification mismatch: expected " + targetHz + " Hz, got " + verifyHz + " Hz.";
                    return false;
                }

                message = "Switched to " + targetHz + " Hz";
                return true;
            } catch (Exception ex) {
                message = "Refresh switch exception: " + ex.Message;
                return false;
            }
        }

        public static double SampleCpuPercent() {
            long idle, kernel, user;
            if (!GetSystemTimes(out idle, out kernel, out user)) return 0;

            lock (CpuLock) {
                if (!_hasCpuSample) {
                    _lastIdleTime = idle;
                    _lastKernelTime = kernel;
                    _lastUserTime = user;
                    _hasCpuSample = true;
                    return 0;
                }

                long dIdle = idle - _lastIdleTime;
                long dKernel = kernel - _lastKernelTime;
                long dUser = user - _lastUserTime;
                _lastIdleTime = idle;
                _lastKernelTime = kernel;
                _lastUserTime = user;

                long total = dKernel + dUser;
                if (total <= 0) return 0;
                double pct = (1.0 - ((double)dIdle / total)) * 100.0;
                if (pct < 0) pct = 0;
                if (pct > 100) pct = 100;
                return Math.Round(pct, 1);
            }
        }

        public static void GetMemoryStats(out long usedMb, out long totalMb, out double percent) {
            usedMb = 0; totalMb = 0; percent = 0;
            try {
                MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
                mem.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(ref mem) && mem.ullTotalPhys > 0) {
                    totalMb = (long)(mem.ullTotalPhys / (1024UL * 1024UL));
                    long availMb = (long)(mem.ullAvailPhys / (1024UL * 1024UL));
                    usedMb = Math.Max(0, totalMb - availMb);
                    percent = Math.Round(((double)usedMb / totalMb) * 100.0, 1);
                }
            } catch { }
        }

        public static HardwareCapabilities ProbeCapabilities() {
            HardwareCapabilities caps = new HardwareCapabilities();
            try {
                List<Guid> overlays = GetSupportedOverlayGuids();
                caps.SupportsOverlaySchemes = overlays.Count > 0;
                caps.SupportedPowerModes.Add(PowerPreferenceNames.Balanced);
                if (overlays.Contains(OverlayEfficiency) || !caps.SupportsOverlaySchemes) {
                    caps.SupportedPowerModes.Add(PowerPreferenceNames.BatterySaver);
                }
                if (overlays.Contains(OverlayPerformance) || !caps.SupportsOverlaySchemes) {
                    caps.SupportedPowerModes.Add(PowerPreferenceNames.Performance);
                }
                caps.SupportedPowerModes.Add(PowerPreferenceNames.Custom);

                Guid activeScheme = GetActivePowerSchemeGuid();
                if (activeScheme != Guid.Empty) caps.AvailableSchemes.Add(activeScheme.ToString());

                int w, h, hz;
                GetCurrentDisplayMode(out w, out h, out hz);
                caps.DisplayWidth = w;
                caps.DisplayHeight = h;
                caps.CurrentRefreshRateHz = hz;
                caps.SupportedRefreshRatesHz = GetSupportedRefreshRates(w, h);

                caps.IsAtlasOS = Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "AtlasModules"));
                caps.WindowsVersion = ReadWindowsVersionLabel();
                caps.DetectedDevTools = DetectInstalledDevTools(caps);
                caps.ActiveComPorts = GetActiveComPorts();
            } catch { }
            return caps;
        }

        public static SystemMetrics CollectMetrics() {
            SystemMetrics m = new SystemMetrics();
            m.Timestamp = DateTime.Now;
            m.CpuPercent = SampleCpuPercent();

            long usedMb, totalMb;
            double ramPct;
            GetMemoryStats(out usedMb, out totalMb, out ramPct);
            m.RamUsedMb = usedMb;
            m.RamTotalMb = totalMb;
            m.RamPercent = ramPct;

            PowerStatus ps = SystemInformation.PowerStatus;
            m.HasBattery = ps.BatteryChargeStatus != BatteryChargeStatus.Unknown && (ps.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0;
            m.BatteryPercent = -1;
            m.IsPluggedIn = ps.PowerLineStatus == PowerLineStatus.Online;
            if (ps.BatteryLifePercent >= 0f && ps.BatteryLifePercent <= 1f) {
                m.BatteryPercent = (int)Math.Round(ps.BatteryLifePercent * 100f);
            }
            m.BatterySecondsRemaining = ps.BatteryLifeRemaining;
            if ((ps.BatteryChargeStatus & BatteryChargeStatus.Charging) != 0) m.BatteryChargeState = "Charging";
            else if (m.IsPluggedIn) m.BatteryChargeState = "Plugged in";
            else if (m.HasBattery) m.BatteryChargeState = "Discharging";

            Guid scheme = GetActivePowerSchemeGuid();
            m.ActiveSchemeGuid = scheme.ToString();
            m.ActiveSchemeName = scheme == SchemeBalanced ? "Balanced"
                : (scheme == SchemeHighPerf ? "High performance"
                : (scheme == SchemePowerSaver ? "Power saver" : m.ActiveSchemeGuid));

            Guid overlay = GetActiveOverlayGuid();
            m.ActiveOverlayGuid = overlay.ToString();
            m.ActivePowerMode = GetEffectivePowerModeLabel();

            int w, h, hz;
            GetCurrentDisplayMode(out w, out h, out hz);
            m.DisplayWidth = w;
            m.DisplayHeight = h;
            m.RefreshRateHz = hz;

            HashSet<string> running = GetRunningProcessNames();
            m.DockerRunning = running.Contains("Docker Desktop") || running.Contains("dockerd") || running.Contains("com.docker.backend");
            m.OllamaRunning = running.Contains("ollama") || running.Contains("ollama app");
            m.ActiveComPorts = GetActiveComPorts();

            m.DefenderState = QueryServiceState("WinDefend");
            m.FirewallState = QueryServiceState("mpssvc");
            m.WindowsUpdateState = QueryServiceState("wuauserv");
            m.AmdPmfState = QueryServiceState("amdpmfservice");
            return m;
        }

        public static HashSet<string> GetRunningProcessNames() {
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Process[] procs = Process.GetProcesses();
            for (int i = 0; i < procs.Length; i++) {
                try {
                    if (!string.IsNullOrEmpty(procs[i].ProcessName)) {
                        names.Add(procs[i].ProcessName);
                    }
                } catch {
                } finally {
                    try { procs[i].Dispose(); } catch { }
                }
            }
            return names;
        }

        public static List<string> GetActiveComPorts() {
            List<string> ports = new List<string>();
            try {
                string[] raw = SerialPort.GetPortNames();
                for (int i = 0; i < raw.Length; i++) {
                    if (!string.IsNullOrWhiteSpace(raw[i])) ports.Add(raw[i].Trim());
                }
                ports.Sort(StringComparer.OrdinalIgnoreCase);
            } catch { }
            return ports;
        }

        public static List<string> DetectInstalledDevTools(HardwareCapabilities caps) {
            List<string> tools = new List<string>();
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string progFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

            if (ExistsInPath("git.exe") || File.Exists(Path.Combine(progFiles, "Git", "cmd", "git.exe"))) tools.Add("Git");
            if (ExistsInPath("code.cmd") || File.Exists(Path.Combine(localApp, "Programs", "Microsoft VS Code", "Code.exe"))) tools.Add("VS Code");
            if (ExistsInPath("cursor.cmd") || File.Exists(Path.Combine(localApp, "Programs", "cursor", "Cursor.exe"))) tools.Add("Cursor");
            if (ExistsInPath("python.exe")) tools.Add("Python");
            if (ExistsInPath("node.exe") || File.Exists(Path.Combine(progFiles, "nodejs", "node.exe"))) tools.Add("Node.js");
            if (File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "wsl.exe"))) tools.Add("WSL");
            if (ExistsInPath("wt.exe") || File.Exists(Path.Combine(localApp, "Microsoft", "WindowsApps", "wt.exe"))) tools.Add("Terminal");

            bool hasDocker = ExistsInPath("docker.exe")
                || File.Exists(Path.Combine(progFiles, "Docker", "Docker", "Docker Desktop.exe"))
                || File.Exists(Path.Combine(localApp, "Programs", "DockerDesktop", "Docker Desktop.exe"));
            if (caps != null) caps.HasDockerInstalled = hasDocker;
            if (hasDocker) tools.Add("Docker");

            bool hasOllama = ExistsInPath("ollama.exe")
                || File.Exists(Path.Combine(localApp, "Programs", "Ollama", "ollama.exe"));
            if (caps != null) caps.HasOllamaInstalled = hasOllama;
            if (hasOllama) tools.Add("Ollama");

            return tools;
        }

        private static bool ExistsInPath(string fileName) {
            try {
                string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
                string[] dirs = pathEnv.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < dirs.Length; i++) {
                    string full = Path.Combine(dirs[i].Trim(), fileName);
                    if (File.Exists(full)) return true;
                }
            } catch { }
            return false;
        }

        private static string QueryServiceState(string serviceName) {
            try {
                using (ServiceController sc = new ServiceController(serviceName)) {
                    return sc.Status.ToString();
                }
            } catch {
                return "Unavailable";
            }
        }

        private static string ReadWindowsVersionLabel() {
            try {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) {
                    if (key != null) {
                        object disp = key.GetValue("DisplayVersion");
                        object build = key.GetValue("CurrentBuild");
                        object ubr = key.GetValue("UBR");
                        string ver = disp != null ? disp.ToString() : "";
                        string b = build != null ? build.ToString() : "";
                        string u = ubr != null ? "." + ubr.ToString() : "";
                        return ("Win11 " + ver + " (Build " + b + u + ")").Trim();
                    }
                }
            } catch { }
            return Environment.OSVersion.VersionString;
        }

        public static void ReadRegistryDword(string subKey, string valueName, out bool existed, out int value) {
            existed = false;
            value = 0;
            try {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subKey, false)) {
                    if (key != null) {
                        object raw = key.GetValue(valueName);
                        if (raw != null) {
                            existed = true;
                            value = Convert.ToInt32(raw);
                        }
                    }
                }
            } catch { }
        }

        public static bool WriteRegistryDword(string subKey, string valueName, int value, out string error) {
            error = null;
            try {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(subKey)) {
                    if (key == null) {
                        error = "Could not open HKCU\\" + subKey;
                        return false;
                    }
                    key.SetValue(valueName, value, RegistryValueKind.DWord);
                    return true;
                }
            } catch (Exception ex) {
                error = ex.Message;
                return false;
            }
        }

        public static bool DeleteRegistryValue(string subKey, string valueName, out string error) {
            error = null;
            try {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subKey, true)) {
                    if (key != null && key.GetValue(valueName) != null) {
                        key.DeleteValue(valueName, false);
                    }
                    return true;
                }
            } catch (Exception ex) {
                error = ex.Message;
                return false;
            }
        }

        private static DEVMODE CreateDevMode() {
            DEVMODE dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            return dm;
        }
    }
}
