// The settings pages: one row per setting (data\rows.json) and the panel on the right that explains the chosen one.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace DbhLauncher
{
    partial class Shell
    {
        bool showAll;
        int cmp = 1;
        string jump;                  // scroll to this setting once its page is drawn
        public readonly Dictionary<string, string> sel = new Dictionary<string, string>();   // the chosen setting of each page
        StackPanel aside;
        readonly List<Border> rowBoxes = new List<Border>();

        public void SetAll(bool on) { showAll = on; Keep("AllSettings", on ? "1" : "0"); }

        // What the built-in presets set (PresetStore.BuiltInValues): after a preset, "changed" means changed since that preset.
        static readonly string[] PresetIds = { "up", "scale", "gi", "giq", "gires", "gim", "refl", "rays", "rst", "ao", "aoq", "aom" };
        public static readonly Dictionary<string, double[]> PresetValues = new Dictionary<string, double[]> {
            { "Performance", new double[] { 1, 1, 1, 0, 1, 0, 1, 1, 64, 1, 0, 0 } }, { "Balanced", new double[] { 1, 2, 1, 1, 0, 0, 1, 2, 80, 1, 1, 0 } },
            { "Quality", new double[] { 1, 3, 1, 2, 0, 0, 1, 2, 96, 1, 2, 0 } }, { "Max", new double[] { 1, 4, 1, 3, 0, 1, 1, 4, 128, 1, 3, 2 } } };
        public double BaseOf(Item i)
        {
            int n = Array.IndexOf(PresetIds, i.Id); double[] p;
            if (n >= 0 && PresetValues.TryGetValue(lastPreset, out p)) return p[n];
            if (i.Levels != null) return i.Base;
            return i.C == null ? double.NaN : Data.ToShown(i, Eng.DefaultOf(i.C));
        }

        public void Set(Item i, double v)
        {
            string text = "Saved: " + i.Name + (i.IsSwitch ? " " : ", ") + D.Say(i, v) + ".";
            if (i.Levels == null) { Do(text, delegate { MainForm.Write(i.C, Data.ToEngine(i, v)); }); return; }
            if (v < i.Levels.Count) Do(text, delegate
            {
                var d = new Dictionary<WF.Control, double>();
                foreach (var kv in i.Levels[(int)v]) { Item x = D.Find(kv.Key); d[x.C] = Data.ToEngine(x, kv.Value); }
                Eng.Restore(d);
            });
        }
        void Flip(Item i) { Set(i, D.Value(i) != 0 ? 0 : 1); }

        // Why a setting has no effect now ("" = it works); hide = not shown at all; locked = another feature does its job.
        public string Wait(Item i, out bool hide, out bool locked)
        {
            hide = i.Adv && !showAll; locked = false;
            if (i.Gate == "hide" && i.C != null && !Eng.AppliesNow(i.C)) hide = true;
            if (hide) return "";
            foreach (string on in i.On) { Item o = D.Find(on, i.Page.Id); if (D.Value(o) == 0) return "Used when " + o.Name + " is on."; }
            if (i.C != null) { string g = Eng.GreyReason(i.C); if (g.Length > 0) { locked = true; return AskBox.Reword(g); } }
            if (i.Id == "cas" || i.Id == "casn") return D.IsOn("up") || D.Value("out") == 1 ? i.Why : "";
            if (i.Gate == "dim" && i.C != null && !Eng.AppliesNow(i.C)) return i.Why.Length > 0 ? i.Why : " ";
            return "";
        }

        static readonly double[] Shrink = { 3, 2, 1.7, 1.5, 1 };   // screen size divided by render size, per quality preset
        string PageLine(SetPage p)
        {
            System.Drawing.Size s = NativeScreen.Primary(); string full = s.Width + " × " + s.Height;
            if (p.Id == "uw") return "Your screen: " + full + ".";
            if (p.Id == "app") return "DGI " + Version + (Eng.GpuName.Length > 0 ? " on " + Card() : "") + ".";
            if (p.Id != "speed") return p.Line;
            if (!D.IsOn("up")) return "Off: the game’s own TAA.";
            string by = Eng.UsesDlss ? "DLSS" : "FSR"; int n = (int)D.Value("scale");
            if (n < 0) return "Renders at the game’s own scale, with " + by + ".";
            return Shrink[n] == 1 ? "Renders at native " + full + ", " + by + " as anti-aliasing only." : "Renders at " + Math.Round(s.Width / Shrink[n]) + " × " + Math.Round(s.Height / Shrink[n]) + ", upscaled to " + full + " by " + by + ".";
        }

        static readonly Dictionary<string, string> EnginePages = new Dictionary<string, string> { { "speed", "Upscaling" }, { "refl", "Reflections" }, { "light", "Global Illumination" }, { "ao", "Ambient Occlusion" }, { "rt", "Ray Tracing" }, { "dof", "Depth of Field & Blur" }, { "hdr", "HDR" }, { "gfx", "Game graphics" }, { "uw", "Ultrawide" } };

        void BuildSettings(SetPage p)
        {
            rowBoxes.Clear();
            var up = new List<Action>(); var list = new StackPanel(); StackPanel depth = null;
            if (p.Items.Exists(i => i.Adv))
            {
                depth = Ui.Stack(true);
                for (int n = 0; n < 2; n++)
                {
                    bool all = n == 1; Btn b = Btn.Seg(all ? "All settings" : "Main settings", delegate { SetAll(all); Refresh(); });
                    ((TextBlock)b.Content).FontSize = 14; depth.Children.Add(b); up.Add(delegate { b.Chosen = showAll == all; });
                }
            }
            TextBlock line = Ui.Wrap("", 16, Ui.Dim); up.Add(delegate { line.Text = PageLine(p); });
            TextBlock h = Ui.H1(p.Name); h.TextWrapping = TextWrapping.Wrap;
            list.Children.Add(Ui.M(Ui.Stack(false, Ui.Sides(h, depth == null ? null : Ui.Box(depth, Ui.Field, 5, new Thickness(2))), Ui.M(line, 0, 3, 0, 0)), 12, 0, 12, 10));
            var notes = new StackPanel(); list.Children.Add(Ui.M(notes, 12, 0, 12, 0));
            string eng; if (EnginePages.TryGetValue(p.Id, out eng)) up.Add(NoticesOf(eng, notes));
            string cur; if (!sel.TryGetValue(p.Id, out cur) || !p.Items.Exists(i => i.Id == cur)) sel[p.Id] = p.Id == "speed" ? "scale" : (p.Items.Find(i => i.Kind != "head" || i.Sw) ?? p.Items[0]).Id;
            foreach (Item i in p.Items) list.Children.Add(Row(i, up));
            up.Add(Mark);
            if (p.Items.Exists(i => i.C != null && !double.IsNaN(Eng.DefaultOf(i.C)))) list.Children.Add(ResetPage(p));
            aside = new StackPanel();
            var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(312) });
            var side = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(1, 0, 0, 0), Child = Ui.Scroll(Ui.M(aside, 22, 22, 22, 18)) }; Grid.SetColumn(side, 1);
            g.Children.Add(Ui.Scroll(Ui.M(list, 16, 14, 16, 14))); g.Children.Add(side); content.Child = g;
            pageRefresh = delegate { foreach (Action a in up) a(); Explain(); };
            if (jump == null) return;
            string j = jump; jump = null;
            Dispatcher.BeginInvoke(new Action(delegate { Border b = rowBoxes.Find(x => ((Item)x.Tag).Id == j); if (b != null) b.BringIntoView(); }), DispatcherPriority.Loaded);
        }

        // The engine's warnings for this page: why something will not run.
        Action NoticesOf(string page, StackPanel into)
        {
            string seen = null;
            return delegate
            {
                List<string> l = Eng.Notices(page); string k = string.Join("|", l.ToArray()); if (k == seen) return;
                seen = k; into.Children.Clear();
                foreach (string t in l)
                {
                    Viewbox sign = Ui.Art(18, 18, 20, 20, Ui.P("M10 2.5L18 17H2ZM10 8V11.5M10 14.2V14.21", null, Ui.Warn, 1.6)); sign.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(sign, Dock.Left);
                    var d = new DockPanel(); d.Children.Add(Ui.M(sign, 0, 1, 10, 0)); d.Children.Add(Ui.Wrap(t, 14, Ui.Ink));
                    into.Children.Add(Ui.M(Ui.Box(d, Ui.Field, 4, new Thickness(12, 9, 12, 9)), 0, 0, 0, 8));
                }
            };
        }

        FrameworkElement ResetPage(SetPage p)
        {
            string name = p.Name.Replace('\u00a0', ' ');
            Btn reset = Btn.Box("Reset this page", delegate
            {
                if (!AskBox.Question("Put the " + name + " settings back to their defaults?", "Reset")) return;
                Do("Saved: " + name + " back to defaults.", delegate
                {
                    var d = new Dictionary<WF.Control, double>();
                    foreach (Item i in p.Items) if (i.C != null && !double.IsNaN(Eng.DefaultOf(i.C))) d[i.C] = Eng.DefaultOf(i.C);
                    Eng.Restore(d);
                });
            });
            reset.HorizontalAlignment = HorizontalAlignment.Left;
            return Ui.M(reset, 12, 16, 0, 4);
        }

        // ---- rows
        void Choose(Item i) { if (sel[i.Page.Id] == i.Id) return; sel[i.Page.Id] = i.Id; Mark(); Explain(); }
        void Mark() { foreach (Border b in rowBoxes) { var i = (Item)b.Tag; b.Background = i.Kind != "head" && i.Kind != "pics" && sel[i.Page.Id] == i.Id ? Ui.Hl : Brushes.Transparent; } }

        FrameworkElement Row(Item i, List<Action> up)
        {
            bool head = i.Kind == "head";
            TextBlock name = Plain(i.Label, head ? 17 : 16); if (head) name.FontWeight = FontWeight.FromOpenTypeWeight(600);
            var back = new Btn(null, delegate { Set(i, BaseOf(i)); }) { Width = 24, Height = 24, HorizontalContentAlignment = HorizontalAlignment.Center, ToolTip = "Reset", Margin = new Thickness(8, 0, 0, 0), Over = Ui.Field };
            back.Content = Ui.Art(14, 14, 14, 14, Ui.P("M3 2V5.5H6.5M3.3 5.3A4.7 4.7 0 1 1 2.5 8.5", null, Ui.Led, 1.6)); AutomationProperties.SetName(back, "Reset " + i.Label);
            StackPanel left = Ui.Stack(true, Ui.Mid(name), Ui.Mid(back));
            FrameworkElement right = null; Action refresh = delegate { };
            if (i.Id == "large") right = LargeSwitch(i, out refresh);
            else if (i.IsSwitch) { var sw = new Switch(i.Label, delegate { Flip(i); }); refresh = delegate { sw.On = D.Value(i) != 0; }; right = sw; }
            else if (i.Kind == "seg" || i.Kind == "big") right = Group(i, out refresh);
            else if (i.Kind == "num") right = Number(i, out refresh);
            else if (i.Kind == "step") right = Stepper(i, out refresh);
            else if (i.Kind == "dots") right = Dots();
            else if (i.Kind == "btn") right = Button(i, out refresh);
            else if (i.Kind == "pics") right = Pictures(i, out refresh);

            FrameworkElement body;
            if (i.Kind == "big") body = Ui.M(Ui.Stack(false, Ui.M(Ui.Sides(left, Ui.T(i.Hint.Length > 0 ? i.Hint : "Faster on the left, sharper on the right", 14, Ui.Dim)), 0, 0, 0, 6), right), 0, 8, 0, 10);
            else if (i.Kind == "pics") body = Ui.M(right, 0, 6, 0, 0);
            else { Grid g = Ui.Sides(left, right); g.MinHeight = head ? 40 : 42; body = g; }
            var box = new Border { Child = body, Padding = new Thickness(12, 0, 12, 0), CornerRadius = new CornerRadius(head ? 0 : 6), Tag = i, Background = Brushes.Transparent };
            if (head) { box.BorderBrush = Ui.Line; box.BorderThickness = new Thickness(0, 1, 0, 0); box.Margin = new Thickness(0, 6, 0, 0); }
            box.MouseEnter += delegate { if (Mouse.LeftButton != MouseButtonState.Pressed) Choose(i); };
            box.GotKeyboardFocus += delegate { Choose(i); };
            rowBoxes.Add(box);
            up.Add(delegate
            {
                bool hide, locked; string wait = Wait(i, out hide, out locked); box.Visibility = hide ? Visibility.Collapsed : Visibility.Visible;
                if (hide) return;
                refresh();
                double b = head || i.Kind == "pics" ? double.NaN : BaseOf(i);
                back.Visibility = !double.IsNaN(b) && D.Value(i) != b && !locked ? Visibility.Visible : Visibility.Collapsed;
                TextElement.SetForeground(box, wait.Length > 0 ? Ui.Dim : Ui.Ink);
                if (right != null) { right.Opacity = wait.Length > 0 ? .5 : 1; right.IsEnabled = !locked; }
            });
            return box;
        }

        FrameworkElement Group(Item i, out Action refresh)
        {
            bool big = i.Kind == "big"; var btns = new List<Btn>(); Panel s = big ? (Panel)new Grid() : Ui.Stack(true);
            Action make = delegate
            {
                string[] names = i.Id == "surf" ? i.Opts : D.Names(i); if (btns.Count == names.Length) return;
                btns.Clear(); s.Children.Clear(); int total = 0; foreach (string x in names) total += x.Length;
                for (int n = 0; n < names.Length; n++)
                {
                    int v = n; Action go = delegate { if (i.Id == "surf") Look(v, Ui.AccentIndex); else if (!btns[v].Chosen) Set(i, v); };
                    Btn b = Btn.Seg(big ? null : names[n], go); b.Margin = new Thickness(n == 0 ? 0 : 2, 0, 0, 0);
                    if (big)
                    {
                        b.Height = 52; b.Padding = new Thickness(9, 0, 4, 0); b.HorizontalContentAlignment = HorizontalAlignment.Left;
                        b.Content = Ui.Stack(false, Plain(names[n], 16), Plain(i.Big[n][1], 13));
                        double w = Math.Max(names[n].Length * 1.25, i.Big[n][1].Length) + 3; ((Grid)s).ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w, GridUnitType.Star) }); Grid.SetColumn(b, n);
                    }
                    else if (total > 24) b.Padding = new Thickness(9, 0, 9, 0);
                    AutomationProperties.SetName(b, i.Label + ": " + names[n] + (big ? ", " + i.Big[n][1] : "")); btns.Add(b); s.Children.Add(b);
                }
            };
            refresh = delegate { make(); double v = i.Id == "surf" ? Ui.Surface : D.Value(i); for (int n = 0; n < btns.Count; n++) btns[n].Chosen = n == v; };
            return Ui.Box(s, Ui.Field, 5, new Thickness(2));
        }

        FrameworkElement Number(Item i, out Action refresh)
        {
            var nb = (NumBox)i.C; bool busy = false, stopped = false; Dictionary<WF.Control, double> before = null; string preset = "";
            var bar = new Bar(i.Label, (double)nb.Minimum, (double)nb.Maximum, (double)nb.Step);
            TextBox t = Ui.Input(16); t.Width = 92; t.Height = 30; t.TextAlignment = TextAlignment.Right; t.Background = Brushes.Transparent; t.Padding = new Thickness(4, 0, 4, 0); t.ClearValue(Control.ForegroundProperty);
            t.SetBinding(Control.ForegroundProperty, new System.Windows.Data.Binding { Path = new PropertyPath(TextElement.ForegroundProperty), RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Border), 1) });
            t.ToolTip = "Click to type a value"; t.MaxLength = 8; AutomationProperties.SetName(t, i.Label + ", value");
            Func<string> words = delegate { return D.Say(i, D.Value(i)); }; Func<string> raw = delegate { return D.Value(i).ToString(ci); };
            bar.DragStart = delegate { stopped = MainForm.Running(); if (stopped) return; before = Eng.Snapshot(); preset = lastPreset; NumBox.Hold(true); };
            bar.Moved = delegate(double v)
            {
                if (busy || stopped) return;
                if (before == null) { Set(i, v); return; }   // arrow keys
                MainForm.Write(i.C, v); t.Text = words(); Explain();
            };
            bar.DragEnd = delegate
            {
                NumBox.Hold(false); Dictionary<WF.Control, double> b = before; before = null;
                if (stopped) { stopped = false; Do("", delegate { }); return; }   // says why, and puts the slider back
                if (b == null) return;
                Eng.Flush(); Done("Saved: " + i.Name + ", " + words() + ".", b, preset);
            };
            Action commit = delegate { double v; if (Num(t.Text.Trim().Replace(',', '.'), out v)) { v = Math.Max(bar.Minimum, Math.Min(bar.Maximum, v)); if (v != D.Value(i)) Set(i, v); } };
            t.GotKeyboardFocus += delegate { t.Background = Ui.Field; t.Text = raw(); t.Dispatcher.BeginInvoke(new Action(t.SelectAll)); };
            t.LostKeyboardFocus += delegate { t.Background = Brushes.Transparent; commit(); t.Text = words(); };
            t.KeyDown += delegate(object o, KeyEventArgs e)
            {
                if (e.Key != Key.Enter && e.Key != Key.Escape) return;
                if (e.Key == Key.Enter) commit(); t.Text = raw(); t.SelectAll(); e.Handled = true;
            };
            refresh = delegate { busy = true; bar.Value = D.Value(i); if (!t.IsKeyboardFocused) t.Text = words(); busy = false; };
            return Ui.Stack(true, Ui.Mid(bar), Ui.Mid(Ui.M(t, 6, 0, 0, 0)));
        }

        FrameworkElement Stepper(Item i, out Action refresh)
        {
            Action<int> turn = delegate(int d) { int n = D.Names(i).Length; if (n > 0) Set(i, ((int)D.Value(i) + d + n) % n); };
            TextBlock t = Plain("", 16); t.FontWeight = FontWeight.FromOpenTypeWeight(600); t.MinWidth = 120; t.TextAlignment = TextAlignment.Center;
            StackPanel s = Ui.Stack(true);
            for (int k = 0; k < 2; k++)
            {
                int d = k == 0 ? -1 : 1; Btn b = Btn.Seg(null, delegate { turn(d); }); b.Padding = new Thickness(10, 0, 10, 0);
                b.Content = Ui.Art(10, 12, 10, 12, LineIcon(k == 0 ? "M7.5 1.5L2.5 6L7.5 10.5" : "M2.5 1.5L7.5 6L2.5 10.5", 1.8, b)); AutomationProperties.SetName(b, i.Label + (k == 0 ? ": previous" : ": next"));
                if (k == 1) s.Children.Add(Ui.Mid(t)); s.Children.Add(b);
            }
            refresh = delegate { t.Text = D.Say(i, D.Value(i)); };
            return Ui.Box(s, Ui.Field, 5, new Thickness(2));
        }

        // ---- the launcher's own settings
        FrameworkElement LargeSwitch(Item i, out Action refresh)
        {
            var sw = new Switch(i.Label, delegate
            {
                bool on = !LargeText; Keep("LargeText", on ? "1" : "0"); double f = on ? 1.25 : 1; Rect a = SystemParameters.WorkArea;
                MinWidth = Math.Min(1040 * f, a.Width); if (WindowState == WindowState.Normal) { Width = Math.Min(1196 * f, a.Width); Height = Math.Min(799 * f, a.Height); Left = Math.Max(a.Left, Math.Min(Left, a.Right - Width)); Top = Math.Max(a.Top, Math.Min(Top, a.Bottom - Height)); }
                undo = null; said = "Saved: Large text " + (on ? "on." : "off."); Build();
            });
            refresh = delegate { sw.On = LargeText; };
            return sw;
        }

        public void Look(int surface, int accent)
        {
            bool bg = surface != Ui.Surface; Keep("Surface", surface.ToString()); Keep("AccentIndex", accent.ToString()); Ui.Set(surface, accent);
            undo = null; said = bg ? "Saved: " + new[] { "Midnight", "Charcoal", "Black", "Light" }[surface] + " background." : "Saved: " + Ui.AccentNames[accent] + " accent."; Build();
        }

        FrameworkElement Dots()
        {
            StackPanel s = Ui.Stack(true);
            for (int n = 0; n < Ui.AccentNames.Length; n++)
            {
                int a = n; bool on = n == Ui.AccentIndex;
                var b = new Btn(null, delegate { Look(Ui.Surface, a); }) { Width = 28, Height = 28, Round = new CornerRadius(14), BorderThickness = new Thickness(2), BorderBrush = on ? Ui.Ink : Brushes.Transparent, Margin = new Thickness(n == 0 ? 0 : 6, 0, 0, 0), HorizontalContentAlignment = HorizontalAlignment.Center, ToolTip = Ui.AccentNames[n] };
                b.Content = new Ellipse { Width = 18, Height = 18, Fill = Ui.B(Ui.AccentDark[n]) }; AutomationProperties.SetName(b, Ui.AccentNames[n]); if (on) AutomationProperties.SetItemStatus(b, "Selected"); s.Children.Add(b);
            }
            return s;
        }

        FrameworkElement Button(Item i, out Action refresh)
        {
            TextBlock t = Ui.T("", 14, Ui.Dim);
            Btn b = Btn.Box(i.BtnText, delegate
            {
                if (i.Id == "folder") Eng.Browse();
                else if (i.Id == "resetall")
                {
                    Dictionary<WF.Control, double> old = Eng.Snapshot(); string p = lastPreset; Eng.ResetAll();
                    if (Eng.AnyDifferent(old)) { SetLastPreset("Default"); Done("Every mod setting is back to its default.", old, p); return; }
                }
                else if (i.Id == "clearini") { Eng.ClearPresetsInIni(); undo = null; said = ""; }
                else if (i.Id == "credits") Eng.Open(System.IO.Path.Combine(Eng.AppDir, "THIRD_PARTY_NOTICES.md"));
                Refresh();
            });
            b.Height = 36; AutomationProperties.SetName(b, i.Label + ": " + i.BtnText);
            refresh = delegate { if (i.Id == "folder") t.Text = !Eng.HasGame ? "Not found" : Eng.IsEpic ? "Found (Epic Games)" : "Found"; };
            return Ui.Stack(true, Ui.Mid(t), Ui.Mid(Ui.M(b, 12, 0, 0, 0)));
        }

        // Ultrawide: both choices as pictures.
        FrameworkElement Pictures(Item i, out Action refresh)
        {
            StackPanel s = Ui.Stack(false); var btns = new List<Btn>(); var used = new List<TextBlock>(); const double w = 366, h = 153;
            for (int n = 0; n < i.Big.Length; n++)
            {
                int v = n; var c = new Canvas { Width = w, Height = h, Background = Brushes.Black, ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Left }; double pw = n == 0 ? w * .744 : w;
                var pic = new Rectangle { Width = pw, Height = h, Fill = new ImageBrush(Ui.Pic("hero")) { Stretch = Stretch.UniformToFill } }; Canvas.SetLeft(pic, (w - pw) / 2); c.Children.Add(pic);
                if (n == 1) { var hud = new Rectangle { Width = w * .744, Height = h * .9, Stroke = Ui.B("#ccffffff"), StrokeDashArray = new DoubleCollection { 4, 3 }, StrokeThickness = 1 }; Canvas.SetLeft(hud, w * .128); Canvas.SetTop(hud, h * .05); c.Children.Add(hud); }
                TextBlock u = Ui.T("", 14, Ui.Led); used.Add(u);
                var b = new Btn(null, delegate { Set(i, v); }) { Rest = Ui.Card, Over = Ui.CardHover, Padding = new Thickness(12), BorderThickness = new Thickness(2), Round = new CornerRadius(6), HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 0, 0, 12) };
                b.Content = Ui.Stack(false, c, Ui.M(Ui.Sides(Ui.T(i.Big[n][0], 16, Ui.Ink, 600), u), 0, 10, 0, 2), Ui.Wrap(i.Big[n][1], 14, Ui.Dim)); AutomationProperties.SetName(b, i.Big[n][0]); btns.Add(b); s.Children.Add(b);
            }
            refresh = delegate { for (int n = 0; n < btns.Count; n++) { bool on = D.Value(i) == n; btns[n].BorderBrush = on ? Ui.Led : Brushes.Transparent; used[n].Text = on ? "In use" : ""; AutomationProperties.SetItemStatus(btns[n], on ? "Selected" : ""); } };
            return s;
        }

        // ---- the panel on the right
        static Brush Paint(object o)
        {
            string s = Convert.ToString(o); if (s == "none" || s == "") return null;
            switch (s)
            {
                case "var(--led)": return Ui.Led; case "var(--ink)": return Ui.Ink; case "var(--dim)": return Ui.Dim; case "var(--line)": return Ui.Line;
                case "var(--raise)": return Ui.Light ? Ui.Line : Ui.Raise; case "var(--warn)": return Ui.Warn; case "var(--bad)": return Ui.Bad; default: return Ui.B(s);
            }
        }
        static double N(object o) { return Convert.ToDouble(o, CultureInfo.InvariantCulture); }
        static Border Photo(string name, double h, CornerRadius r) { return new Border { Height = h, CornerRadius = r, Background = new ImageBrush(Ui.Pic(name)) { Stretch = Stretch.UniformToFill } }; }

        public static FrameworkElement Drawing(object[] shapes, object[] words)
        {
            var c = new Canvas { Width = 272, Height = 167, ClipToBounds = true };
            foreach (object o in shapes) { var a = (object[])o; Path p = Ui.P((string)a[0], Paint(a[1]), Paint(a[2]), N(a[3])); p.Opacity = N(a[4]); c.Children.Add(p); }
            foreach (object o in words)
            {
                var a = (object[])o; string anchor = (string)a[3]; TextBlock t = Ui.T(Convert.ToString(a[2]), 12, Paint(a[4])); t.FontFamily = Ui.Font; t.Measure(new Size(1000, 100)); double w = t.DesiredSize.Width;
                Canvas.SetLeft(t, N(a[0]) - (anchor == "middle" ? w / 2 : anchor == "end" ? w : 0)); Canvas.SetTop(t, N(a[1]) - 11); c.Children.Add(t);
            }
            return new Border { Background = Ui.Field, CornerRadius = new CornerRadius(4), Height = 164.5, Child = new Viewbox { Child = c } };
        }

        FrameworkElement Picture(Dictionary<string, object> pic)
        {
            const double W = 268, H = 164.2; object v, clip; var s = new StackPanel();
            if (pic.TryGetValue("pair", out v))
            {
                s.Children.Add(Photo((string)((object[])v)[cmp], H, new CornerRadius(4, 4, 0, 0)));
                var g = new UniformGrid { Rows = 1 }; object names; var say = pic.TryGetValue("names", out names) ? (object[])names : new object[] { "Off", "On" };
                for (int n = 0; n < 2; n++) { int k = n; Btn b = Btn.Seg((string)say[n], delegate { cmp = k; Explain(); }); b.Height = 34; b.Chosen = cmp == n; b.Margin = new Thickness(n == 0 ? 0 : 2, 0, 0, 0); g.Children.Add(b); }
                s.Children.Add(Ui.Box(g, Ui.Field, 0, new Thickness(2)));
            }
            else if (pic.TryGetValue("base", out v))
            {
                var g = new Grid { Height = H }; g.Children.Add(Photo((string)v, H, new CornerRadius(4)));
                Border over = Photo((string)pic["over"], H, new CornerRadius(4)); over.Opacity = N(pic["mix"]);
                if (pic.TryGetValue("clip", out clip)) over.Clip = new RectangleGeometry(new Rect(W * N(clip) / 100, 0, W, H));
                g.Children.Add(over); s.Children.Add(g);
            }
            else s.Children.Add(Drawing((object[])pic["p"], (object[])pic["t"]));
            AutomationProperties.SetName(s, Convert.ToString(pic["alt"])); s.Children.Add(Ui.M(Ui.Wrap(Convert.ToString(pic["cap"]), 13, Ui.Dim), 0, 5, 0, 0));
            return s;
        }

        FrameworkElement Nits()
        {
            bool own = D.Value("peak") == 1; double top = own ? D.Value("peakn") : 1000; var s = new StackPanel();
            Action<string, double, string, Brush> bar = delegate(string n, double v, string t, Brush b)
            {
                var g = new Grid { Height = 8, Margin = new Thickness(0, 4, 0, 5) }; g.Children.Add(new Border { Background = Ui.Line, CornerRadius = new CornerRadius(2) });
                g.Children.Add(new Border { Background = b, CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Left, Width = 240 * Math.Min(1, v / top) });
                s.Children.Add(Ui.Sides(Ui.T(n, 14, Ui.Ink), Ui.T(t, 14, Ui.Ink))); s.Children.Add(g);
            };
            bar("UI", D.Value("uin"), D.Value("uin") + " nits", Ui.Ink); bar("Game white", D.Value("gamen"), D.Value("gamen") + " nits", Ui.Ink); bar("Peak", top, own ? top + " nits" : "from your screen", Ui.Led);
            return Ui.Box(s, Ui.Field, 4, new Thickness(14, 12, 14, 8));
        }

        FrameworkElement Meters(Usage u)
        {
            StackPanel s = Ui.Stack(false, Ui.M(Ui.Wrap(u.Title, 15, Ui.Ink), 0, 0, 0, 5)); ((TextBlock)s.Children[0]).FontWeight = FontWeight.FromOpenTypeWeight(600);
            foreach (var b in u.Bars)
            {
                int level = b.Value.Value; var g = new UniformGrid { Rows = 1, Margin = new Thickness(-1.5, 0, -1.5, 0) };
                for (int n = 1; n <= 5; n++) g.Children.Add(new Border { Height = 6, CornerRadius = new CornerRadius(2), Margin = new Thickness(1.5, 0, 1.5, 0), Background = n > level ? Ui.Line : level > 4 ? Ui.Warn : Ui.Ink });
                s.Children.Add(Ui.M(Ui.Sides(Ui.T(b.Key, 14, Ui.Ink, 600), Ui.T(b.Value.Key, 14, Ui.Ink)), 0, 4, 0, 4)); s.Children.Add(g);
            }
            s.Children.Add(Ui.M(Ui.Wrap(u.Note, 13, Ui.Dim), 0, 9, 0, 0));
            return new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 1, 0, 1), Padding = new Thickness(0, 12, 0, 12), Child = s };
        }

        public void Explain()
        {
            if (aside == null) return;
            Item i = D.Find(sel[PageId], PageId); bool hide, locked; string wait = Wait(i, out hide, out locked).Trim();
            if (hide) { i = D.Page(PageId).Items.Find(x => { bool h, l; Wait(x, out h, out l); return !h && (x.Kind != "head" || x.Sw); }); sel[PageId] = i.Id; wait = Wait(i, out hide, out locked).Trim(); Mark(); }
            aside.Children.Clear();
            Action<FrameworkElement> add = delegate(FrameworkElement e) { aside.Children.Add(Ui.M(e, 0, aside.Children.Count == 0 ? 0 : 13, 0, 0)); };
            TextBlock title = Ui.T(i.Label, 20, Ui.Ink, 600); title.TextWrapping = TextWrapping.Wrap; add(title);
            if (i.Id == "scale" || i.Id == "up")
            {
                int n = (int)D.Value("scale"); double f = !D.IsOn("up") || n < 0 ? 1 : 1 / Shrink[n]; var g = new Grid { Height = 112, Width = 268, Background = Ui.Field };
                g.Children.Add(new Border { Background = Ui.Led, CornerRadius = new CornerRadius(3), Width = 268 * f, Height = 112 * f, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom });
                add(g); add(Ui.Wrap("In colour: the render resolution. Grey: your screen.", 14, Ui.Dim));
            }
            Dictionary<string, object> pic = D.Picture(PageId, i); if (pic != null) add(Picture(pic));
            if (i.Id == "peak" || i.Id == "peakn" || i.Id == "gamen" || i.Id == "uin") add(Nits());
            add(Ui.Wrap(i.Id == "folder" && Eng.HasGame ? Eng.GameFolder : i.Tip, 16, Ui.Ink));
            Usage u = D.Use(PageId, i); if (u != null) add(Meters(u));
            string note = (wait + " " + i.Note).Trim(); if (note.Length > 0) add(Ui.Wrap(note, 14, Ui.Dim));
        }
    }
}
