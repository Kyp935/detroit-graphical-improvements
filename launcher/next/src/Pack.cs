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
        const int Format = 1;   // raised when this code can no longer read older data, or older code the new data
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
            }
            catch (PackException) { throw; }
            catch (Exception e) { throw new PackException("mod\\launcher-data.zip is damaged (" + e.Message + ").\n\nUnzip the whole DGI zip again."); }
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
    // "with" = a control of the engine in the same group (it decides when the group is greyed).
    partial class MainForm
    {
        class Extra { public string Key; public Control C; public double Def; }
        readonly List<Extra> extras = new List<Extra>();

        static double Num(Dictionary<string, object> d, string k, double none) { object v; return d.TryGetValue(k, out v) ? Convert.ToDouble(v, CultureInfo.InvariantCulture) : none; }

        void AddExtras()
        {
            bool was = loading; loading = true;
            Block last = currentBlock;
            foreach (var page in Pack.Pages)
                foreach (object o in (IEnumerable)page["rows"])
                {
                    var d = (Dictionary<string, object>)o;
                    if (!d.ContainsKey("ini")) continue;
                    string key = (string)d["ini"], label = (string)d["label"], kind = (string)d["kind"];
                    foreach (char c in key) if (!(c < 128 && char.IsLetterOrDigit(c))) throw new PackException("mod\\launcher-data.zip has a setting with a wrong name: " + key);
                    Control with = Ctl((string)d["with"]);
                    currentBlock = with == null ? null : BlockOf(with);
                    if (currentBlock == null) throw new PackException("mod\\launcher-data.zip does not fit this launcher: " + key);
                    var x = new Extra { Key = key, Def = Num(d, "def", 0) };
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
            foreach (Extra x in extras)
                v.Add(new[] { x.Key, x.C is NumBox ? NumText((NumBox)x.C) : ((Choice)x.C).SelectedIndex.ToString(CultureInfo.InvariantCulture) });
            return v;
        }

        void LoadDisplay()
        {
            LoadDisplayOwn();
            foreach (Extra x in extras)
            {
                string def = x.Def.ToString(CultureInfo.InvariantCulture), text = Ini.Get(ReShadeIni, Section, x.Key, def);
                if (x.C is NumBox) SetNum((NumBox)x.C, text, (decimal)x.Def); else SelectIndex((Choice)x.C, ToInt(text, (int)x.Def));
            }
        }

        void ResetControlsToDefaults()
        {
            ResetControlsToDefaultsOwn();
            foreach (Extra x in extras) Write(x.C, x.Def);
        }

        // "Copy diagnostics" lists them too.
        string[] WithExtras(string[] keys)
        {
            var l = new List<string>(keys); foreach (Extra x in extras) l.Add(x.Key); return l.ToArray();
        }
    }
}
