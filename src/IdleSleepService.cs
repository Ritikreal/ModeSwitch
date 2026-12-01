// App-managed 15-second idle sleep is intentionally opt-in.
// Windows powercfg sleep policies are minute-based. This watcher runs only
// while the specific AC/DC profile is configured for experimental short sleep.
using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Forms;

namespace ModeSwitch {
    internal sealed class IdleSleepService : IDisposable {
        [StructLayout(LayoutKind.Sequential)]
        private struct LastInputInfo {
            public uint cbSize;
            public uint dwTime;
        }
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetLastInputInfo(ref LastInputInfo info);
        [DllImport("powrprof.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetSuspendState(bool hibernate, bool forceCritical, bool disableWakeEvent);

        private readonly System.Windows.Forms.Timer _timer;
        private readonly Action<string> _notify;
        private bool _enabled;
        private bool _disposed;
        private uint _armedTick;
        private uint _lastAttemptedInputTick;
        private bool _attempted;

        internal IdleSleepService(Action<string> notify) {
            _notify = notify;
            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 1000;
            _timer.Tick += OnTick;
        }

        internal void Configure(AppConfig config, bool pluggedIn) {
            if (_disposed) return;
            PowerSourceProfileSettings settings = null;
            ProfileDefinition profile;
            if (config != null && config.profiles != null &&
                config.profiles.TryGetValue(config.activeProfile ?? ProfileNames.Everyday, out profile) &&
                profile != null)
                settings = pluggedIn ? profile.ac : profile.dc;
            bool enabled = settings != null && settings.sleepAfterSeconds == 15;
            if (_enabled == enabled) return;
            _enabled = enabled;
            _timer.Stop();
            _attempted = false;
            _armedTick = unchecked((uint)Environment.TickCount);
            if (_enabled) _timer.Start();
        }

        private void OnTick(object sender, EventArgs e) {
            if (_disposed || !_enabled) return;
            LastInputInfo info = new LastInputInfo();
            info.cbSize = (uint)Marshal.SizeOf(typeof(LastInputInfo));
            if (!GetLastInputInfo(ref info)) return;
            uint now = unchecked((uint)Environment.TickCount);
            if (_attempted && info.dwTime != _lastAttemptedInputTick) {
                _attempted = false;
                _armedTick = now;
            }
            if (_attempted) return;
            // Also wait 15 seconds from activation; never immediately suspend
            // if a profile is selected after an already-idle period.
            if (unchecked(now - _armedTick) < 15000U ||
                unchecked(now - info.dwTime) < 15000U) return;
            _attempted = true;
            _lastAttemptedInputTick = info.dwTime;
            _timer.Stop();
            Task.Run(() => {
                try {
                    bool ok = SetSuspendState(false, false, false);
                    if (!ok) {
                        string failure = "15-second idle sleep failed with Windows error " +
                            Marshal.GetLastWin32Error() + ".";
                        ConfigStore.Log("IdleSleep", failure);
                        Notify(failure);
                    }
                } catch (Exception ex) {
                    ConfigStore.Log("IdleSleep", "Sleep failed: " + ex.Message);
                    Notify("Idle sleep unavailable on this device.");
                } finally {
                    if (!_disposed && _enabled) {
                        // Windows Forms timer must resume on its owning UI thread.
                        if (_uiRestart != null) _uiRestart();
                    }
                }
            });
        }

        private Action _uiRestart;
        internal void SetUiRestart(Action restart) { _uiRestart = restart; }
        internal void RestartAfterAttempt() {
            if (!_disposed && _enabled) _timer.Start();
        }
        private void Notify(string text) {
            if (_notify != null) _notify(text);
        }

        public void Dispose() {
            _disposed = true;
            _enabled = false;
            _timer.Stop();
            _timer.Dispose();
        }
    }
}
