// The settings (data\rows.json) and the help panel's pictures and usage bars (data\help.json), both from mod\launcher-data.zip (Pack.cs).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using WF = System.Windows.Forms;

namespace DbhLauncher
{
    class Item
    {
        public string Id, Kind, Label, Tip, Note = "", Words = "", Unit = "", Gate = "", Why = "", Hint = "", BtnText = "", Key = "";
        public bool Sw, Adv, Zero;
        public int Dec;
        public string[] Opts = new string[0], On = new string[0];
        public string[][] Big;
        public int[] Order;
        public List<Dictionary<string, double>> Levels;
        public double Base = 1;   // the default level: 1 = Medium
        public SetPage Page;
        public WF.Control C;         // the engine's control
        public bool IsSwitch { get { return Kind == "sw" || Sw; } }
        public string Name { get { return Label.Replace(" (experimental)", ""); } }
    }

    class SetPage { public string Id, Name, Line; public List<Item> Items = new List<Item>(); }

    class Usage { public string Title, Note; public List<KeyValuePair<string, KeyValuePair<string, int>>> Bars = new List<KeyValuePair<string, KeyValuePair<string, int>>>(); }

    class Data
    {
        public readonly List<SetPage> Pages = new List<SetPage>();
        readonly MainForm eng;
        Dictionary<string, object> help;
        readonly ManualResetEvent helpReady = new ManualResetEvent(false);

        static string Str(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : ""; }
        static string[] Strs(object v) { var l = new List<string>(); if (v != null) foreach (object o in (IEnumerable)v) l.Add(Convert.ToString(o, CultureInfo.InvariantCulture)); return l.ToArray(); }
        static object Get(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) ? v : null; }

