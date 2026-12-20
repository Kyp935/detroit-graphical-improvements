using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace DbhLauncher
{
    static class NextProgram
    {
        [STAThread]
        static void Main(string[] args)
        {
            Mutex only = OnlyOne(args.Length > 0 && args[0] == "/again" ? 10000 : 0);
            if (only == null) { ShowOther(); return; }
            WF.Application.EnableVisualStyles();
            WF.Application.SetUnhandledExceptionMode(WF.UnhandledExceptionMode.CatchException);
            WF.Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e) { Sorry(e.Exception); };
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e) { Sorry(e.Exception); e.Handled = true; };
            try
            {
                Pack.Load();
                var engine = new MainForm();
                engine.StartHidden();
                var w = new Shell(engine);
                AskBox.MainWindow = w; app.MainWindow = w;
                app.Run(w);
            }
            catch (PackException ex) { MessageBox.Show(ex.Message, "Detroit DGI Launcher", MessageBoxButton.OK, MessageBoxImage.Warning); }
            catch (Exception ex) { Sorry(ex); }
            GC.KeepAlive(only);
        }

        // One launcher at a time (Dec 20 2026): two would put their older values over each other's. Started again as administrator
        // ("/again"), it waits for the first to close. Null = another one is open.
        static Mutex OnlyOne(int wait)
        {
            try
            {
                var m = new Mutex(false, "DetroitDgiLauncher");
                try { if (m.WaitOne(wait)) return m; } catch (AbandonedMutexException) { return m; }   // the other one was ended by force
                m.Dispose();
            }
            catch (UnauthorizedAccessException) { }   // the other one runs as administrator
            return null;
        }

        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int how);
        static void ShowOther()
        {
            Process me = Process.GetCurrentProcess();
            foreach (Process p in Process.GetProcessesByName(me.ProcessName))
            {
                if (p.Id == me.Id || p.MainWindowHandle == IntPtr.Zero) continue;
                if (IsIconic(p.MainWindowHandle)) ShowWindow(p.MainWindowHandle, 9);
                SetForegroundWindow(p.MainWindowHandle); return;
            }
            MessageBox.Show("The launcher is already open.", "Detroit DGI Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        static void Sorry(Exception ex)
        {
            MessageBox.Show("Something went wrong in the launcher:\n" + ex.Message + "\n\nIf it keeps happening, report it with “Make bug report” in Troubleshooting.", "Detroit DGI Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
