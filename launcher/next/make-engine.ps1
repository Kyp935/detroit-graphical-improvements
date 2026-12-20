# Turns launcher\Launcher.cs (never changed here) into the new launcher's engine: the same settings, install and
# save code, with its windows hidden and its messages shown by the new window. Every replacement must be found.
param([string]$Source, [string]$Out)
$ErrorActionPreference = 'Stop'
$s = [IO.File]::ReadAllText($Source)
function Swap([string]$old, [string]$new, [int]$min) {
    $n = ([regex]::Matches($script:s, [regex]::Escape($old))).Count
    if ($n -lt $min) { throw "Launcher.cs changed: '$old' found $n time(s), expected at least $min." }
    $script:s = $script:s.Replace($old, $new)
}
Swap 'static class Program' 'static class OldProgram' 1
Swap 'class MainForm : Form' 'partial class MainForm : Form' 1
Swap 'MessageBox.Show(' 'AskBox.Show(' 40
Swap 'ShowDialog(this)' 'ShowDialog(AskBox.Owner)' 4
Swap 'InputDialog.Ask(this,' 'AskBox.Text(' 1
Swap 'void Ask(string text, string yes, Action onYes)' 'void AskOld(string text, string yes, Action onYes)' 1
Swap 'Application.Restart();' '' 1
Swap 'Application.Exit();' 'Close();' 1   # the hidden form: its FormClosed closes the window, Exit() does not
Swap 'new SaveFileDialog' 'new System.Windows.Forms.SaveFileDialog' 1
Swap 'SaveFileDialog d' 'System.Windows.Forms.SaveFileDialog d' 1
Swap 'new OpenFileDialog' 'new System.Windows.Forms.OpenFileDialog' 1
Swap 'OpenFileDialog d' 'System.Windows.Forms.OpenFileDialog d' 1
# The new window reads the choices and steps, and holds saves back while one of its own sliders is dragged.
Swap 'public int Count { get { return items.Length; } }' 'public int Count { get { return items.Length; } } public string[] Names { get { return items; } }' 1
Swap 'public decimal Minimum { get { return min; } }' 'public decimal Minimum { get { return min; } } public decimal Step { get { return step; } } public int Decimals { get { return decimals; } } public static void Hold(bool on) { draggingCount = on ? 1 : 0; }' 1
# Settings that only the launcher's data knows join these steps (src\Pack.cs).
Swap 'List<string[]> CollectSettings()' 'List<string[]> CollectSettingsOwn()' 1
Swap 'List<string[]> CollectDisplay()' 'List<string[]> CollectDisplayOwn()' 1
Swap 'void LoadDisplay()' 'void LoadDisplayOwn()' 1
Swap 'void ResetControlsToDefaults()' 'void ResetControlsToDefaultsOwn()' 1
Swap '"RenderDebugMode", "RenderDebugDashboard" };' '"RenderDebugMode", "RenderDebugDashboard" }; keys = WithExtras(keys);' 1
Swap 'sb.AppendLine("Detroit DGI Launcher " + Assembly.GetExecutingAssembly().GetName().Version);' 'sb.AppendLine("DGI " + Pack.Version + ", launcher " + Assembly.GetExecutingAssembly().GetName().Version);' 1
Swap 'bool keepFg = chkFg.Checked;' 'bool keepFg = chkFg.Checked; double[] keepExtras = OutsidePresets();' 1
Swap 'chkFg.Checked = keepFg;' 'chkFg.Checked = keepFg; PutBack(keepExtras);' 1
# The built-in presets come from data\presets.json.
Swap 'public static List<string[]> BuiltInValues(string name)' 'public static List<string[]> BuiltInValues(string name) { return Pack.PresetIni(name); } static List<string[]> OldBuiltInValues(string name)' 1
foreach ($n in 'Row', 'Block', 'Page') {
    $re = [regex]"(?m)^        class $n(?=\r?$)"
    if ($re.Matches($s).Count -ne 1) { throw "Launcher.cs changed: class $n not found once." }
    $s = $re.Replace($s, "        internal class $n")
}
[IO.File]::WriteAllText($Out, $s, (New-Object Text.UTF8Encoding($true)))
