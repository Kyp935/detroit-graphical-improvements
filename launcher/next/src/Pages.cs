// Home, first-start setup, presets, troubleshooting and search results.
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using WF = System.Windows.Forms;

namespace DbhLauncher
{
    partial class Shell
    {
        string pick;
        int topic = 0;
        bool reshadeDone, naming;

        // ---- Home
        static readonly string[] PresetOrder = { "Performance", "Balanced", "Quality", "Max" };
        string PresetWords(string n)
        {
            if (n == Eng.Suggested) return "Suggested for your PC";
            switch (n)
            {
                case "Performance": return "Highest frame rate";
                case "Balanced": return "Good picture, good fps";
                case "Quality": return "Sharper, costs more";
                case "Max": return "For high-end GPUs";
                default: return "DGI’s effects off";
            }
        }

        // A dark skyline washed in the accent colour behind the name, then three scenes cut at a slant.
        FrameworkElement Hero()
        {
            const double H = 168, lean = 47;
            Color gc = Ui.C(Ui.AccentDark[Ui.AccentIndex]); Brush glow = Ui.B(gc);
            var c = new Canvas { Height = H, ClipToBounds = true, Background = Ui.B("#0a0c0e") };
            var sky = new Rectangle { Height = H, Fill = new ImageBrush(Ui.Pic("hmroof")) { Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Center } };
            var shade = new Rectangle { Height = H, Fill = Ui.B(Color.FromArgb(150, 6, 10, 14)) };
            var wash = new Rectangle { Height = H, Fill = new LinearGradientBrush(Color.FromArgb(125, gc.R, gc.G, gc.B), Color.FromArgb(25, gc.R, gc.G, gc.B), 10) };
            c.Children.Add(sky); c.Children.Add(shade); c.Children.Add(wash);
            string[] pics = { "hmeden", "hmplaza", "hmsnow" }; double[] fx = { .60, .32, .62 }, fy = { .30, .45, .75 };
            var parts = new List<Path>(); var lines = new List<Line>();
            foreach (string p in pics) { var q = new Path(); parts.Add(q); c.Children.Add(q); }
            for (int i = 0; i < 6; i++)
            {
                var l = new Line { Stroke = i < 3 ? glow : Ui.B("#eef9ff"), StrokeThickness = i < 3 ? 7 : 2, Opacity = i < 3 ? .7 : 1 };
                if (i < 3) l.Effect = new BlurEffect { Radius = 8 };
                lines.Add(l); c.Children.Add(l);
            }
            TextBlock dgi = Ui.T("DGI", 66, Brushes.White, 700); dgi.LineHeight = 57; dgi.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            dgi.Effect = new DropShadowEffect { Color = gc, BlurRadius = 16, ShadowDepth = 0, Opacity = 1 };
            TextBlock full = Ui.T("Detroit\nGraphical\nImprovements", 18, Ui.B("#eef1f2")); full.LineHeight = 22;
            var side = new Border { BorderBrush = glow, BorderThickness = new Thickness(2, 0, 0, 0), Padding = new Thickness(14, 0, 0, 0), Margin = new Thickness(14, 0, 0, 0), Child = full, VerticalAlignment = VerticalAlignment.Center };
            StackPanel words = Ui.Stack(false, Ui.T("Detroit: Become Human", 13, glow), Ui.M(Ui.Stack(true, Ui.Mid(dgi), side), 0, 10, 0, 6), Ui.T("With DGI " + Version, 14, Ui.B("#eef1f2")));
            Canvas.SetLeft(words, 28); Canvas.SetTop(words, 22); c.Children.Add(words);
            c.SizeChanged += delegate
            {
                double w = c.ActualWidth; sky.Width = shade.Width = wash.Width = w * .6;
                for (int i = 0; i < 3; i++)
                {
                    double x = w * (.42 + i * .2), r = i == 2 ? w : x + w * .2 + lean;
                    parts[i].Data = new PathGeometry(new[] { new PathFigure(new Point(x + lean, 0), new PathSegment[] { new PolyLineSegment(new[] { new Point(r, 0), new Point(i == 2 ? r : r - lean, H), new Point(x, H) }, false) }, true) });
                    BitmapSource b = Ui.Pic(pics[i]); double s = Math.Max((r - x) / b.Width, H / b.Height), vw = (r - x) / s, vh = H / s;
                    parts[i].Fill = new ImageBrush(b) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect((b.Width - vw) * fx[i], (b.Height - vh) * fy[i], vw, vh), Stretch = Stretch.Fill };
                    foreach (Line l in new[] { lines[i], lines[i + 3] }) { l.X1 = x + lean; l.Y1 = 0; l.X2 = x; l.Y2 = H; }
                }
            };
            AutomationProperties.SetName(c, "Three scenes from the game, captured with DGI");
            return c;
        }

