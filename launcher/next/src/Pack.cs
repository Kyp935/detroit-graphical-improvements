// The launcher's data, beside the exe in mod\launcher-data.zip: options (rows.json), help (help.json), pictures (pic\*.jpg) and the DGI
// version (info.json). Kept out of the exe (Dec 19 2026) so an update can ship the same exe, which virus scanners already know.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace DbhLauncher
{
    class PackException : Exception { public PackException(string text) : base(text) { } }

    static class Pack
    {
        // The contract between exe and data: raised (here and in data\info.json) when the data needs anything an older exe does not have
        // (a new control, kind or action), or this exe needs something older data lacks. Equal = they fit.
        const int Format = 1;
        public class Preset { public string Words; public List<string[]> Ini = new List<string[]>(); public Dictionary<string, double> Shown = new Dictionary<string, double>(); }
        public static Dictionary<string, Preset> Presets;
        public static List<Dictionary<string, object>> Topics;
        static readonly string[] Kinds = { "head", "sw", "seg", "num", "big", "step", "btn", "pics", "dots" }, Actions = { "performance", "quality", "display", "borderless", "install", "fgoff", "report" };
        public static PackException Wrong(string what) { return new PackException("mod\\launcher-data.zip has a mistake: " + what + ".\n\nUnzip the whole DGI zip again. If that does not help, please report it."); }
        public static List<string[]> PresetIni(string name) { Preset p; return Presets.TryGetValue(name, out p) ? new List<string[]>(p.Ini) : new List<string[]>(); }
        static readonly object gate = new object();
        static ZipArchive zip;
        public static string Version = "";
        public static List<Dictionary<string, object>> Pages;

        public static void Load()
        {
            string file = Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mod"), "launcher-data.zip");
            if (!File.Exists(file)) throw new PackException("mod\\launcher-data.zip is missing.\n\nUnzip the whole DGI zip again and keep the launcher next to its “mod” folder.");
            try
            {
                zip = new ZipArchive(new MemoryStream(File.ReadAllBytes(file)), ZipArchiveMode.Read);   // in memory: an update can replace the file
                var info = (Dictionary<string, object>)Json("info.json");
                if (Convert.ToInt32(info["format"], CultureInfo.InvariantCulture) != Format)
                    throw new PackException("The launcher and its “mod” folder are from different DGI versions.\n\nUnzip the whole DGI zip again and replace both.");
                Version = (string)info["version"];
                Pages = new List<Dictionary<string, object>>();
                foreach (object p in (IEnumerable)Json("rows.json")) Pages.Add((Dictionary<string, object>)p);
                Topics = new List<Dictionary<string, object>>();
                foreach (object t in (IEnumerable)Json("topics.json")) Topics.Add((Dictionary<string, object>)t);
                Presets = new Dictionary<string, Preset>(StringComparer.OrdinalIgnoreCase);
                foreach (object o in (IEnumerable)Json("presets.json"))
                {
                    var d = (Dictionary<string, object>)o; var p = new Preset { Words = (string)d["words"] };
                    foreach (var kv in (Dictionary<string, object>)d["ini"]) p.Ini.Add(new[] { kv.Key, (string)kv.Value });
                    foreach (var kv in (Dictionary<string, object>)d["shown"]) p.Shown[kv.Key] = Convert.ToDouble(kv.Value, CultureInfo.InvariantCulture);
                    Presets.Add((string)d["name"], p);
                }
                Validate();
            }
            catch (PackException) { throw; }
            catch (Exception e) { throw new PackException("mod\\launcher-data.zip is damaged (" + e.Message + ").\n\nUnzip the whole DGI zip again."); }
        }

        // Everything the window takes for granted, checked before the engine starts and before anything is written.
        static void Validate()
        {
            var plain = new HashSet<string>(); var all = new HashSet<string>(); var inis = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var pages = new HashSet<string>();
            var rows = new List<KeyValuePair<string, Dictionary<string, object>>>();
            foreach (var p in Pages)
            {
                string page = (string)p["id"]; if (!pages.Add(page)) throw Wrong("two pages " + page);
                var here = new HashSet<string>();
                foreach (object o in (IEnumerable)p["rows"])
                {
                    var d = (Dictionary<string, object>)o; string id = (string)d["id"], at = page + "/" + id;
                    if (!here.Add(id)) throw Wrong("two rows " + at);
                    all.Add(id); if (!d.ContainsKey("levels")) plain.Add(id);
                    rows.Add(new KeyValuePair<string, Dictionary<string, object>>(at, d));
                }
            }
            foreach (var r in rows)
            {
                Dictionary<string, object> d = r.Value; string at = r.Key, kind = (string)d["kind"];
                if (Array.IndexOf(Kinds, kind) < 0 || string.IsNullOrEmpty((string)d["label"])) throw Wrong(at + " has an unknown kind or no name");
                if (d.ContainsKey("on")) foreach (object on in (IEnumerable)d["on"]) if (!all.Contains((string)on)) throw Wrong(at + " waits for " + on + ", which does not exist");
                if (d.ContainsKey("levels"))
                {
                    int n = 0;
                    foreach (object l in (IEnumerable)d["levels"]) { n++; foreach (string k in ((Dictionary<string, object>)l).Keys) if (!plain.Contains(k)) throw Wrong(at + " sets " + k + ", which is not a setting"); }
                    if (n != 3) throw Wrong(at + " needs three levels");
                }
                if (!d.ContainsKey("ini")) continue;
                string key = (string)d["ini"]; double def = Convert.ToDouble(d["def"], CultureInfo.InvariantCulture);
                bool good = key.Length > 0 && inis.Add(key) && !d.ContainsKey("ctl") && !d.ContainsKey("order") && d.ContainsKey("with");
                foreach (char c in key) if (!(c < 128 && char.IsLetterOrDigit(c))) good = false;
                if (kind == "num")
                {
                    double min = Convert.ToDouble(d["min"], CultureInfo.InvariantCulture), max = Convert.ToDouble(d["max"], CultureInfo.InvariantCulture), step = Convert.ToDouble(d["step"], CultureInfo.InvariantCulture), dec = d.ContainsKey("dec") ? Convert.ToDouble(d["dec"], CultureInfo.InvariantCulture) : 0;
                    good &= min < max && step > 0 && def >= min && def <= max && dec >= 0 && dec <= 4 && Math.Abs(min) < 1e6 && Math.Abs(max) < 1e6;
                }
                else if (kind == "seg" || kind == "sw")
                {
                    int n = 2; if (kind == "seg") { n = 0; foreach (object x in (IEnumerable)d["opts"]) n++; }
                    good &= n >= 2 && def >= 0 && def < n && def == Math.Floor(def);
                }
                else good = false;
                if (!good) throw Wrong("the setting " + at);
            }
            foreach (string n in PresetStore.BuiltInNames)
            {
                Preset p; if (!Presets.TryGetValue(n, out p) || p.Ini.Count == 0) throw Wrong("no preset " + n);
                foreach (string k in p.Shown.Keys) if (!plain.Contains(k)) throw Wrong("preset " + n + " sets " + k + ", which is not a setting");
            }
            if (Presets.Count != PresetStore.BuiltInNames.Length) throw Wrong("a preset this launcher does not know");
            foreach (var t in Topics)
            {
                if (string.IsNullOrEmpty((string)t["name"]) || string.IsNullOrEmpty((string)t["text"]) || t["words"] == null) throw Wrong("a troubleshooting entry without text");
                foreach (object o in (IEnumerable)t["btns"]) { var b = (object[])o; string a = (string)b[1]; if (string.IsNullOrEmpty((string)b[0]) || Array.IndexOf(Actions, a) < 0 && !(a.StartsWith("page:", StringComparison.Ordinal) && pages.Contains(a.Substring(5)))) throw Wrong("the button “" + a + "” in Troubleshooting"); }
            }
        }

        public static object Json(string name)
        {
            byte[] b = Bytes(name);
            if (b == null) throw new InvalidDataException(name + " is not in it");
            return new JavaScriptSerializer { MaxJsonLength = 50000000 }.DeserializeObject(new UTF8Encoding(false).GetString(b).TrimStart('\uFEFF'));
        }

        // A file of the pack, or null. Pages and the help thread both read.
        public static byte[] Bytes(string name)
        {
            lock (gate)
            {
                ZipArchiveEntry e = zip.GetEntry(name);
                if (e == null) return null;
                using (Stream s = e.Open()) { var m = new MemoryStream(); s.CopyTo(m); return m.ToArray(); }
            }
        }
    }

    // Settings that only the data knows: a row with "ini" (the name in ReShade.ini) instead of "ctl" (a control of the engine).
    //   {"id":"x","kind":"seg|num|sw","ini":"RtPocX","def":0,"with":"chkRt", "opts":[...] or "min":1,"max":8,"step":1,"dec":0, ...}
    // "preset":0 = not part of presets (like frame generation and HDR): saved, but no preset changes it.
    // "with" = a control of the engine in the same group (it decides when the group is greyed).
    partial class MainForm
    {
        class Extra { public string Key; public Control C; public double Def; public bool InPresets; }
        public int Loads;   // how often the settings were read from the files (Undo is only good within one)
        readonly List<Extra> extras = new List<Extra>();

        static double Num(Dictionary<string, object> d, string k, double none) { object v; return d.TryGetValue(k, out v) ? Convert.ToDouble(v, CultureInfo.InvariantCulture) : none; }

        internal void AddExtras()
        {
            bool was = loading; loading = true;
            var taken = new HashSet<string>(new[] { "RayTracing", "ModEffects", "RenderDebugMode", "RenderDebugDashboard" }, StringComparer.OrdinalIgnoreCase);
            foreach (string[] p in CollectSettingsOwn()) taken.Add(p[0]);
            foreach (string[] p in CollectDisplayOwn()) taken.Add(p[0]);
            Block last = currentBlock;
            foreach (var page in Pack.Pages)
                foreach (object o in (IEnumerable)page["rows"])
                {
                    var d = (Dictionary<string, object>)o;
                    if (!d.ContainsKey("ini")) continue;
                    string key = (string)d["ini"], label = (string)d["label"], kind = (string)d["kind"];
                    if (taken.Contains(key)) throw Pack.Wrong("the setting " + key + " is one of the launcher's own");
                    Control with = Ctl((string)d["with"]);
                    currentBlock = with == null ? null : BlockOf(with);
                    if (currentBlock == null) throw Pack.Wrong("the setting " + key + " does not fit this launcher");
                    var x = new Extra { Key = key, Def = Num(d, "def", 0), InPresets = Num(d, "preset", 1) != 0 };
                    if (kind == "num") x.C = AddNumRow(label, (decimal)Num(d, "min", 0), (decimal)Num(d, "max", 100), (decimal)Num(d, "step", 1), (int)Num(d, "dec", 0), "", false, null);
                    else if (kind == "sw") x.C = AddComboRow(label, new[] { "Off", "On" }, "", false, null);
                    else
                    {
                        var names = new List<string>(); foreach (object n in (IEnumerable)d["opts"]) names.Add((string)n);
                        x.C = AddComboRow(label, names.ToArray(), "", false, null);
                    }
                    Write(x.C, x.Def);
                    NumBox box = x.C as NumBox; Choice ch = x.C as Choice;
                    if (box != null) lastRow.Default = box.Value; else lastRow.Default = ch.SelectedIndex;
                    extras.Add(x);
                }
            currentBlock = last; loading = was;
        }

        // ---- the engine's own steps, then the data's settings (make-engine.ps1 gives the engine's the name ...Own)
        List<string[]> CollectSettings()
        {
            List<string[]> v = CollectSettingsOwn();
            AddValues(v, true); return v;
        }

        List<string[]> CollectDisplay()   // saved too, but outside the presets
        {
            List<string[]> v = CollectDisplayOwn();
            AddValues(v, false); return v;
        }

        void AddValues(List<string[]> v, bool inPresets)
        {
            foreach (Extra x in extras)
                if (x.InPresets == inPresets) v.Add(new[] { x.Key, x.C is NumBox ? NumText((NumBox)x.C) : ((Choice)x.C).SelectedIndex.ToString(CultureInfo.InvariantCulture) });
        }

        // The Default preset resets everything, then puts back what no preset may change.
        double[] OutsidePresets() { var v = new double[extras.Count]; for (int i = 0; i < v.Length; i++) v[i] = Read(extras[i].C); return v; }
        void PutBack(double[] v) { for (int i = 0; i < v.Length; i++) if (!extras[i].InPresets) Write(extras[i].C, v[i]); }

        void LoadDisplay()
        {
            Loads++; LoadDisplayOwn();
            foreach (Extra x in extras)
            {
                string def = x.Def.ToString(CultureInfo.InvariantCulture), text = Ini.Get(ReShadeIni, Section, x.Key, def);
                if (x.C is NumBox) SetNum((NumBox)x.C, text, (decimal)x.Def); else
                {
                    // a value that is none of the choices is the default, never just the first choice
                    double n; bool ok = double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out n) && n >= 0 && n < ((Choice)x.C).Count && n == Math.Floor(n);
                    ((Choice)x.C).SelectedIndex = (int)(ok ? n : x.Def);
                }
            }
        }

        void ResetControlsToDefaults()
        {
            ResetControlsToDefaultsOwn();
            foreach (Extra x in extras) Write(x.C, x.Def);
        }

        // "Copy diagnostics" lists every setting the launcher saves, also those its own list forgot.
        string[] WithExtras(string[] keys)
        {
            var l = new List<string>(keys); var have = new HashSet<string>(keys, StringComparer.OrdinalIgnoreCase);
            foreach (string[] p in CollectSettings()) if (have.Add(p[0])) l.Add(p[0]);
            foreach (string[] p in CollectDisplay()) if (have.Add(p[0])) l.Add(p[0]);
            return l.ToArray();
        }
    }
}
