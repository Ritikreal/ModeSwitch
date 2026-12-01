// ModeSwitch memory cleanup adapter.
// Adapted from the Mem Reduct approach by Henry++ (2011-2026):
// https://github.com/henrypp/memreduct (GPL-3.0).
// The original C interface and other Mem Reduct source files are not built into ModeSwitch.
// NT system information classes are undocumented and can change across Windows versions.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace ModeSwitch {
    [Flags]
    public enum MemoryCleanupAreas {
        None = 0,
        LowPriorityStandby = 1,
        WorkingSets = 2,
        ModifiedPages = 4,
        AllStandby = 8
    }

    public sealed class MemoryCleanupResult {
        public bool Success;
        public string Message;
        public long BeforeUsedMb;
        public long AfterUsedMb;
        public readonly List<string> Details = new List<string>();
        public long AvailableDifferenceMb { get { return BeforeUsedMb - AfterUsedMb; } }
    }

    public static class MemoryCleaner {
        private const int SystemMemoryListInformation = 80;
        private const int MemoryEmptyWorkingSets = 2;
        private const int MemoryFlushModifiedList = 3;
        private const int MemoryPurgeStandbyList = 4;
        private const int MemoryPurgeLowPriorityStandbyList = 5;
        private const uint TokenAdjustPrivileges = 0x0020;
        private const uint TokenQuery = 0x0008;
        private const uint SePrivilegeEnabled = 0x00000002;
        private const int ErrorNotAllAssigned = 1300;

        [StructLayout(LayoutKind.Sequential)]
        private struct Luid {
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TokenPrivileges {
            public uint Count;
            public Luid Luid;
            public uint Attributes;
        }

        [DllImport("ntdll.dll", EntryPoint = "NtSetSystemInformation")]
        private static extern int NtSetSystemInformation(int infoClass, ref int command, int length);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool LookupPrivilegeValue(string systemName, string name, out Luid luid);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool AdjustTokenPrivileges(IntPtr token, bool disableAll,
            ref TokenPrivileges desired, uint bufferLength,
            out TokenPrivileges previous, out uint returnLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        public static bool IsSupported {
            get { return Environment.OSVersion.Platform == PlatformID.Win32NT &&
                         (Environment.OSVersion.Version.Major > 6 ||
                          (Environment.OSVersion.Version.Major == 6 && Environment.OSVersion.Version.Minor >= 1)); }
        }

        public static bool IsElevated {
            get {
                try {
                    WindowsIdentity identity = WindowsIdentity.GetCurrent();
                    using (identity) {
                        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
                    }
                } catch { return false; }
            }
        }

        public static MemoryCleanupResult Clean(MemoryCleanupAreas areas) {
            var result = new MemoryCleanupResult();
            if (!IsSupported) {
                result.Message = "Memory cleanup requires Windows Vista or newer.";
                return result;
            }
            if (areas == MemoryCleanupAreas.None ||
                (areas & ~(MemoryCleanupAreas.LowPriorityStandby | MemoryCleanupAreas.WorkingSets |
                           MemoryCleanupAreas.ModifiedPages | MemoryCleanupAreas.AllStandby)) != 0) {
                result.Message = "No valid memory cleanup area selected.";
                return result;
            }
            if (!IsElevated) {
                result.Message = "Administrator rights are required. Restart ModeSwitch as administrator to use memory cleanup.";
                return result;
            }
            // Never run both the full standby purge and the narrower low-priority purge.
            if ((areas & MemoryCleanupAreas.AllStandby) != 0)
                areas &= ~MemoryCleanupAreas.LowPriorityStandby;

            double ignored;
            long total;
            NativeSystem.GetMemoryStats(out result.BeforeUsedMb, out total, out ignored);

            try {
                using (var privilege = new ScopedPrivilege("SeProfileSingleProcessPrivilege"))
                using (var quotaPrivilege = new ScopedPrivilege("SeIncreaseQuotaPrivilege")) {
                    if (!privilege.Enabled || !quotaPrivilege.Enabled) {
                        result.Message = !privilege.Enabled ? privilege.Error : quotaPrivilege.Error;
                        return result;
                    }
                    if ((areas & MemoryCleanupAreas.LowPriorityStandby) != 0)
                        Execute(MemoryPurgeLowPriorityStandbyList, "Low-priority standby cache", result);
                    if ((areas & MemoryCleanupAreas.WorkingSets) != 0)
                        Execute(MemoryEmptyWorkingSets, "Process working sets", result);
                    if ((areas & MemoryCleanupAreas.ModifiedPages) != 0)
                        Execute(MemoryFlushModifiedList, "Modified pages", result);
                    if ((areas & MemoryCleanupAreas.AllStandby) != 0)
                        Execute(MemoryPurgeStandbyList, "Entire standby cache", result);
                }
            } catch (EntryPointNotFoundException) {
                result.Details.Add("Windows does not expose the required native operation.");
            } catch (DllNotFoundException) {
                result.Details.Add("Required Windows system library is missing.");
            } catch (Exception ex) {
                result.Details.Add("Memory cleanup failed: " + ex.Message);
            }

            NativeSystem.GetMemoryStats(out result.AfterUsedMb, out total, out ignored);
            result.Success = result.Details.Count > 0 && result.Details.TrueForAll(x => x.EndsWith(": OK"));
            // This measures *available physical RAM*, not reclaimed allocations or performance gains.
            result.Message = string.Format("Available RAM change: {0:+#;-#;0} MB. {1}",
                result.AvailableDifferenceMb, result.Success ? "Commands completed." : "One or more commands failed.");
            return result;
        }

        private static void Execute(int command, string name, MemoryCleanupResult result) {
            int status = NtSetSystemInformation(SystemMemoryListInformation, ref command, sizeof(int));
            result.Details.Add(name + (status >= 0 ? ": OK" : ": NTSTATUS 0x" + unchecked((uint)status).ToString("X8")));
        }

        // Privilege adjustments are scoped: the previous state is restored even if native cleanup fails.
        private sealed class ScopedPrivilege : IDisposable {
            private IntPtr _token;
            private TokenPrivileges _previous;
            private bool _adjusted;
            public bool Enabled { get; private set; }
            public string Error { get; private set; }

            public ScopedPrivilege(string name) {
                try {
                    using (Process process = Process.GetCurrentProcess()) {
                        if (!OpenProcessToken(process.Handle, TokenAdjustPrivileges | TokenQuery, out _token))
                            throw new Win32Exception(Marshal.GetLastWin32Error());
                    }
                    Luid luid;
                    if (!LookupPrivilegeValue(null, name, out luid))
                        throw new Win32Exception(Marshal.GetLastWin32Error());
                    var desired = new TokenPrivileges { Count = 1, Luid = luid, Attributes = SePrivilegeEnabled };
                    uint length;
                    if (!AdjustTokenPrivileges(_token, false, ref desired,
                            (uint)Marshal.SizeOf(typeof(TokenPrivileges)), out _previous, out length))
                        throw new Win32Exception(Marshal.GetLastWin32Error());
                    int code = Marshal.GetLastWin32Error();
                    if (code == ErrorNotAllAssigned)
                        throw new InvalidOperationException("The current administrator token lacks " + name + ".");
                    if (code != 0) throw new Win32Exception(code);
                    _adjusted = true;
                    Enabled = true;
                } catch (Exception ex) {
                    Error = "Could not enable memory-management privilege: " + ex.Message;
                    Dispose();
                }
            }

            public void Dispose() {
                if (_token == IntPtr.Zero) return;
                if (_adjusted) {
                    try {
                        TokenPrivileges discarded;
                        uint length;
                        AdjustTokenPrivileges(_token, false, ref _previous,
                            (uint)Marshal.SizeOf(typeof(TokenPrivileges)), out discarded, out length);
                    } catch { }
                }
                CloseHandle(_token);
                _token = IntPtr.Zero;
                Enabled = false;
            }
        }
    }
}