        void BuildHome()
        {
            var up = new List<Action>();
            var sum = new Grid(); sum.ColumnDefinitions.Add(new ColumnDefinition()); sum.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) }); sum.ColumnDefinitions.Add(new ColumnDefinition());
            string[][] items = { new[] { "speed", "Upscaling" }, new[] { "refl", "Reflections" }, new[] { "light", "Global Illumination" }, new[] { "ao", "Ambient Occlusion" }, new[] { "rt", "Ray Tracing" }, new[] { "dof", "Depth of Field & Blur" }, new[] { "hdr", "HDR" }, new[] { "gfx", "Game Graphics" }, new[] { "uw", "Ultrawide" }, new[] { "fg", "Frame Generation" } };
            for (int i = 0; i < items.Length; i++)
            {
                string id = items[i][0]; if (i % 2 == 0) sum.RowDefinitions.Add(new RowDefinition());
                TextBlock now = Ui.T("", 16, Ui.Ink, 600);
                var b = new Btn(null, delegate { if (id == "fg") { sel["speed"] = "fg"; jump = "fg"; Go("speed"); } else Go(id); }) { Height = 32, HorizontalContentAlignment = HorizontalAlignment.Stretch, BorderThickness = new Thickness(0, 1, 0, 0), BorderBrush = Ui.Line, Round = new CornerRadius(0), Over = Ui.Hl };
                b.Content = Ui.Sides(Ui.T(items[i][1], 16, null), now); AutomationProperties.SetName(b, items[i][1]);
                Grid.SetColumn(b, i % 2 * 2); Grid.SetRow(b, i / 2); sum.Children.Add(b);
                up.Add(delegate { now.Text = id != "fg" ? NavNow(id) : !D.IsOn("fg") ? "Off" : D.Value("fgm") == 1 ? Says("mult") : "2x"; now.Foreground = now.Text == "Off" ? Ui.Dim : Ui.Ink; });
            }
            var pr = new UniformGrid { Rows = 1 };
            foreach (string n in PresetOrder)
            {
                string name = n; TextBlock t = Plain(n, 17); t.FontWeight = FontWeight.FromOpenTypeWeight(600);
                Btn b = Btn.Seg(null, delegate { UsePreset(name, null, null); }); b.Content = Ui.Stack(false, t, Plain(PresetWords(n), 14));
                b.Height = 60; b.Padding = new Thickness(14, 0, 6, 0); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(1, 0, 1, 0); AutomationProperties.SetName(b, n + ": " + PresetWords(n));
                pr.Children.Add(b); up.Add(delegate { b.Chosen = Eng.Matching() == name; });
            }
            var scale = new Grid(); scale.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); scale.ColumnDefinitions.Add(new ColumnDefinition()); scale.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var line = new Border { Height = 1, Background = Ui.Line, Margin = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(line, 1);
            TextBlock better = Ui.T("Better image", 14, Ui.Dim); Grid.SetColumn(better, 2);
            scale.Children.Add(Ui.T("More fps", 14, Ui.Dim)); scale.Children.Add(line); scale.Children.Add(better);
            var quick = new UniformGrid { Rows = 1 };
            foreach (string[] q in new[] { new[] { "refl", "Reflections" }, new[] { "gi", "Global\nIllumination" }, new[] { "ao", "Ambient\nOcclusion" }, new[] { "rt", "Ray Tracing" }, new[] { "fg", "Frame\nGeneration" } })
            {
                Item it = D.Find(q[0]); string name = q[1].Replace("\n", " ");
                Action flip = delegate { Do("Saved: " + name + (D.Value(it) != 0 ? " off." : " on."), delegate { MainForm.Write(it.C, D.Value(it) != 0 ? 0 : 1); }); };
                var sw = new Switch(name, flip);
                TextBlock words = Ui.T(q[1], 15, Ui.Ink); words.LineHeight = 18;
                StackPanel row = Ui.Stack(true, Ui.Mid(sw), Ui.Mid(Ui.M(words, 10, 0, 0, 0))); row.Height = 44; words.Cursor = Cursors.Hand;
                words.MouseLeftButtonUp += delegate { if (sw.IsEnabled) flip(); };
                quick.Children.Add(row);
                up.Add(delegate { string grey = AskBox.Reword(Eng.GreyReason(it.C)); sw.On = D.Value(it) != 0; sw.IsEnabled = grey.Length == 0; row.Opacity = sw.IsEnabled ? 1 : .5; row.ToolTip = sw.IsEnabled ? null : grey; });
            }
            StackPanel panel = Ui.Stack(false, Ui.M(Ui.T("Your settings", 18, Ui.Ink, 600), 0, 0, 0, 8), sum,
                Ui.M(Ui.Sides(Ui.T("Choose a preset", 18, Ui.Ink, 600), Ui.T("Change single settings on their pages", 14, Ui.Dim)), 0, 18, 0, 8), Ui.Box(pr, Ui.Field, 6, new Thickness(3, 4, 3, 4)), Ui.M(scale, 0, 6, 0, 0), Ui.M(quick, 0, 16, 0, 0));
            var dock = new DockPanel(); FrameworkElement hero = Hero(); DockPanel.SetDock(hero, Dock.Top); dock.Children.Add(hero); dock.Children.Add(Ui.Scroll(Ui.M(panel, 28, 18, 28, 12)));
            content.Child = dock;
            pageRefresh = delegate { foreach (Action a in up) a(); };
        }

        // ---- first start
        int SetupStep() { return !Eng.HasGame ? 0 : !Eng.HasReShade && !reshadeDone ? 1 : !Eng.ModInstalled && !Eng.ModOff ? 2 : 3; }
        string Card()
        {
            string g = Regex.Replace(Eng.GpuName, "(NVIDIA GeForce|NVIDIA|AMD Radeon|\\(TM\\)|\\(R\\))\\s*", "").Trim();
            return (g.Length > 0 ? g : "graphics card") + (Eng.GpuGb > 0 ? " (" + Math.Round(Eng.GpuGb) + " GB)" : "");
        }

        void BuildSetup()
        {
            var list = new StackPanel(); int built = -1;
            Action make = delegate
            {
                int step = SetupStep(); if (built == step) return; built = step; list.Children.Clear();
                list.Children.Add(Ui.T("Set up DGI", 34, Ui.Ink, 300)); list.Children.Add(Ui.M(Ui.T("Needed once, in four steps.", 16, Ui.Dim), 0, 4, 0, 14));
                string[] names = { "Find the game", "Install ReShade", "Install the mod files", "Choose a preset" };
                string[] shorts = { Eng.HasGame ? "Found in " + Eng.GameFolder : "The launcher could not find the game by itself.", "DGI runs as ReShade add-ons.", "Copies the add-ons into the game folder and patches the exe.",
                    Eng.Suggested.Length > 0 ? "Suggested for your " + Card() + ": " + Eng.Suggested + "." : "From highest frame rate to best image." };
                string[][] lines = { new[] { "Choose the folder with DetroitBecomeHuman.exe" }, new[] { "Download the version with full add-on support", "In its installer, select DetroitBecomeHuman.exe", "Choose Vulkan as the rendering API" },
                    new[] { "The original exe is backed up", "Uninstall mod restores everything" }, new[] { "Every setting can be changed later" } };
                for (int i = 0; i < 4; i++)
                {
                    bool open = i == step; Brush ink = i > step ? Ui.Dim : Ui.Ink;
                    TextBlock mark = Ui.T(i < step ? "✓" : (i + 1).ToString(), 15, ink, 600); mark.HorizontalAlignment = HorizontalAlignment.Center;
                    var badge = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(2), BorderBrush = i > step ? Ui.Line : Ui.Led, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 16, 0), Child = Ui.Mid(mark) };
                    StackPanel body = Ui.Stack(false, Ui.M(Ui.T(names[i], 18, ink, 600), 0, 3, 0, 3), Ui.Wrap(shorts[i], 15, Ui.Dim));
                    if (open)
                    {
                        foreach (string t in lines[i]) body.Children.Add(Ui.M(Ui.Wrap("•  " + t, 16, Ui.Ink), 2, 6, 0, 0));
                        var bt = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
                        Action<Btn> add = delegate(Btn b) { b.Height = 44; bt.Children.Add(Ui.M(b, 0, 0, 8, 8)); };
                        if (i == 0) add(Btn.Main("Choose the folder", delegate { Eng.Browse(); Refresh(); }));
                        if (i == 1) { add(Btn.Main("Open reshade.me", delegate { Browser("https://reshade.me"); })); add(Btn.Box("I have installed it", delegate { reshadeDone = true; Refresh(); })); }
                        if (i == 2) add(Btn.Main("Install", delegate { Eng.Install(); Refresh(); }));
                        if (i == 3)
                        {
                            foreach (string n in PresetOrder) { string p = n; Action go = delegate { FinishSetup(p); }; add(n == Eng.Suggested ? Btn.Main(n, go) : Btn.Box(n, go)); }
                            add(Btn.Box("Keep my settings", delegate { FinishSetup(null); }));
                        }
                        body.Children.Add(bt);
                    }
                    var g = new DockPanel(); DockPanel.SetDock(badge, Dock.Left); g.Children.Add(badge); g.Children.Add(body);
                    list.Children.Add(Ui.M(Ui.Box(g, open ? Ui.Field : Brushes.Transparent, 6, new Thickness(18, 14, 18, 14)), 0, 0, 0, 12));
                }
                if (step < 3) { Btn skip = Btn.Seg("Skip setup", delegate { Go("home"); }); skip.HorizontalAlignment = HorizontalAlignment.Left; list.Children.Add(skip); }
            };
            var gr = new Grid(); gr.ColumnDefinitions.Add(new ColumnDefinition()); gr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(400) });
            var pic = new Border { Background = new ImageBrush(Ui.Pic("hmeden")) { Stretch = Stretch.UniformToFill } }; Grid.SetColumn(pic, 1);
            gr.Children.Add(Ui.Scroll(Ui.M(list, 36, 28, 36, 28))); gr.Children.Add(pic); content.Child = gr;
            pageRefresh = make;
        }

        void FinishSetup(string preset)
        {
            Keep("Welcomed", "1");
            if (preset != null) UsePreset(preset, null, null);
            Go("home"); Tell("First time only: start the game, quit at the main menu, then start it again.");
        }

        // ---- presets
        static string V(Dictionary<string, string> d, string k) { string v; return d.TryGetValue(k, out v) ? v : ""; }
        static string At(string list, string index) { string[] l = list.Split('|'); int i = Int(index, 0); return i >= 0 && i < l.Length ? l[i] : index; }
        static List<string[]> Summary(Dictionary<string, string> d, bool full)
        {
            const string q = "Low|Medium|High|Ultra"; var l = new List<string[]>(); int rays = Int(V(d, "SSSRRays"), 1) + 1;
            l.Add(new[] { "Upscaling", V(d, "DLSSMode") == "0" ? "Off" : At("Game’s own scale|Native (100%)|Quality (67%)|Balanced (59%)|Performance (50%)|Ultra Performance (33%)", V(d, "ResolutionScalePreset")) });
            l.Add(new[] { "Global illumination", V(d, "SSGIEnabled") != "1" ? "Off" : At(q, V(d, "SSGIQuality")) + (V(d, "SSGIResolution") == "1" ? ", half resolution" : "") + At("|, GT-VBGI|, CORTAO", V(d, "SSGIMethod")) });
            l.Add(new[] { "Reflections", V(d, "SSSREnabled") != "1" ? "Off" : rays + (rays == 1 ? " ray" : " rays") + ", " + V(d, "SSSRIterations") + " steps" + (V(d, "SSSRCache") == "1" ? ", cache" : "") });
            l.Add(new[] { "Ambient occlusion", V(d, "AOSource") == "0" ? "Off" : At(q, V(d, "AOQuality")) + ", " + At("|XeGTAO|CORTAO|GT-VBAO", V(d, "AOSource")) });
            if (full)
            {
                l.Add(new[] { "Bounce intensity", V(d, "SSGIIntensity") + "%" }); l.Add(new[] { "Sharpening", V(d, "DLAASharpening") == "0" ? "Off" : V(d, "DLAASharpening") });
                l.Add(new[] { "Depth of field", At("|Clean|Cinematic", V(d, "DepthOfFieldMode")) });
            }
            return l;
        }

        bool IsPreset(string n, List<string> own) { return Array.IndexOf(PresetOrder, n) >= 0 || n == "Default" || own.Contains(n); }
        void Again() { Show("presets"); }

        void BuildPresets()
        {
            List<string> own = Eng.OwnPresets(); string now = Eng.Matching(), start = now.Length > 0 ? now : lastPreset;
            if (pick == null || !IsPreset(pick, own)) pick = IsPreset(start, own) ? start : Eng.Suggested.Length > 0 ? Eng.Suggested : "Balanced";
            string p1 = pick; bool mine1 = own.Contains(p1);
            StackPanel left = Ui.Stack(false, Ui.H1("Presets"), Ui.M(Ui.Wrap("Now: " + PresetLine(""), 16, Ui.Dim), 0, 3, 0, 10));
            var names = new List<string>(PresetOrder); names.Add("Default"); names.AddRange(own);
            foreach (string n in names)
            {
                string name = n; bool mine = own.Contains(n);
                if (n == PresetOrder[0] || own.Count > 0 && n == own[0]) left.Children.Add(Ui.M(Ui.T(mine ? "Your presets" : "Built-in", 14, Ui.Dim), 0, 10, 0, 6));
                Btn b = Btn.Seg(null, delegate { pick = name; naming = false; Again(); });
                b.Height = 52; b.Padding = new Thickness(12, 0, 12, 0); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Margin = new Thickness(0, 0, 0, 2); b.Chosen = n == pick;
                TextBlock t = Ui.T(n, 16, Ui.Ink, 600); t.TextTrimming = TextTrimming.CharacterEllipsis;
                b.Content = Ui.Sides(Ui.Stack(false, t, Plain(mine ? "Saved by you" : PresetWords(n), 13)), Ui.T(n == now ? "In use" : now.Length == 0 && n == lastPreset ? "Changed" : "", 13, Ui.Led));
                AutomationProperties.SetName(b, n); left.Children.Add(b);
            }
            var bt = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
            bt.Children.Add(Ui.M(Btn.Box("Save current settings", delegate { naming = true; Again(); }), 0, 0, 8, 8));
            bt.Children.Add(Ui.M(Btn.Box("Import", delegate
            {
                Eng.Import(); foreach (string n in Eng.OwnPresets()) if (!own.Contains(n)) { pick = n; undo = null; said = "Imported: " + n + ". Apply it to use it."; }
                Again();
            }), 0, 0, 8, 8));
            Btn ex = Btn.Box("Export", Eng.Export); ex.ToolTip = "Saves your current settings as a file you can share"; bt.Children.Add(Ui.M(ex, 0, 0, 0, 8)); left.Children.Add(bt);
            if (naming) left.Children.Add(NameBox(own));

            var act = new WrapPanel();
            Btn use = Btn.Main(now == p1 ? "In use" : "Apply", delegate { UsePreset(p1, null, null); Again(); }); use.IsEnabled = now != p1 && Eng.HasGame; act.Children.Add(Ui.M(use, 0, 0, 8, 8));
            if (mine1)
            {
                Btn u = Btn.Box("Update with current settings", delegate { Eng.ReplacePreset(p1); if (Eng.Matching() == p1) { SetLastPreset(p1); said = "Saved: " + p1 + " updated."; undo = null; } Again(); });
                u.Height = 44; u.IsEnabled = now != p1 && Eng.HasGame; act.Children.Add(Ui.M(u, 0, 0, 8, 8));
                Btn x = Btn.Box("Delete", delegate { Eng.RemovePreset(p1); if (!Eng.OwnPresets().Contains(p1)) { pick = null; if (lastPreset == p1) SetLastPreset(""); said = "Deleted: " + p1 + "."; undo = null; } Again(); });
                x.Height = 44; x.RestInk = x.OverInk = Ui.Bad; act.Children.Add(Ui.M(x, 0, 0, 8, 8));
            }
            List<string[]> was = Summary(Eng.Now(), mine1), will = Summary(Eng.With(p1), mine1); int diff = 0;
            for (int i = 0; i < was.Count; i++) if (was[i][1] != will[i][1]) diff++;
            var tb = new Grid { Margin = new Thickness(0, 16, 0, 0) }; for (int i = 0; i < 3; i++) tb.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(i == 0 ? 1 : 1.2, GridUnitType.Star) });
            Action<int, string, Brush, bool, bool> cell = delegate(int col, string t, Brush ink, bool head, bool bold)
            {
                TextBlock x = Ui.T(t, head ? 14 : 15, ink, bold ? 600 : 400); x.TextWrapping = TextWrapping.Wrap;
                var b = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(0, head ? 0 : 1, 0, 0), Padding = new Thickness(0, head ? 0 : 11, 10, head ? 8 : 11), Child = x };
                Grid.SetColumn(b, col); Grid.SetRow(b, tb.RowDefinitions.Count - 1); tb.Children.Add(b);
            };
            tb.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            cell(0, diff > 0 ? "Changes " + diff + (diff == 1 ? " setting" : " settings") : now == p1 ? "Changes nothing" : "Changes only fine-tuning", Ui.Dim, true, false); cell(1, "Now", Ui.Dim, true, false); cell(2, "With this preset", Ui.Dim, true, false);
            for (int i = 0; i < was.Count; i++)
            {
                bool ch = was[i][1] != will[i][1]; tb.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                cell(0, was[i][0], Ui.Ink, false, false); cell(1, was[i][1], Ui.Dim, false, false); cell(2, will[i][1], ch ? Ui.Led : Ui.Ink, false, ch);
            }
            string note = p1 == "Default" ? "Default puts every setting on the Upscaling, Reflections, Global Illumination and Ambient Occlusion pages, and depth of field, back to its default."
                : mine1 ? "Your own presets store every setting on the Upscaling, Reflections, Global Illumination and Ambient Occlusion pages, and depth of field."
                : "Built-in presets only set the quality of upscaling, GI, reflections and AO, and leave your fine-tuning alone.";
            string what = p1 == Eng.Suggested ? "Suggested for your " + Card() + "." : mine1 ? "Saved by you." : PresetWords(p1) + ".";
            StackPanel right = Ui.Stack(false, Ui.T(p1, 22, Ui.Ink, 600), Ui.M(Ui.Wrap(what, 16, Ui.Dim), 0, 4, 0, 16), act, tb,
                Ui.M(Ui.Wrap(note + " HDR, ultrawide, ray tracing, motion blur, frame generation, the frame limit and the launcher’s settings are never part of a preset.", 14, Ui.Dim), 0, 18, 0, 0));
            var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) }); g.ColumnDefinitions.Add(new ColumnDefinition());
            var r2 = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(1, 0, 0, 0), Child = Ui.Scroll(Ui.M(right, 28, 24, 28, 24)) }; Grid.SetColumn(r2, 1);
            g.Children.Add(Ui.Scroll(Ui.M(left, 28, 20, 16, 20))); g.Children.Add(r2); content.Child = g;
            // Undo, or a change in the game's own window, changes what is in use: draw the page again.
            string seen = now + "|" + lastPreset + "|" + string.Join(",", own.ToArray());
            pageRefresh = delegate
            {
                if (naming || seen == null || seen == Eng.Matching() + "|" + lastPreset + "|" + string.Join(",", Eng.OwnPresets().ToArray())) return;
                seen = null; Dispatcher.BeginInvoke(new Action(delegate { if (PageId == "presets" && !Finding) Again(); }));
            };
        }

        FrameworkElement NameBox(List<string> own)
        {
            int i = 1; while (own.Contains("My preset " + i)) i++;
            TextBox box = Ui.Input(16); box.Height = 38; box.MaxLength = 40; box.Text = "My preset " + i; AutomationProperties.SetName(box, "Name of the new preset");
            TextBlock why = Ui.Wrap("", 14, Ui.Warn);
            Action save = delegate
            {
                string n = box.Text.Trim(), bad = MainForm.CheckPresetName(n);
                if (bad != null) { why.Text = bad; return; }
                string old = own.Find(o => string.Equals(o, n, StringComparison.OrdinalIgnoreCase));
                if (old != null) { if (!AskBox.Question("A preset named “" + old + "” already exists. Replace it with the current settings?", "Replace")) return; n = old; }
                Eng.SavePresetAs(n); naming = false; pick = n; SetLastPreset(n); undo = null; said = "Saved: " + n + "."; Again();
            };
            Btn ok = Btn.Main("Save", save); ok.Height = 38;
            box.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; save(); } };
            box.Loaded += delegate { box.Focus(); box.SelectAll(); };
            return Ui.Stack(false, Ui.M(Ui.T("Name of the new preset", 14, Ui.Dim), 0, 6, 0, 4), box, Ui.M(Ui.Stack(true, Ui.M(ok, 0, 0, 8, 0), Btn.Box("Cancel", delegate { naming = false; Again(); })), 0, 8, 0, 6), why);
        }

        // ---- troubleshooting
        class Topic { public string Name, Words, Text; public string[] Btns; public Action[] Go; }
        Topic[] topics;
        Topic[] Topics()
        {
            if (topics != null) return topics;
            return topics = new[] {
                new Topic { Name = "Low frame rate", Words = "slow fps lag stutter performance runs slowly", Text = "Ray tracing costs the most, then global illumination and reflections. Try the Performance preset with ray tracing off.",
                    Btns = new[] { "Use Performance, RT off" }, Go = new Action[] { delegate { UsePreset("Performance", "Saved: Performance preset, ray tracing off.", delegate { MainForm.Write(D.Find("rt").C, 0); }); } } },
                new Topic { Name = "Blurry picture", Words = "blur soft unsharp", Text = "The render scale is low. Use a higher quality preset, or add some sharpening.",
                    Btns = new[] { "Use the Quality preset", "Open the upscaling settings" }, Go = new Action[] { delegate { UsePreset("Quality", null, null); }, delegate { sel["speed"] = "scale"; Go("speed"); } } },
                new Topic { Name = "Washed-out or overexposed colours", Words = "hdr pale bright grey", Text = "Something else may be converting the picture to HDR as well. Turn off Auto HDR in Windows and RTX HDR in the NVIDIA app.",
                    Btns = new[] { "Open Windows display settings" }, Go = new Action[] { delegate { Browser("ms-settings:display"); } } },
                new Topic { Name = "HDR does not turn on", Words = "sdr window borderless fullscreen", Text = "Windowed mode is SDR only. HDR and frame generation need full screen or borderless.",
                    Btns = new[] { "Switch to borderless" }, Go = new Action[] { delegate { Set(D.Find("gdisp"), 1); } } },
                new Topic { Name = "No visible change in the game", Words = "nothing happens not working missing", Text = "After the first install, start the game once, quit at the main menu and start it again. If the game was updated since, reinstall the mod files.",
                    Btns = new[] { "Reinstall mod files" }, Go = new Action[] { delegate { Eng.Install(); Refresh(); } } },
                new Topic { Name = "Ghosting in motion", Words = "ghost trail smear", Text = "Frame generation works best from about 60 fps rendered; below that, turn it off. NVIDIA Smooth Motion must be off too.",
                    Btns = new[] { "Turn frame generation off" }, Go = new Action[] { delegate { Set(D.Find("fg"), 0); } } },
                new Topic { Name = "Crashes", Words = "crash freeze close", Text = "Make a bug report: one zip on your desktop with ReShade.log, your settings and recent crash files. Attach it on Nexus, GitHub or Discord.",
                    Btns = new[] { "Make bug report" }, Go = new Action[] { delegate { Eng.BugReport(); } } } };
        }

        void BuildHelp()
        {
            StackPanel s = Ui.Stack(false, Ui.H1("Troubleshooting"), Ui.M(Ui.T("Common problems and their fixes.", 16, Ui.Dim), 0, 4, 0, 16));
            Topic[] ts = Topics();
            for (int i = 0; i < ts.Length; i++)
            {
                int n = i; Topic t = ts[i]; bool open = topic == i;
                TextBlock h = Plain(t.Name, 17); if (open) h.FontWeight = FontWeight.FromOpenTypeWeight(600);
                var b = new Btn(null, delegate { topic = topic == n ? -1 : n; Show("help"); }) { Content = h, Padding = new Thickness(18, 13, 18, 13), HorizontalContentAlignment = HorizontalAlignment.Stretch, Over = open ? null : Ui.Hover, Round = new CornerRadius(6) };
                AutomationProperties.SetName(b, t.Name); AutomationProperties.SetItemStatus(b, open ? "Open" : "Closed");
                StackPanel box = Ui.Stack(false, b);
                if (open)
                {
                    TextBlock x = Ui.Wrap(t.Text, 16, Ui.Ink); x.MaxWidth = 640; x.HorizontalAlignment = HorizontalAlignment.Left;
                    var bt = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
                    for (int k = 0; k < t.Btns.Length; k++) { Btn f = Btn.Box(t.Btns[k], t.Go[k]); f.Height = 44; f.Rest = Ui.Raise; bt.Children.Add(Ui.M(f, 0, 0, 8, 0)); }
                    box.Children.Add(Ui.M(Ui.Stack(false, x, bt), 18, 0, 18, 16));
                }
                s.Children.Add(Ui.M(Ui.Box(box, Ui.Card, 6, new Thickness(0)), 0, 0, 0, 6));
            }
            s.Children.Add(Ui.M(Ui.T("Tools", 18, Ui.Ink, 600), 0, 18, 0, 10));
            var tools = new WrapPanel(); var up = new List<Action>();
            Action<string, Action, Func<bool>> add = delegate(string n, Action go, Func<bool> can)
            {
                Btn b = Btn.Box(n, delegate { go(); Refresh(); }); if (n == "Uninstall mod") b.RestInk = b.OverInk = Ui.Bad;
                tools.Children.Add(Ui.M(b, 0, 0, 8, 8)); up.Add(delegate { b.IsEnabled = can(); });
            };
            Func<bool> game = delegate { return Eng.HasGame; };
            add("Open game folder", delegate { Eng.Open(Eng.GameFolder); }, game); add("Reinstall mod files", Eng.Install, delegate { return Eng.HasGame && Eng.HasModSource; });
            add("Copy diagnostics", Eng.Diagnostics, game); add("Open ReShade.log", delegate { Eng.Open(System.IO.Path.Combine(Eng.GameFolder, "ReShade.log")); }, game);
            add("Patch the exe", Eng.Patch, game); add("Restore original exe", Eng.RestoreGame, delegate { return Eng.CanRestoreExe; });
            add("Add desktop shortcut", Eng.Shortcut, delegate { return true; }); add("Uninstall mod", Eng.Uninstall, game);
            s.Children.Add(tools); content.Child = Ui.Scroll(Ui.M(s, 28, 22, 28, 22));
            pageRefresh = delegate { foreach (Action a in up) a(); };
        }

        // ---- search: name, explanation and common words for the problem
        static bool Hit(string text, string[] words)
        {
            string[] has = Regex.Split(text.ToLowerInvariant(), "[^a-z0-9]+");
            foreach (string w in words) if (!Array.Exists(has, x => w.Length < 3 ? x == w : x.StartsWith(w, StringComparison.Ordinal))) return false;
            return true;
        }

        public List<KeyValuePair<string[], Action>> Find(string q)
        {
            string[] words = q.ToLowerInvariant().Split(new[] { ' ', '-', '/' }, StringSplitOptions.RemoveEmptyEntries);
            var all = new List<KeyValuePair<string[], Action>>();
            Action<string, string, string, Action> add = delegate(string n, string where, string text, Action go) { if (Hit(n + " " + text, words)) all.Add(new KeyValuePair<string[], Action>(new[] { n, where }, go)); };
            add("Presets", "More", "save import export share performance balanced quality max default", delegate { Go("presets"); });
            add("DGI on GitHub", "Opens in your browser", "page website link new version update download", OpenGitHub);
            Topic[] ts = Topics(); for (int i = 0; i < ts.Length; i++) { int n = i; add(ts[i].Name, "Troubleshooting", ts[i].Words + " " + ts[i].Text, delegate { topic = n; Go("help"); }); }
            foreach (SetPage p in D.Pages)
                foreach (Item i in p.Items)
                {
                    if (i.Kind == "head" && !i.Sw) continue;
                    Item it = i; add(i.Label, p.Name, p.Name + " " + i.Words + " " + i.Tip, delegate { if (it.Adv && !showAll) SetAll(true); sel[it.Page.Id] = jump = it.Id; Go(it.Page.Id); });
                }
            List<KeyValuePair<string[], Action>> first = all.FindAll(x => Hit(x.Key[0], words)); first.AddRange(all.FindAll(x => !Hit(x.Key[0], words)));
            return first;
        }

        void BuildFound()
        {
            List<KeyValuePair<string[], Action>> found = Find(query);
            TextBlock h = Ui.H1((found.Count > 0 ? "Results for “" : "Nothing found for “") + query.Trim() + "”"); h.TextTrimming = TextTrimming.CharacterEllipsis;
            StackPanel s = Ui.Stack(false, Ui.M(h, 0, 0, 0, 14));
            if (found.Count == 0) s.Children.Add(Ui.T("Try blurry, fps, SSR or HDR.", 16, Ui.Dim));
            foreach (var f in found)
            {
                var b = new Btn(null, f.Value) { Content = Ui.Stack(false, Ui.T(f.Key[0], 16, Ui.Ink, 600), Ui.T(f.Key[1], 14, Ui.Dim)), Rest = Ui.Card, Over = Ui.CardHover, Padding = new Thickness(18, 11, 18, 11), HorizontalContentAlignment = HorizontalAlignment.Stretch, Round = new CornerRadius(6), Margin = new Thickness(0, 0, 0, 6) };
                AutomationProperties.SetName(b, f.Key[0] + ", " + f.Key[1]); s.Children.Add(b);
            }
            content.Child = Ui.Scroll(Ui.M(s, 28, 22, 28, 22));
        }
    }
}
