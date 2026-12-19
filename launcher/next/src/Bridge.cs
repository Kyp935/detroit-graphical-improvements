// What the new window may ask of the engine (the old launcher's hidden MainForm): find a control, read and set it,
// know when a setting applies, take a snapshot for Undo, and read the state for the bar at the bottom.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace DbhLauncher
{
    enum Tone { Ready, Info, Attention, Problem }

    class Status
    {
        public Tone Tone;
        public string Title = "", Sub = "", Fix = "";
        public Action FixGo;
        public bool CanPlay = true, Running, NeedsSetup;
    }

    partial class MainForm
    {
        // Yes/no questions of the engine open in the new window.
        void Ask(string text, string yes, Action onYes)
        {
            if (AskBox.Question(text, yes)) onYes();
        }

        List<string[]> defaultSettings;
        public string GpuName = "";
        public double GpuGb;

        // The form is never shown; its handle is made so timers and BeginInvoke work, then it starts as if shown.
        public void StartHidden()
        {
            AddExtras();
            defaultSettings = CollectSettings();   // the controls still hold the defaults captured while building
            IntPtr h = Handle;
            Initialise();
            string name;
            GpuGb = GetGpuMemory(out name) / (1024.0 * 1024.0 * 1024.0);
            GpuName = name ?? "";
        }

        // "chkGi" is a field; "Game graphics/VSync" is the row with that name on that page.
        public Control Ctl(string key)
        {
            if (key.StartsWith("ini:", StringComparison.Ordinal)) { foreach (Extra x in extras) if (x.Key == key.Substring(4)) return x.C; return null; }
            int slash = key.IndexOf('/');
            if (slash < 0)
            {
                FieldInfo f = typeof(MainForm).GetField(key, BindingFlags.Instance | BindingFlags.NonPublic);
                return f == null ? null : f.GetValue(this) as Control;
            }
            string page = key.Substring(0, slash), label = key.Substring(slash + 1);
            foreach (Row r in rows)
                if (r.Block != null && r.Block.Page.Name == page && r.Caption != null && r.Caption.Text == label) return r.Input;
            return null;
        }

        public Row RowOf(Control c)
        {
            foreach (Row r in rows) if (r.Input == c) return r;
            return null;
        }

        public Block BlockOf(Control c)
        {
            foreach (Page p in pages)
                foreach (Block b in p.Blocks)
                    if (b.Switch == c) return b;
            Row r = RowOf(c);
            return r == null ? null : r.Block;
        }

        public static double Read(Control c)
        {
            Choice ch = c as Choice;
            if (ch != null) return ch.SelectedIndex;
            NumBox n = c as NumBox;
            if (n != null) return (double)n.Value;
            CheckBox k = c as CheckBox;
            return k != null && k.Checked ? 1 : 0;
        }

        public static void Write(Control c, double v)
        {
            Choice ch = c as Choice;
            if (ch != null) { if (v >= 0 && v < ch.Count) ch.SelectedIndex = (int)v; return; }
            NumBox n = c as NumBox;
            if (n != null) { n.Value = (decimal)v; return; }
            CheckBox k = c as CheckBox;
            if (k != null) k.Checked = v != 0;
        }

        // The default, or NaN for a setting without one (the game's own options and the launcher's).
        public double DefaultOf(Control c)
        {
            Row r = RowOf(c);
            if (r != null && r.Default != null)
                return r.Default is bool ? ((bool)r.Default ? 1 : 0) : Convert.ToDouble(r.Default, CultureInfo.InvariantCulture);
            Block b = BlockOf(c);
            if (b != null && b.Switch == c && b.HasSwitchDefault) return b.SwitchDefault ? 1 : 0;
            return double.NaN;
        }

        public bool AppliesNow(Control c)
        {
            Row r = RowOf(c);
            return r == null || r.Applies == null || r.Applies();
        }

        // Why a setting has no effect now because another feature does its job ("" = it works).
        public string GreyReason(Control c)
        {
            Row r = RowOf(c);
            if (r != null && r.KeepWhenGreyed) return "";
            Block b = BlockOf(c);
            return b == null || b.GreyedBy == null ? "" : b.GreyedBy() ?? "";
        }

        // The old launcher's yellow notices for one page (they say why something will not run).
        public List<string> Notices(string pageName)
        {
            var list = new List<string>();
            foreach (Row r in rows)
            {
                if (r.Block.Page.Name != pageName || r.Input != null || r.Applies == null) continue;
                if (!r.Applies()) continue;
                foreach (Control c in r.Panel.Controls)
                    if (c is Label && (string)c.Tag == "warn" && c.Text.Length > 0 && !list.Contains(c.Text)) list.Add(AskBox.Reword(c.Text));
            }
            return list;
        }

        // ---- Undo: every control that is a setting
        List<Control> Settings()
        {
            var l = new List<Control>();
            foreach (Page p in pages)
            {
                if (p.Name == "Game" || p.Name == "Presets" || p.Name == "Search") continue;
                foreach (Block b in p.Blocks) if (b.Switch != null) l.Add(b.Switch);
            }
            foreach (Row r in rows)
                if (r.Input != null && r.Block.Page.Name != "Game" && r.Block.Page.Name != "Presets") l.Add(r.Input);
            return l;
        }

        public Dictionary<Control, double> Snapshot()
        {
            var d = new Dictionary<Control, double>();
            foreach (Control c in Settings()) if (c is Choice || c is NumBox || c is CheckBox) d[c] = Read(c);
            return d;
        }

        // Sets many controls at once and saves once. The game's own options save themselves, so they go last.
        public void Restore(Dictionary<Control, double> values)
        {
            var game = new HashSet<Control>();
            foreach (GameOption o in gameOptions) game.Add(o.Box);
            game.Add(cmbGoResolution);
            loading = true;
            try { foreach (var p in values) if (!game.Contains(p.Key)) Write(p.Key, p.Value); }
            finally { loading = false; }
            Relayout();
            OnSettingChanged();
            foreach (var p in values) if (game.Contains(p.Key) && Read(p.Key) != p.Value) Write(p.Key, p.Value);
        }

        public bool AnyDifferent(Dictionary<Control, double> old)
        {
            foreach (var p in old) if (Read(p.Key) != p.Value) return true;
            return false;
        }

        // ---- state
        public bool HasGame { get { return IsGameFolder(txtFolder.Text); } }
        public string GameFolder { get { return txtFolder.Text; } }
        public string ConfigPath { get { return configPath; } }
        public string AppDir { get { return appDir; } }
        public bool IsEpic { get { return epicAppName.Length > 0; } }
        public bool UsesDlss { get { return EffectiveDlss(); } }
        public bool ModOff { get { return modDisabled; } }
        public bool TestBuild { get { return HasGame && TestBuildInstalled(txtFolder.Text); } }
        public static bool Running() { return GameRunning(); }

        public bool HasReShade
        {
            get
            {
                string f = txtFolder.Text;
                return Directory.Exists(Path.Combine(f, "reshade-shaders")) || File.Exists(Path.Combine(f, "ReShade.ini"))
                    || File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"ReShade\ReShade64.dll"));
            }
        }

        public bool ModInstalled
        {
            get
            {
                foreach (string n in ModFiles)
                {
                    string p = Path.Combine(txtFolder.Text, n);
                    if (!File.Exists(p) && !File.Exists(p + ".off")) return false;
                }
                return true;
            }
        }

        public bool HasModSource { get { return Directory.Exists(Path.Combine(appDir, "mod")); } }

        public void Refresh2()
        {
            RefreshStatus(); LoadGameOptions(); ReloadIfIniChanged();
        }

        public Status State()
        {
            var s = new Status();
            if (!HasGame)
            {
                s.Tone = Tone.Problem; s.Title = "The game was not found"; s.Sub = "Choose the folder with DetroitBecomeHuman.exe.";
                s.Fix = "Choose the folder"; s.FixGo = Browse; s.CanPlay = false; s.NeedsSetup = true;
                return s;
            }
            if (GameRunning())
            {
                s.Tone = Tone.Info; s.Title = "The game is running"; s.Sub = "Close it before you change settings."; s.CanPlay = false; s.Running = true;
                return s;
            }
            if (!modDisabled && !ModInstalled)
            {
                s.Tone = Tone.Problem; s.Title = "The mod files are not installed"; s.CanPlay = false; s.NeedsSetup = true;
                s.Sub = HasModSource ? "They go into the game folder, next to the game exe." : "The launcher’s mod folder is missing. Unzip the whole DGI download again.";
                if (HasModSource) { s.Fix = "Install"; s.FixGo = Install; }
                return s;
            }
            if (!modDisabled && !HasReShade)
            {
                s.Tone = Tone.Problem; s.Title = "ReShade is missing"; s.Sub = "DGI needs ReShade with full add-on support."; s.CanPlay = false; s.NeedsSetup = true;
                return s;
            }
            if (modDisabled)
            {
                s.Tone = Tone.Attention; s.Title = "The mod is turned off"; s.Sub = "The game starts without DGI."; s.Fix = "Turn on"; s.FixGo = delegate { chkModEnabled.Checked = true; };
                return s;
            }
            string b = banner.Text;
            bool needsPatch = chkUpscale.Checked && cmbScale.SelectedIndex >= 2;
            if (b.Contains("updated mod build"))
            {
                s.Tone = Tone.Attention; s.Title = "Newer mod files are ready to install"; s.Sub = "The game folder has older ones than this launcher."; s.Fix = "Install"; s.FixGo = Install;
            }
            else if (needsPatch && GetExeState() == ExeState.Unsupported)
            {
                s.Tone = Tone.Attention; s.Title = "Ready, with a 70% render scale"; s.Sub = "This game version can’t be patched, so it won’t go below 70%.";
            }
            else if (needsPatch && GetExeState() == ExeState.Original && !chkAutoPatch.Checked)
            {
                s.Tone = Tone.Attention; s.Title = "The exe patch is needed"; s.Sub = "Render scales below 70% need it."; s.Fix = "Patch the exe"; s.FixGo = Patch;
            }
            else { s.Tone = Tone.Ready; s.Title = "Ready to play"; }
            return s;
        }

        // ---- actions
        public void Browse() { BrowseForGame(); }
        public void Install() { FlushPendingSave(); InstallMod(); }
        public void Patch() { if (GetExeState() == ExeState.Original) PatchExe(); else AskBox.Show(this, "The game exe is already patched, or this version can’t be patched.", Text); RefreshStatus(); }
        public void RestoreGame() { RestoreExe(); RefreshStatus(); }
        public bool CanRestoreExe { get { return btnRestore.Enabled; } }
        public void Uninstall() { FlushPendingSave(); UninstallMod(); RefreshStatus(); }
        public void Diagnostics() { CopyDiagnostics(); }
        public void BugReport() { MakeBugReport(); }
        public void Shortcut() { AddDesktopShortcut(); }
        public void Play() { FlushPendingSave(); LaunchGame(); }
        public void Flush() { FlushPendingSave(); }
        public void ResetAll() { ResetDefaults(); }
        public void ClearPresetsInIni() { ClearSavedSettings(); }
        public void Open(string path) { OpenPath(path); }

        // ---- presets
        public string Matching()
        {
            string m = MatchingPreset();
            if (m.StartsWith("none", StringComparison.Ordinal)) return MatchesLive(Pairs(CollectSettings()), WithoutFrameRate(defaultSettings)) ? "Default" : "";
            return m.Replace(" (built in)", "");
        }

        // "Uncap FPS" is kept when the Default preset is used, so it does not count when comparing.
        static List<string[]> WithoutFrameRate(List<string[]> l)
        {
            var r = new List<string[]>();
            foreach (string[] p in l) if (p[0] != "UncapFps") r.Add(p);
            return r;
        }

        static Dictionary<string, string> Pairs(List<string[]> l)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string[] p in l) d[p[0]] = p[1];
            return d;
        }

        public Dictionary<string, string> Now() { return Pairs(CollectSettings()); }

        // Every setting as it would be with this preset.
        public Dictionary<string, string> With(string preset)
        {
            Dictionary<string, string> d = Now();
            List<string[]> change = preset == "Default" ? WithoutFrameRate(defaultSettings)
                : PresetStore.IsBuiltIn(preset) ? PresetStore.BuiltInValues(preset) : PresetStore.Load(configPath, preset, PresetKeys());
            foreach (string[] p in change) d[p[0]] = p[1];
            return d;
        }

        public List<string> OwnPresets()
        {
            var l = new List<string>();
            foreach (string n in PresetStore.Names(configPath)) if (!PresetStore.IsBuiltIn(n)) l.Add(n);
            return l;
        }

        bool SelectPreset(string name)
        {
            RefreshPresetList(name);
            return cmbPreset.SelectedIndex >= 0 && string.Equals(cmbPreset.Names[cmbPreset.SelectedIndex], name, StringComparison.OrdinalIgnoreCase);
        }

        public void UsePreset(string name) { if (SelectPreset(name)) ApplyPreset(); }
        public void ReplacePreset(string name) { if (SelectPreset(name)) UpdatePreset(); }
        public void RemovePreset(string name) { if (SelectPreset(name)) DeletePreset(); }
        public void SavePresetAs(string name) { if (HasGame) { FlushPendingSave(); WritePreset(name); } }
        public static string CheckPresetName(string name) { return PresetStore.Validate(name); }
        public void Export() { FlushPendingSave(); ExportPreset(); }
        public void Import() { ImportPreset(); }
        public string Suggested { get { return suggestedPreset >= 0 && suggestedPreset < PresetStore.BuiltInNames.Length ? PresetStore.BuiltInNames[suggestedPreset] : ""; } }
        public string SuggestedWhy { get { return suggestedWhy; } }
    }
}
