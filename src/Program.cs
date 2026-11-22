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
            // Per-monitor V2 (Windows 10 1703+), with graceful fallbacks for older Windows.
            try {
                if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
            } catch (EntryPointNotFoundException) { } catch (DllNotFoundException) { }
            try {
                if (SetProcessDpiAwareness(2) == 0) return;
            } catch (EntryPointNotFoundException) { } catch (DllNotFoundException) { }
            try { SetProcessDPIAware(); } catch { }
        }

        [STAThread]
        static void Main() {
            EnableHighDpiSupport();
            string logFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "startup.log");
            try {
                File.WriteAllText(logFile, "Starting Main at " + DateTime.Now.ToString() + Environment.NewLine);
                const string appName = "Global\\ModeSwitch_SingleInstance_App_Mutex";
                bool createdNew;
                mutex = new Mutex(true, appName, out createdNew);
                File.AppendAllText(logFile, "Mutex createdNew: " + createdNew + Environment.NewLine);
                if (!createdNew) {
                    File.AppendAllText(logFile, "Already running. Showing message box." + Environment.NewLine);
                    MessageBox.Show("ModeSwitch is already running in your system tray.", "ModeSwitch", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                File.AppendAllText(logFile, "Instantiating MainForm..." + Environment.NewLine);
                MainForm form = new MainForm();
                File.AppendAllText(logFile, "MainForm instantiated. Running Application.Run..." + Environment.NewLine);
                Application.Run(form);
                File.AppendAllText(logFile, "Application.Run exited." + Environment.NewLine);
                GC.KeepAlive(mutex);
            } catch (Exception ex) {
                try { File.AppendAllText(logFile, "CRASH: " + ex.ToString() + Environment.NewLine); } catch { }
                MessageBox.Show("ModeSwitch could not start. See startup.log for details.", "ModeSwitch", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
