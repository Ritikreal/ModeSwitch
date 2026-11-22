using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace ModeSwitch {
    static class Program {
        private static Mutex mutex = null;

        [STAThread]
        static void Main() {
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
                File.AppendAllText(logFile, "CRASH: " + ex.ToString() + Environment.NewLine);
            }
        }
    }
}
