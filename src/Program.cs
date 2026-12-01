using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace ModeSwitch {
    static class Program {
        private static Mutex mutex = null;

        [DllImport("user32.dll", EntryPoint = "SetProcessDpiAwarenessContext")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiFlag);

        [DllImport("shcore.dll", EntryPoint = "SetProcessDpiAwareness")]
        private static extern int SetProcessDpiAwareness(int awareness);

        [DllImport("user32.dll", EntryPoint = "SetProcessDPIAware")]
        private static extern bool SetProcessDPIAware();

        private static void EnableHighDpiSupport() {
            try {
                if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
            } catch (EntryPointNotFoundException) { } catch (DllNotFoundException) { }
            try {
                if (SetProcessDpiAwareness(2) == 0) return;
            } catch (EntryPointNotFoundException) { } catch (DllNotFoundException) { }
            try { SetProcessDPIAware(); } catch { }
        }

        [STAThread]
        static void Main(string[] args) {
            EnableHighDpiSupport();
            string logFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "startup.log");
            try {
                bool startMinimized = false;
                if (args != null) {
                    for (int i = 0; i < args.Length; i++) {
                        if (string.Equals(args[i], "--minimized", StringComparison.OrdinalIgnoreCase)) {
                            startMinimized = true;
                        }
                    }
                }

                File.WriteAllText(logFile, "Starting ModeSwitch at " + DateTime.Now.ToString("o") + Environment.NewLine);
                const string appName = "Global\\ModeSwitch_SingleInstance_App_Mutex";
                bool createdNew;
                mutex = new Mutex(true, appName, out createdNew);

                if (!createdNew) {
                    MessageBox.Show("ModeSwitch is already running in your system tray.", "ModeSwitch", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                AppConfig cfg = ConfigStore.LoadConfig();
                if (cfg.startMinimized) startMinimized = true;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                MainForm form = new MainForm(startMinimized);
                var wheelFilter = new PageWheelFilter();
                Application.AddMessageFilter(wheelFilter);
                try { Application.Run(form); }
                finally { Application.RemoveMessageFilter(wheelFilter); }

                GC.KeepAlive(mutex);
            } catch (Exception ex) {
                try { File.AppendAllText(logFile, "CRASH: " + ex.ToString() + Environment.NewLine); } catch { }
                MessageBox.Show("ModeSwitch encountered a startup error. Check startup.log for details.", "ModeSwitch", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
