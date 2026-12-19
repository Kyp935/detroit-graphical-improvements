using System;
using System.Windows;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace DbhLauncher
{
    static class NextProgram
    {
        [STAThread]
        static void Main()
        {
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
        }

        static void Sorry(Exception ex)
        {
            MessageBox.Show("Something went wrong in the launcher:\n" + ex.Message + "\n\nIf it keeps happening, report it with “Make bug report” in Troubleshooting.", "Detroit DGI Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
