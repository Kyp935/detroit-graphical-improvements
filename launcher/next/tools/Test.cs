// Checks of the new launcher without opening a window. Run it in a folder of its own with a copy of the game's settings:
//   next-test.exe pics <out folder> <page[:setting][:all]> ...    a picture of each page
//   next-test.exe icon <file.ico>                                 the launcher's icon
//   next-test.exe check [general | page,page]                      every setting, preset, Undo and search
// It refuses to run on the real game folder.
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace DbhLauncher
{
    static class NextTest
    {
        static int bad, good;
        static void Ok(bool c, string what) { if (c) good++; else { bad++; Console.WriteLine("FAIL " + what); } }

        static void Settle() { Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { })); }

        static void Picture(Shell w, string file, int width, int height)
        {
            var root = (FrameworkElement)w.Content;
            root.Measure(new Size(width, height)); root.Arrange(new Rect(0, 0, width, height)); root.UpdateLayout(); Settle(); root.UpdateLayout();
            var b = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32); b.Render(root);
            var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (FileStream f = File.Create(file)) e.Save(f);
        }

        static void SaveIcon(string file)
        {
            int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 }; var png = new List<byte[]>();
            foreach (int s in sizes) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(Ui.MarkBitmap(s))); var m = new MemoryStream(); e.Save(m); png.Add(m.ToArray()); }
            using (var w = new BinaryWriter(File.Create(file)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length); int at = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++) { w.Write((byte)(sizes[i] % 256)); w.Write((byte)(sizes[i] % 256)); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(png[i].Length); w.Write(at); at += png[i].Length; }
                foreach (byte[] p in png) w.Write(p);
            }
        }

        [STAThread]
        static int Main(string[] a)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            if (a.Length > 1 && a[0] == "icon") { Ui.Set(1, 0); SaveIcon(a[1]); return 0; }
            new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            if (a.Length > 0 && a[0] == "pack") { try { Pack.Load(); var e0 = new MainForm(); e0.AddExtras(); new Data(e0); Console.WriteLine("loaded " + Pack.Version); return 0; } catch (PackException e) { Console.WriteLine(e.Message.Replace('\n', ' ')); return 3; } }
            Pack.Load();
            var asked = new List<string>(); AskBox.TestAnswer = delegate(string t, string yes) { asked.Add(t); return true; };
            var eng = new MainForm(); eng.StartHidden();
            if (eng.HasGame && !File.Exists(Path.Combine(eng.GameFolder, "this-is-a-test-copy.txt"))) { Console.WriteLine("Refused: " + eng.GameFolder + " is not a test copy."); return 2; }
            var w = new Shell(eng); w.FontFamily = Ui.Font;
            if (a.Length > 2 && a[0] == "pics")
            {
                for (int i = 2; i < a.Length; i++)
                {
                    string[] p = a[i].Split(':'); w.SetAll(Array.IndexOf(p, "all") > 0);
                    foreach (string o in p) { if (o.StartsWith("surf")) w.Look(int.Parse(o.Substring(4)), Ui.AccentIndex); if (o.StartsWith("acc")) w.Look(Ui.Surface, int.Parse(o.Substring(3))); if (o.StartsWith("set-")) { string[] kv = o.Substring(4).Split('='); w.Set(w.D.Find(kv[0]), double.Parse(kv[1])); } }
                    if (p.Length > 1 && w.D.Find(p[1]) != null && p[1] != "all") w.sel[p[0]] = p[1];
                    w.Go(p[0]); int h = 760; foreach (string o in p) if (o.StartsWith("h")) int.TryParse(o.Substring(1), out h); if (h < 300) h = 760;
                    Picture(w, Path.Combine(a[1], a[i].Replace(':', '-').Replace('=', '_') + ".png"), 1180, h);
                }
                return 0;
            }
            Check(w, eng, asked, a.Length > 1 ? a[1] : "");
            Console.WriteLine(good + " checks passed, " + bad + " failed");
            return bad == 0 ? 0 : 1;
        }

        static void Check(Shell w, MainForm eng, List<string> asked, string pages)
        {
            Data d = w.D; bool hide, locked; bool values = pages != "general";   // "general", or page names: parts can run side by side, each in its own folder
            if (!values || pages == "") {
            // 1. the choices on screen fit the engine's controls, and every row has an explanation
            foreach (SetPage p in d.Pages)
                foreach (Item i in p.Items)
                {
                    Ok(i.Tip.Length > 0, p.Id + " " + i.Id + " has no explanation");
                    var ch = i.C as Choice; var nb = i.C as NumBox;
                    if (ch != null && i.Id != "gres") { int n = i.IsSwitch ? 2 : d.Names(i).Length; Ok(n == (i.Order == null ? ch.Count : i.Order.Length), p.Id + " " + i.Id + ": " + n + " choices here, " + ch.Count + " in the engine"); }
                    if (i.C != null && double.IsNaN(eng.DefaultOf(i.C))) Ok(double.IsNaN(w.BaseOf(i)), i.Id + " has no default but offers a reset");
                    if (i.Kind == "num") Ok(nb != null, i.Id + " is not a number in the engine");
                    if (ch != null && !i.IsSwitch && i.Id != "gres") Console.WriteLine("  " + i.Id + ": " + string.Join(" / ", d.Names(i)) + "  =  " + string.Join(" / ", ch.Names));
                }
            // 2. the built-in presets say the same as the engine's
            foreach (string n in Pack.Presets.Keys)
            {
                w.UsePreset(n, null, null); Ok(eng.Matching() == n, "preset " + n + " not in use after applying: " + eng.Matching());
                foreach (SetPage p in d.Pages) foreach (Item i in p.Items) if (Pack.Presets[n].Shown.ContainsKey(i.Id)) Ok(d.Value(i) == w.BaseOf(i), n + " " + i.Id + ": " + d.Value(i) + ", expected " + w.BaseOf(i));
            }
            }
            if (values) {
            // 3. every value of every setting: set it, read it back from the files in a second engine, undo it. The help panel must draw.
            string ini = Path.Combine(eng.GameFolder, "ReShade.ini");
            w.SetAll(true); foreach (string s in new[] { "up", "refl", "gi", "ao", "fg", "limit", "contact" }) w.Set(d.Find(s), 1);
            // an ini from an older version gets the settings it lacks at the first save, with their defaults, and nothing else changes
            var had = new HashSet<string>(File.ReadAllLines(ini)); w.Set(d.Find("up"), 0); w.Set(d.Find("up"), 1);
            foreach (string l in File.ReadAllLines(ini)) if (!had.Contains(l)) Ok(l == "RtPocPerformance=0" || l == "RtPocSssrFill=0" || l == "RtPocShadowRays=1" || l == "RtPocAoRays=1" || l.StartsWith("DgiTest"), "the first save wrote " + l);
            foreach (SetPage p in d.Pages)
            {
                if (pages != "" && pages != "extra" && Array.IndexOf(pages.Split(','), p.Id) < 0) continue;
                w.Go(p.Id);
                foreach (Item i in p.Items)
                {
                    if (pages == "extra" && !i.Key.StartsWith("ini:")) continue;
                    if (i.C == null || p.Id == "app" && (i.Id == "modon" || i.Id == "patch" || i.Id == "epic")) continue;
                    double old = d.Value(i); var vals = new List<double>(); var nb = i.C as NumBox;
                    if (nb != null) { vals.Add((double)nb.Minimum); vals.Add((double)nb.Maximum); vals.Add((double)(nb.Minimum + nb.Step)); } else for (int k = 0; k < (i.IsSwitch ? 2 : d.Names(i).Length); k++) vals.Add(k);
                    foreach (double v in vals)
                    {
                        if (v == d.Value(i)) continue; string was = File.ReadAllText(ini) + Games(eng);
                        w.sel[p.Id] = i.Id; w.Set(i, v); Ok(d.Value(i) == v, i.Id + " did not take " + v); Ok(File.ReadAllText(ini) + Games(eng) != was, i.Id + "=" + v + " was not saved"); w.Explain();
                        w.Undo(); Ok(d.Value(i) == old, i.Id + " Undo: " + d.Value(i) + " instead of " + old); Ok(File.ReadAllText(ini) + Games(eng) == was, i.Id + " Undo left other values in the files");
                    }
                }
            }
            }
            if (pages == "extra")
            { string file = Path.Combine(eng.GameFolder, "ReShade.ini");
                // settings that only the data knows: defaults, the file, presets, reset, greying, diagnostics
                foreach (string[] t in new[] { new[] { "xseg", "1", "DgiTestSeg", "2" }, new[] { "xnum", "0.5", "DgiTestNum", "1.5" }, new[] { "xsw", "0", "DgiTestSw", "1" } })
                {
                    Item i = d.Find(t[0]); var inv = System.Globalization.CultureInfo.InvariantCulture; double def = double.Parse(t[1], inv), other = double.Parse(t[3], inv);
                    Ok(d.Value(i) == def && w.BaseOf(i) == def && eng.DefaultOf(i.C) == def, t[0] + " starts at its default");
                    w.Set(i, other); Ok(Array.IndexOf(File.ReadAllLines(file), t[2] + "=" + t[3]) >= 0, t[2] + " is in ReShade.ini");
                    var two = new MainForm(); two.StartHidden(); Ok(MainForm.Read(two.Ctl("ini:" + t[2])) == other, t[2] + " is read back"); two.Dispose();
                    Ok(eng.Matching() != "Default", t[0] + " changed: not the Default preset"); w.UsePreset("Default", null, null); Ok(d.Value(i) == def && eng.Matching() == "Default", t[0] + " back with the Default preset");
                    w.Set(i, other); eng.SavePresetAs("Extra"); w.UsePreset("Default", null, null); w.UsePreset("Extra", null, null); Ok(d.Value(i) == other, t[0] + " in an own preset"); eng.RemovePreset("Extra"); w.UsePreset("Default", null, null);
                }
                // outside the presets: saved, but neither Default nor an own preset changes or holds it
                Item op = d.Find("xopt"); w.Set(op, 1); Ok(Array.IndexOf(File.ReadAllLines(file), "DgiTestOpt=1") >= 0, "xopt is saved"); Ok(eng.Matching() == "Default", "xopt does not count for presets: " + eng.Matching());
                w.UsePreset("Default", null, null); Ok(d.Value(op) == 1, "xopt stays with the Default preset"); Ok(!eng.Now().ContainsKey("DgiTestOpt"), "xopt is not in own presets");
                // a value in ReShade.ini that is none of the choices is the default
                foreach (string[] t in new[] { new[] { "99", "1" }, new[] { "-1", "1" }, new[] { "1.6", "1" }, new[] { "abc", "1" }, new[] { "1,5", "1" }, new[] { "2.0", "2" }, new[] { "NaN", "1" }, new[] { "0", "0" } })
                {
                    string[] lines = File.ReadAllLines(file); for (int k = 0; k < lines.Length; k++) if (lines[k].StartsWith("DgiTestSeg=")) lines[k] = "DgiTestSeg=" + t[0];
                    string keep = File.ReadAllText(file); File.WriteAllLines(file, lines); var two = new MainForm(); two.StartHidden(); Ok(MainForm.Read(two.Ctl("ini:DgiTestSeg")).ToString() == t[1], "DgiTestSeg=" + t[0] + " reads " + MainForm.Read(two.Ctl("ini:DgiTestSeg"))); two.Dispose(); File.WriteAllText(file, keep);
                }
                // Uncap FPS is not part of the Default preset
                w.Set(d.Find("uncap"), 1); w.UsePreset("Max", null, null); w.UsePreset("Default", null, null); Ok(d.Value("uncap") == 1 && eng.Matching() == "Default", "Uncap FPS stays with the Default preset");
                // Undo never reaches another game folder
                string a1 = eng.GameFolder, b1 = Path.Combine(Path.GetDirectoryName(a1), "game2"); Directory.CreateDirectory(b1); foreach (string n in Directory.GetFiles(a1)) File.Copy(n, Path.Combine(b1, Path.GetFileName(n)), true);
                w.Set(d.Find("xseg"), 0); Ok(w.CanUndo, "Undo is offered after a change");
                var go = typeof(MainForm).GetMethod("SetGameFolder", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); go.Invoke(eng, new object[] { b1 }); w.Refresh();
                Ok(!w.CanUndo, "no Undo after choosing another game folder"); string f2 = File.ReadAllText(Path.Combine(b1, "ReShade.ini")); w.Undo(); Ok(File.ReadAllText(Path.Combine(b1, "ReShade.ini")) == f2, "Undo wrote into the other game folder"); go.Invoke(eng, new object[] { a1 });
                bool h2, l2; w.Set(d.Find("rt"), 0); Ok(w.Wait(d.Find("xseg"), out h2, out l2) != "", "waits for ray tracing"); w.Set(d.Find("rt"), 1); Ok(w.Wait(d.Find("xseg"), out h2, out l2) == "", "free with ray tracing on");
            }
            if (values && pages != "") return;
            // 4. quality levels, waiting and locked settings
            string g = eng.GameFolder; eng.Uninstall(); Ok(!eng.ModInstalled && eng.State().NeedsSetup, "uninstall leaves mod files: " + eng.State().Title);
            foreach (string n in Directory.GetFiles(g)) if (n.EndsWith(".addon64") || n.EndsWith(".dgi-bak") || n.EndsWith("_orig.exe")) Ok(false, "left behind: " + n);
            w.Set(d.Find("rt"), 1); eng.Install(); Ok(eng.ModInstalled && eng.State().CanPlay, "install: " + eng.State().Title);
            Ok(new FileInfo(Path.Combine(g, "renodx-detroitbecomehuman-effects.addon64")).Length == new FileInfo(Path.Combine(eng.AppDir, @"mod\rt\renodx-detroitbecomehuman-effects.addon64")).Length, "ray tracing on installs the ray-tracing add-on");
            Console.WriteLine("  after install: " + eng.State().Title + ", " + eng.State().Sub);
            for (int k = 0; k < 3; k++) { w.Set(d.Find("qrq"), k); Ok(d.Value("qrq") == k, "reflections quality " + k); }
            foreach (string[] q in new[] { new[] { "qsq", "qsn", "qs" }, new[] { "qaq", "qan", "qa" } })
            {
                w.Set(d.Find("rt"), 1); w.Set(d.Find(q[2]), 1); Ok(w.BaseOf(d.Find(q[0])) == 0, q[0] + " default is Low");
                for (int k = 0; k < 3; k++) { w.Set(d.Find(q[0]), k); Ok(d.Value(q[0]) == k && d.Value(q[1]) == 1 << k, q[0] + " " + k + " = " + (1 << k) + " rays"); }
                w.Set(d.Find(q[1]), 3); Ok(d.Value(q[0]) == 3, q[0] + " with 3 rays reads Custom"); w.Set(d.Find(q[0]), 0);
            }
            w.Set(d.Find("rt"), 1); w.SetAll(true); Ok(w.BaseOf(d.Find("qmode")) == 0, "ray tracing mode default is Quality");
            w.Set(d.Find("qmode"), 1); Ok(w.Wait(d.Find("qsh"), out hide, out locked).StartsWith("Off in Performance"), "every shiny surface waits in Performance");
            Ok(w.Wait(d.Find("qfill"), out hide, out locked) == "" && w.BaseOf(d.Find("qfill")) == 0, "other shiny surfaces is free in Performance, Cubemaps by default");
            w.Set(d.Find("qmode"), 0); Ok(w.Wait(d.Find("qsh"), out hide, out locked) == "", "every shiny surface is free in Quality");
            w.Set(d.Find("qsh"), 1); Ok(w.Wait(d.Find("qfill"), out hide, out locked).StartsWith("Used in Performance"), "other shiny surfaces waits in Quality");
            w.Set(d.Find("qsh"), 0); Ok(w.Wait(d.Find("qfill"), out hide, out locked) == "", "other shiny surfaces is free with all shiny surfaces off"); w.Set(d.Find("qsh"), 1);
            w.Set(d.Find("qn"), 7); Ok(d.Value("qrq") == 3, "a mix reads Custom");
            w.Wait(d.Find("rays"), out hide, out locked); Ok(locked, "SSSR is locked while ray tracing does reflections");
            w.Set(d.Find("rt"), 0); w.Wait(d.Find("rays"), out hide, out locked); Ok(!locked, "SSSR is free again with ray tracing off");
            w.Set(d.Find("refl"), 0); Ok(w.Wait(d.Find("rays"), out hide, out locked).StartsWith("Used when"), "rays wait for SSSR");
            // 5. own presets
            eng.SavePresetAs("Test one"); Ok(eng.OwnPresets().Contains("Test one"), "own preset saved"); w.UsePreset("Max", null, null); w.UsePreset("Test one", null, null); Ok(eng.Matching() == "Test one", "own preset applied");
            w.UsePreset("Default", null, null); Ok(eng.Matching() == "Default", "Default in use: " + eng.Matching()); eng.RemovePreset("Test one"); Ok(!eng.OwnPresets().Contains("Test one"), "own preset deleted");
            // 6. every page, in every look; search
            for (int s = 0; s < 4; s++) for (int c = 0; c < 8; c += 3) { w.Look(s, c); foreach (string[] n in Shell.Nav) if (n[0] != "github") w.Go(n[0]); w.Go("app"); w.Show("setup"); }
            w.Go("home");
            foreach (string q in new[] { "blurry", "fps", "flicker", "hdr", "ghost", "crash", "dlss", "gi", "ssao", "sssr", "frame generation", "uncap", "preset", "update", "dark" }) Ok(w.Find(q).Count > 0, "search finds nothing for " + q);
            Console.WriteLine("  asked: " + string.Join(" | ", new List<string>(new HashSet<string>(asked)).ToArray()));
        }

        static string Games(MainForm e) { string s = ""; foreach (string n in new[] { "GraphicOptions.JSON", "WindowInfo.JSON" }) { string p = Path.Combine(e.GameFolder, n); if (File.Exists(p)) s += File.ReadAllText(p); } return s; }
    }
}