        public Data(MainForm engine)
        {
            eng = engine;
            foreach (var pd in Pack.Pages)
            {
                var p = new SetPage { Id = Str(pd, "id"), Name = Str(pd, "name"), Line = Str(pd, "line") };
                foreach (object ro in (IEnumerable)pd["rows"])
                {
                    var d = (Dictionary<string, object>)ro;
                    var it = new Item { Page = p, Id = Str(d, "id"), Kind = Str(d, "kind"), Label = Str(d, "label"), Tip = Str(d, "tip"), Note = Str(d, "note"), Words = Str(d, "kw"), Unit = Str(d, "unit"), Gate = Str(d, "gate"), Why = Str(d, "why"),
                        Hint = Str(d, "hint"), BtnText = Str(d, "btn"), Key = Str(d, "ctl"), Sw = Str(d, "sw") == "1", Adv = Str(d, "adv") == "1", Zero = Str(d, "zero") == "1", Opts = Strs(Get(d, "opts")), On = Strs(Get(d, "on")) };
                    if (Str(d, "dec") != "") it.Dec = int.Parse(Str(d, "dec"));
                    if (Get(d, "big") != null) { var l = new List<string[]>(); foreach (object o in (IEnumerable)d["big"]) l.Add(Strs(o)); it.Big = l.ToArray(); }
                    if (Get(d, "order") != null) { var l = new List<int>(); foreach (object o in (IEnumerable)d["order"]) l.Add(Convert.ToInt32(o)); it.Order = l.ToArray(); }
                    if (Get(d, "levels") != null)
                    {
                        it.Levels = new List<Dictionary<string, double>>(); if (d.ContainsKey("base")) it.Base = Convert.ToDouble(d["base"], CultureInfo.InvariantCulture);
                        foreach (object o in (IEnumerable)d["levels"]) { var l = new Dictionary<string, double>(); foreach (var kv in (Dictionary<string, object>)o) l[kv.Key] = Convert.ToDouble(kv.Value, CultureInfo.InvariantCulture); it.Levels.Add(l); }
                    }
                    if (d.ContainsKey("ini")) it.Key = "ini:" + Str(d, "ini");
                    if (it.Key != "") { it.C = eng.Ctl(it.Key); if (it.C == null || (it.Kind == "seg" || it.Kind == "big") && !(it.C is Choice) || it.Kind == "num" && !(it.C is NumBox) || it.Kind == "sw" && !(it.C is WF.CheckBox || it.C is Choice)) throw Pack.Wrong(p.Id + "/" + it.Id + " does not fit this launcher"); }
                    p.Items.Add(it);
                }
                Pages.Add(p);
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    help = (Dictionary<string, object>)Pack.Json("help.json");
                }
                catch (Exception) { help = null; }
                helpReady.Set();
            });
        }

        public SetPage Page(string id) { foreach (SetPage p in Pages) if (p.Id == id) return p; return null; }
        public Item Find(string id, string page)
        {
            SetPage own = page == null ? null : Page(page);
            if (own != null) foreach (Item i in own.Items) if (i.Id == id) return i;
            foreach (SetPage p in Pages) foreach (Item i in p.Items) if (i.Id == id) return i;
            return null;
        }
        public Item Find(string id) { return Find(id, null); }

        // ---- values as the window shows them: a switch is 0 or 1, a choice its number on screen (-1: none of them)
        public double Value(Item i)
        {
            if (i.Levels != null)
            {
                for (int n = 0; n < i.Levels.Count; n++)
                {
                    bool all = true;
                    foreach (var kv in i.Levels[n]) if (Value(Find(kv.Key)) != kv.Value) all = false;
                    if (all) return n;
                }
                return 3;
            }
            return i.C == null ? 0 : ToShown(i, MainForm.Read(i.C));
        }
        public double Value(string id) { return Value(Find(id)); }
        public bool IsOn(string id) { return Value(id) != 0; }
        public static double ToShown(Item i, double engineValue) { return i.Order == null || double.IsNaN(engineValue) ? engineValue : Array.IndexOf(i.Order, (int)engineValue); }
        public static double ToEngine(Item i, double shown) { return i.Order == null ? shown : shown >= 0 && shown < i.Order.Length ? i.Order[(int)shown] : 0; }

        public string[] Names(Item i)
        {
            if (i.Id == "gres") { string[] n = ((Choice)i.C).Names; return n == null || n.Length == 0 ? new[] { "" } : n; }
            if (i.Levels != null) return Value(i) == 3 ? new[] { "Low", "Medium", "High", "Custom" } : new[] { "Low", "Medium", "High" };
            if (i.Big != null) { var l = new List<string>(); foreach (string[] b in i.Big) l.Add(b[0]); return l.ToArray(); }
            return i.Opts;
        }

        public string Say(Item i, double v)
        {
            if (i.IsSwitch) return v != 0 ? "on" : "off";
            NumBox n = i.C as NumBox;
            if (n != null) return v == 0 && !i.Zero ? "Off" : v.ToString("F" + i.Dec, CultureInfo.InvariantCulture) + i.Unit;
            string[] names = Names(i);
            return v >= 0 && v < names.Length ? names[(int)v] : i.Id == "scale" ? "the game’s own scale" : "";
        }

        // ---- help
        int Index(string page, Item i, string kind)
        {
            helpReady.WaitOne(5000);
            if (help == null) return -1;
            object e;
            if (!((Dictionary<string, object>)help["rows"]).TryGetValue(page + "/" + i.Id, out e)) return -1;
            var d = Get((Dictionary<string, object>)e, kind) as Dictionary<string, object>;
            if (d == null) return -1;
            object[] by = (object[])d["by"], at = (object[])d["at"], list = (object[])d["list"];
            int idx = 0, step = 1;
            for (int k = 0; k < by.Length; k++)
            {
                Item o = Find((string)by[k], page);
                double v = o == null ? 1 : Value(o), best = double.MaxValue; int pick = 0;
                object[] grid = (object[])at[k];
                for (int j = 0; j < grid.Length; j++) { double dist = Math.Abs(Convert.ToDouble(grid[j], CultureInfo.InvariantCulture) - v); if (dist < best) { best = dist; pick = j; } }
                idx += pick * step; step *= grid.Length;
            }
            return Convert.ToInt32(list[idx]);
        }

        public Dictionary<string, object> Picture(string page, Item i)
        {
            int n = Index(page, i, "pic");
            return n < 0 ? null : (Dictionary<string, object>)((object[])help["pic"])[n];
        }

        public Usage Use(string page, Item i)
        {
            int n = Index(page, i, "use");
            if (n < 0) return null;
            var d = (Dictionary<string, object>)((object[])help["use"])[n];
            var u = new Usage { Title = Str(d, "title"), Note = Str(d, "note") };
            foreach (object o in (object[])d["m"]) { var a = (object[])o; u.Bars.Add(new KeyValuePair<string, KeyValuePair<string, int>>((string)a[0], new KeyValuePair<string, int>(Convert.ToString(a[1]), Convert.ToInt32(a[2])))); }
            return u;
        }
    }
}
