// The engine's message boxes, in the new window's look. Same calls as System.Windows.Forms.MessageBox.
using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using WF = System.Windows.Forms;

namespace DbhLauncher
{
    static class AskBox
    {
        class Handle : WF.IWin32Window { IntPtr h; public Handle(IntPtr p) { h = p; } IntPtr WF.IWin32Window.Handle { get { return h; } } }
        public static WF.IWin32Window Owner { get { return MainWindow == null ? null : new Handle(new WindowInteropHelper(MainWindow).Handle); } }
        public static Window MainWindow;
        public static Func<string, string, bool> TestAnswer;   // tests: no window, the answer comes from here

        // The engine's texts name the old launcher's pages and buttons.
        public static string Reword(string t)
        {
            return t.Replace("\"Install / update mod files\" (Game page)", "“Reinstall mod files” in Troubleshooting").Replace("\"Install / update mod files\"", "“Reinstall mod files” in Troubleshooting")
                .Replace("\"Make bug report\" (Game page)", "“Make bug report” in Troubleshooting").Replace("The mod is turned off (Game page)", "The mod is turned off in the launcher settings").Replace(" (Game page)", "")
                .Replace("(Upscaling page)", "on the Upscaling page").Replace("(Tools page)", "in the launcher settings").Replace("(Game graphics page)", "on the Game Graphics page").Replace("on on the", "on, see the")
                .Replace(" (Ray Tracing page)", "").Replace("this card's place", "its place").Replace("when you click Launch.", "when you click Play.").Replace("\"Mod enabled\"", "“Mod enabled” in the launcher settings").Replace(" — ", ", ");
        }

        public static WF.DialogResult Show(WF.IWin32Window o, string text, string title) { return Show(o, text, title, WF.MessageBoxButtons.OK); }
        public static WF.DialogResult Show(WF.IWin32Window o, string text, string title, WF.MessageBoxButtons b, WF.MessageBoxIcon i) { return Show(o, text, title, b); }
        public static WF.DialogResult Show(WF.IWin32Window o, string text, string title, WF.MessageBoxButtons b, WF.MessageBoxIcon i, WF.MessageBoxDefaultButton d) { return Show(o, text, title, b); }
        public static WF.DialogResult Show(string text, string title, WF.MessageBoxButtons b, WF.MessageBoxIcon i) { return Show(null, text, title, b); }
        public static WF.DialogResult Show(WF.IWin32Window o, string text, string title, WF.MessageBoxButtons b)
        {
            bool yesNo = b == WF.MessageBoxButtons.YesNo || b == WF.MessageBoxButtons.YesNoCancel;
            bool yes = Open(text, yesNo ? "Yes" : "OK", yesNo ? "No" : null);
            return !yesNo ? WF.DialogResult.OK : yes ? WF.DialogResult.Yes : WF.DialogResult.No;
        }

        public static bool Question(string text, string yes) { return Open(text, yes, "Cancel"); }
        public static string Text(string title, string prompt, string initial) { return null; }   // the new window has its own name box

        static bool Open(string text, string yes, string no)
        {
            text = Reword(text);
            if (TestAnswer != null) return TestAnswer(text, yes);
            string head = text, more = "";
            int cut = text.IndexOf('\n');
            if (cut > 0) { head = text.Substring(0, cut).Trim(); more = text.Substring(cut).Trim(); }
            bool result = false;
            var w = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, SizeToContent = SizeToContent.Height, Width = 480, ShowInTaskbar = false, FontFamily = Ui.Font, Title = "Detroit DGI Launcher", Background = Ui.B(Ui.Bg), UseLayoutRounding = true };
            if (MainWindow != null && MainWindow.IsVisible) { w.Owner = MainWindow; w.WindowStartupLocation = WindowStartupLocation.CenterOwner; } else w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            TextBlock h = Ui.Wrap(head, 17, Ui.Ink); h.FontWeight = FontWeight.FromOpenTypeWeight(600);
            var body = Ui.Stack(false, h);
            if (more.Length > 0) body.Children.Add(Ui.M(Ui.Wrap(more, 15, Ui.Dim), 0, 8, 0, 0));
            var row = Ui.M(Ui.Stack(true), 0, 20, 0, 0); row.HorizontalAlignment = HorizontalAlignment.Right;
            Btn y = Btn.Main(yes, delegate { result = true; w.Close(); }); y.MinWidth = 110; y.IsDefault = true;
            if (no != null) { Btn n = Btn.Box(no, delegate { w.Close(); }); n.Height = 44; n.MinWidth = 110; n.IsCancel = true; row.Children.Add(Ui.M(n, 0, 0, 8, 0)); } else y.IsCancel = true;
            row.Children.Add(y); body.Children.Add(row);
            w.Content = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(1), Background = Ui.Back, Padding = new Thickness(26, 22, 26, 22), Child = body };
            w.Loaded += delegate { y.Focus(); };
            w.MouseLeftButtonDown += delegate { try { w.DragMove(); } catch (InvalidOperationException) { } };
            w.ShowDialog();
            return result;
        }
    }
}
