// The new launcher's window: the frame, sidebar, bar at the bottom, changes with Undo, and the keys.
// Home, setup, presets, troubleshooting and search are in Pages.cs; the settings pages in Settings.cs.
// Design and its history: notes\Features\Launcher redesign.md.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace DbhLauncher
{
    partial class Shell : Window
    {
        public static string Version { get { return Pack.Version; } }   // DGI's, from the data; the exe has its own in Launcher.cs
        const string GitHub = "https://github.com/Kyp935/detroit-graphical-improvements";
        public readonly MainForm Eng;
        public readonly Data D;
        public string PageId = "home";
        string query = "", said = "", lastPreset = "", undoPreset = "";
        Dictionary<WF.Control, double> undo;
        bool closing;
        Border content, footer, navHost;
        Action pageRefresh = delegate { };
        readonly List<Action> navRefresh = new List<Action>();
        TextBox search;
        readonly DispatcherTimer watch = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        static readonly CultureInfo ci = CultureInfo.InvariantCulture;

        string Kept(string k, string d) { return Ini.Get(Eng.ConfigPath, "Launcher", k, d); }
        void Keep(string k, string v) { try { Ini.Set(Eng.ConfigPath, "Launcher", k, v); } catch (Exception) { } }
        static int Int(string s, int d) { int v; return int.TryParse(s, NumberStyles.Integer, ci, out v) ? v : d; }
        static bool Num(string s, out double v) { return double.TryParse(s, NumberStyles.Float, ci, out v); }
        bool LargeText { get { return Kept("LargeText", "0") == "1"; } }
        public string Said { get { return said; } }

        public Shell(MainForm engine)
        {
            Eng = engine;
            D = new Data(engine);
            Title = "Detroit DGI Launcher"; FontFamily = Ui.Font; FontSize = 16; UseLayoutRounding = true;
            Ui.Set(Int(Kept("Surface", "1"), 1), Int(Kept("AccentIndex", "0"), 0));
            showAll = Kept("AllSettings", "0") == "1"; lastPreset = Kept("LastPreset", "");
            Rect area = SystemParameters.WorkArea; double big = LargeText ? 1.25 : 1, x, y, w, h;
            MinWidth = Math.Min(1040 * big, area.Width); MinHeight = Math.Min(620, area.Height);
            Width = Math.Min(1196 * big, area.Width); Height = Math.Min(799 * big, area.Height);
            if (Num(Kept("NextW", ""), out w) && Num(Kept("NextH", ""), out h)) { Width = Math.Max(MinWidth, Math.Min(w, area.Width)); Height = Math.Max(MinHeight, Math.Min(h, area.Height)); }
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            if (Num(Kept("NextX", ""), out x) && Num(Kept("NextY", ""), out y)
                && x > SystemParameters.VirtualScreenLeft - 100 && x < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 200
                && y >= SystemParameters.VirtualScreenTop && y < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 100)
            { WindowStartupLocation = WindowStartupLocation.Manual; Left = x; Top = y; }
            if (Kept("NextMax", "0") == "1") WindowState = WindowState.Maximized;
            if (Eng.State().NeedsSetup) PageId = "setup";
            Build();
            SourceInitialized += delegate { TitleBar(); };
            Activated += delegate { if (closing) return; Eng.Refresh2(); Refresh(); };
            PreviewKeyDown += OnKeys;
            string state = "";
            watch.Tick += delegate { Status s = Eng.State(); string k = s.Title + s.Fix; if (k != state) { state = k; Eng.Refresh2(); Refresh(); } };   // also when the game closed behind this window
            watch.Start();
            Eng.FormClosed += delegate { if (!closing) Close(); };   // the engine closes itself once the game has been started
            Closing += delegate
            {
                closing = true; watch.Stop(); Eng.Flush();
                Rect r = WindowState == WindowState.Normal ? new Rect(Left, Top, ActualWidth, ActualHeight) : RestoreBounds;
                if (!r.IsEmpty) { Keep("NextX", r.X.ToString("F0", ci)); Keep("NextY", r.Y.ToString("F0", ci)); Keep("NextW", r.Width.ToString("F0", ci)); Keep("NextH", r.Height.ToString("F0", ci)); }
                Keep("NextMax", WindowState == WindowState.Maximized ? "1" : "0");
            };
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int size);
        void TitleBar()
        {
            try
            {
                IntPtr h = new WindowInteropHelper(this).Handle; if (h == IntPtr.Zero) return;
                int dark = Ui.Light ? 0 : 1, cap = Ui.SideC.R | Ui.SideC.G << 8 | Ui.SideC.B << 16;
                if (DwmSetWindowAttribute(h, 20, ref dark, 4) != 0) DwmSetWindowAttribute(h, 19, ref dark, 4);
                DwmSetWindowAttribute(h, 35, ref cap, 4);
            }
            catch (Exception) { }
        }

        // ---- the frame. Built again when the colours or the text size change.
        public void Build()
        {
            Icon = Ui.MarkBitmap(64);
            navRefresh.Clear();
            content = new Border(); footer = new Border(); navHost = new Border();
            var main = new Grid();
            main.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); main.ColumnDefinitions.Add(new ColumnDefinition());
            Grid.SetColumn(content, 1); main.Children.Add(navHost); main.Children.Add(content);
            var root = new Grid { Background = Ui.Back };
            root.RowDefinitions.Add(new RowDefinition()); root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(62) });
            Grid.SetRow(footer, 1); root.Children.Add(main); root.Children.Add(footer);
            TextElement.SetForeground(root, Ui.Ink);
            if (LargeText) root.LayoutTransform = new ScaleTransform(1.25, 1.25);
            Background = Ui.B(Ui.Bg);
            Content = root;
            BuildNav(); TitleBar();
            Show(PageId);
        }

        bool Finding { get { return query.Trim().Length > 1; } }

        public void Show(string id)
        {
            PageId = id; pageRefresh = delegate { }; aside = null;
            navHost.Visibility = id == "setup" ? Visibility.Collapsed : Visibility.Visible;
            if (Finding) BuildFound();
            else if (id == "home") BuildHome();
            else if (id == "setup") BuildSetup();
            else if (id == "presets") BuildPresets();
            else if (id == "help") BuildHelp();
            else BuildSettings(D.Page(id));
            Refresh();
        }
        public void Go(string id) { if (query.Length > 0) { query = ""; search.Text = ""; } Show(id); }

        // Everything that shows a value reads it again.
        public void Refresh()
        {
            foreach (Action a in navRefresh) a();
            pageRefresh();
            BuildFooter();
        }

        // ---- changes
        // Runs a change, then says so at the bottom, with Undo when something really changed.
        public void Do(string text, Action change)
        {
            if (MainForm.Running()) { AskBox.Show(null, "Close the game first, then change these settings.", Title); Refresh(); return; }
            Eng.Sync(); Eng.BeginChange();
            Dictionary<WF.Control, double> before = Eng.Snapshot(); string preset = lastPreset;
            change(); Eng.Flush();
            Done(text, before, preset);
        }
        void Done(string text, Dictionary<WF.Control, double> before, string preset)
        {
            if (Eng.Failed) { Eng.BeginChange(); Eng.BackToFiles(); if (lastPreset != preset) SetLastPreset(preset); undo = null; said = "Not saved."; }
            else if (!Eng.AnyDifferent(before)) { undo = null; said = ""; }
            else if (!Eng.HasGame) { undo = null; said = "Not saved: choose the game folder first."; }
            else { undo = before; undoPreset = preset; undoLoads = Eng.Loads; said = text; }
            Refresh();
        }
        // Undo is only for the settings as they were loaded then: not after another game folder was chosen or ReShade.ini changed outside.
        int undoLoads;
        void DropOldUndo() { if (undo != null && undoLoads != Eng.Loads) { undo = null; said = ""; } }
        public bool CanUndo { get { DropOldUndo(); return undo != null; } }
        void Tell(string text) { undo = null; said = text; Refresh(); }
        public void Undo()
        {
            if (!MainForm.Running()) Eng.Sync();
            DropOldUndo(); Dictionary<WF.Control, double> u = undo; undo = null; if (u == null) { Refresh(); return; }
            Eng.BeginChange(); Eng.Restore(u); if (Eng.Failed) { Eng.BeginChange(); Eng.BackToFiles(); said = "Not undone."; } else { SetLastPreset(undoPreset); said = "Undone."; }
            Refresh();
        }
        void SetLastPreset(string n) { lastPreset = n; Keep("LastPreset", n); }
        public void UsePreset(string n, string text, Action also)
        {
            Do(text ?? "Saved: " + n + " preset.", delegate { Eng.UsePreset(n); if (Eng.Matching() == n) SetLastPreset(n); if (also != null) also(); });
        }

        // "Balanced preset", "Balanced preset with your changes" or "Your own settings".
        string PresetLine(string word)
        {
            string m = Eng.Matching();
            if (m.Length > 0) { if (m != lastPreset) lastPreset = m; return m + word; }
            return lastPreset.Length > 0 ? lastPreset + word + " with your changes" : "Your own settings";
        }

        static void Browser(string url) { try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch (Exception) { } }
        // The launcher never goes online itself: this hands the address to the player's browser.
        void OpenGitHub() { Browser(GitHub); Tell("Opened DGI’s GitHub page in your browser."); }

        void OnKeys(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && query.Length > 0) { search.Text = ""; e.Handled = true; return; }
            if ((Keyboard.Modifiers & ModifierKeys.Control) == 0 || PageId == "setup") return;
            if (e.Key == Key.F) { search.Focus(); search.SelectAll(); e.Handled = true; }
            int n = e.Key >= Key.D1 && e.Key <= Key.D9 ? e.Key - Key.D1 : -1, cur = Array.FindIndex(Nav, p => p[0] == PageId), last = Nav.Length - 1;   // the last one is the GitHub link
            if (e.Key == Key.PageDown) n = (cur + 1) % last; else if (e.Key == Key.PageUp) n = (Math.Max(cur, 0) + last - 1) % last;
            if (n >= 0 && n < last) { Go(Nav[n][0]); e.Handled = true; }
        }

        // ---- sidebar
        public static readonly string[][] Nav = {
            new[] { "home", "Home", "" }, new[] { "speed", "Upscaling & Frame Gen", "Picture" }, new[] { "refl", "Reflections", "" }, new[] { "light", "Global Illumination", "" }, new[] { "ao", "Ambient Occlusion", "" }, new[] { "rt", "Ray Tracing", "" },
            new[] { "dof", "Depth of Field & Blur", "" }, new[] { "hdr", "HDR", "" }, new[] { "gfx", "Game Graphics", "Game" }, new[] { "uw", "Ultrawide", "" }, new[] { "presets", "Presets", "More" }, new[] { "help", "Troubleshooting", "" }, new[] { "github", "DGI on GitHub", "" } };
        static readonly Dictionary<string, string> Icons = new Dictionary<string, string> {
            { "home", "M3 9.5L10 3.5L17 9.5V17H12V12.5H8V17H3Z" }, { "speed", "M3.6 15.5A7.5 7.5 0 1 1 16.4 15.5M10 11.6L13.6 7.4" }, { "refl", "M2.5 10H17.5M5.5 7.3L10 2.5L14.5 7.3ZM5.5 12.7L10 17.5L14.5 12.7Z" },
            { "light", "M3 17H17M4.5 4L9.3 14.5L15 5M11.5 6L15.2 4.6L16.3 8.4" }, { "ao", "M10 2.8A5.6 5.6 0 1 1 10 14A5.6 5.6 0 1 1 10 2.8ZM4 17H16" }, { "rt", "M10 4L15.5 15H4.5ZM1.5 11.5L6.3 9.7M13 9.2L18.5 6.5M14 11.2L18.5 11M14.9 13.2L18.5 14.5" },
            { "dof", "M3 7V3H7M13 3H17V7M17 13V17H13M7 17H3V13M10 7.4A2.6 2.6 0 1 1 10 12.6A2.6 2.6 0 1 1 10 7.4Z" }, { "hdr", "M10 2.8A7.2 7.2 0 1 1 10 17.2A7.2 7.2 0 1 1 10 2.8ZM10 2.8V17.2M10 6.5H15.8M10 10H17.2M10 13.5H15.8" },
            { "gfx", "M3 6H9.5M14.5 6H17M3 14H5.5M10.5 14H17M12 3.7A2.3 2.3 0 1 1 12 8.3A2.3 2.3 0 1 1 12 3.7ZM8 11.7A2.3 2.3 0 1 1 8 16.3A2.3 2.3 0 1 1 8 11.7Z" }, { "uw", "M1.8 5H18.2V13.2H1.8ZM7.5 16.5H12.5M10 13.2V16.5" },
            { "presets", "M5.5 3H14.5V17L10 13.3L5.5 17Z" }, { "github", "M8 4H3.8V16.2H16V12M11.5 3.3H16.7V8.5M16.4 3.6L9 11" }, { "help", "M10 2.6A7.4 7.4 0 1 1 10 17.4A7.4 7.4 0 1 1 10 2.6ZM7.8 8.2A2.2 2.2 0 1 1 11.2 10C10.4 10.5 10 10.9 10 11.7M10 14V14.1" } };
        const string Gear = "M8.6 2H11.4L11.9 4.3L13.4 5.2L15.7 4.5L17.1 6.9L15.4 8.5V10.3L17.1 11.9L15.7 14.3L13.4 13.6L11.9 14.5L11.4 16.8H8.6L8.1 14.5L6.6 13.6L4.3 14.3L2.9 11.9L4.6 10.3V8.5L2.9 6.9L4.3 4.5L6.6 5.2L8.1 4.3ZM10 7A2.4 2.4 0 1 1 10 11.8A2.4 2.4 0 1 1 10 7Z";

        // Text and lines in the colour of the button they are in.
        static TextBlock Plain(string s, double size) { TextBlock t = Ui.T(s, size, null); t.ClearValue(TextBlock.ForegroundProperty); return t; }
        static Path LineIcon(string d, double w, Btn owner)
        {
            Path p = Ui.P(d, null, null, w);
            p.SetBinding(Shape.StrokeProperty, new System.Windows.Data.Binding("Foreground") { Source = owner });
            return p;
        }

        string Says(string id) { return D.Say(D.Find(id), D.Value(id)); }
        string NavNow(string id)
        {
            switch (id)
            {
                case "speed": return !D.IsOn("up") ? "Off" : D.Value("scale") < 0 ? "On" : Says("scale");
                case "refl": return D.IsOn("refl") ? "On" : "Off";
                case "light": return D.IsOn("gi") ? Says("giq") : "Off";
                case "ao": return D.IsOn("ao") ? Says("aoq") : "Off";
                case "rt": return D.IsOn("rt") ? "On" : "Off";
                case "dof": return Says("dofm");
                case "hdr": return Says("out");
                case "gfx": double t = D.Value("gtex"); return t == D.Value("gsh") && t == D.Value("gmod") && t == D.Value("gvol") ? Says("gtex") : "Custom";
                case "uw": return D.IsOn("asp") ? "Auto" : "Off";
                default: return "";
            }
        }

        void BuildNav()
        {
            var s = new StackPanel();
            Btn gear = new Btn(null, delegate { Go("app"); }) { Width = 34, Height = 34, HorizontalContentAlignment = HorizontalAlignment.Center, RestInk = Ui.Dim, OverInk = Ui.Ink, ToolTip = "Launcher settings" };
            AutomationProperties.SetName(gear, "Launcher settings");
            gear.Content = Ui.Art(20, 20, 20, 20, LineIcon(Gear, 1.5, gear));
            var mark = new Image { Source = Ui.MarkBitmap(144), Width = 36, Height = 36 }; RenderOptions.SetBitmapScalingMode(mark, BitmapScalingMode.HighQuality);
            StackPanel names = Ui.Stack(false, Ui.T("Detroit DGI", 19, Ui.Ink, 600), Ui.T("Graphical Improvements", 13, Ui.Dim));
            s.Children.Add(Ui.M(Ui.Sides(Ui.Stack(true, mark, Ui.Mid(Ui.M(names, 11, 0, 0, 0))), gear), 12, 0, 0, 10));
            search = Ui.Input(14); search.Height = 34; search.Text = query; AutomationProperties.SetName(search, "Search settings and help");
            TextBlock hint = Ui.Mid(Ui.M(Ui.T("Search settings", 14, Ui.Dim), 12, 0, 0, 0)); hint.IsHitTestVisible = false;
            hint.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            search.TextChanged += delegate
            {
                hint.Visibility = search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                bool was = Finding; if (query == search.Text) return; query = search.Text;
                if (was || Finding) Show(PageId);
            };
            var sg = new Grid(); sg.Children.Add(search); sg.Children.Add(hint); s.Children.Add(Ui.M(sg, 0, 0, 0, 6));
            foreach (string[] n in Nav)
            {
                string id = n[0];
                if (n[2].Length > 0) s.Children.Add(Ui.M(Ui.T(n[2], 13, Ui.Dim), 12, 10, 0, 4));
                Btn b = new Btn(null, delegate { if (id == "github") OpenGitHub(); else Go(id); }) { Height = 31, Padding = new Thickness(12, 0, 12, 0), RestInk = Ui.Dim, OverInk = Ui.Ink, HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 0, 0, 2) };
                AutomationProperties.SetName(b, n[1]);
                TextBlock now = Ui.T("", 13, Ui.Dim);
                b.Content = Ui.Sides(Ui.Stack(true, Ui.Art(20, 20, 20, 20, LineIcon(Icons[id], 1.5, b)), Ui.Mid(Ui.M(Plain(n[1], 16), 10, 0, 0, 0))), now);
                navRefresh.Add(delegate { b.Chosen = id == PageId && !Finding; now.Text = NavNow(id); now.Foreground = now.Text == "Off" ? Ui.Dim : Ui.Ink; });
                s.Children.Add(b);
            }
            navRefresh.Add(delegate { gear.Chosen = PageId == "app" && !Finding; });
            navHost.Child = Ui.Scroll(Ui.M(s, 12, 14, 12, 12)); navHost.Width = 290; navHost.Background = Ui.SidePanel;
        }

        // ---- the bar at the bottom: a ring in the accent colour when all is well, a sign in it for attention, a triangle for a problem
        void BuildFooter()
        {
            Status st = Eng.State(); DropOldUndo();
            bool setup = PageId == "setup", bad = st.Tone == Tone.Problem, warn = st.Tone == Tone.Attention;
            if (setup)
            {
                int n = SetupStep(); st.Title = "Step " + (n + 1) + " of 4: " + new[] { "find the game", "install ReShade", "install the mod files", "choose a preset" }[n];
                st.Sub = "Play is available once setup is done."; st.Fix = ""; st.CanPlay = false; bad = false; warn = true;
            }
            else if (bad && st.Title.StartsWith("ReShade")) { st.Fix = "Set up ReShade"; st.FixGo = delegate { reshadeDone = false; Go("setup"); }; }
            if (!setup && st.Tone == Tone.Ready) st.Sub = said.Length > 0 ? said : PresetLine(" preset") + (Eng.TestBuild ? ", test build installed" : "");
            else if (!setup && warn && said.Length > 0) st.Sub = said;
            if (undo != null && st.Fix.Length == 0 && !bad && !st.Running && !setup) { st.Fix = "Undo"; st.FixGo = Undo; }
            Brush c = bad ? Ui.Bad : warn ? Ui.Warn : Ui.Led;
            Path halo = Ui.P("M24 2.5A21.5 21.5 0 1 1 24 45.5A21.5 21.5 0 1 1 24 2.5Z", null, c, 3); halo.Opacity = bad ? 0 : .28;
            Viewbox light = Ui.Art(38, 38, 48, 48, halo, Ui.P(bad ? "M24 8L41.5 38.5H6.5Z" : "M24 9A15 15 0 1 1 24 39A15 15 0 1 1 24 9Z", null, c, bad ? 4 : 5.5));
            if (bad || warn) ((Canvas)light.Child).Children.Add(Ui.P(bad ? "M24 20V28M24 33V33.01" : "M24 18V26M24 31V31.01", null, c, 3.5));
            TextBlock sub = Ui.T(st.Sub, 14, Ui.Dim), title = Ui.T(st.Title, 17, Ui.Ink, 600); sub.TextTrimming = title.TextTrimming = TextTrimming.CharacterEllipsis; sub.ToolTip = st.Sub;
            var g = new Grid(); foreach (GridLength w in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = w });
            StackPanel words = Ui.Mid(Ui.M(Ui.Stack(false, title, sub), 16, 0, 16, 0)); Grid.SetColumn(words, 1);
            g.Children.Add(light); g.Children.Add(words);
            if (st.Fix.Length > 0)
            {
                Action go = st.FixGo; Btn f = Ui.M(Btn.Box(st.Fix, delegate { go(); Refresh(); }), 0, 0, 16, 0);
                f.Height = 42; f.Padding = new Thickness(20, 0, 20, 0); Grid.SetColumn(f, 2); g.Children.Add(Ui.Mid(f));
            }
            Btn play = Btn.Main(st.Running ? "Running" : "Play", delegate { Eng.Play(); if (!closing) Refresh(); });
            play.Height = 42; play.Width = 180; ((TextBlock)play.Content).FontSize = 18; play.IsEnabled = st.CanPlay;
            Grid.SetColumn(play, 3); g.Children.Add(Ui.Mid(play));
            footer.Child = g; footer.Background = Ui.SidePanel; footer.BorderBrush = Ui.Line; footer.BorderThickness = new Thickness(0, 1, 0, 0); footer.Padding = new Thickness(24, 0, 28, 0);
        }
    }
}
