# Builds the launcher's exe from ..\Launcher.cs (the engine) and src\. GitHub runs this same script (.github\workflows\launcher.yml).
# The exe holds code only: options, help, pictures and DGI's version are in mod\launcher-data.zip (pack-data.ps1).
# Deterministic: the same source and compiler give the same file, byte for byte.
param([string]$Out = "$PSScriptRoot\build\Detroit DGI Launcher.exe", [string]$Test = '')
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot; $build = "$here\build"
New-Item -ItemType Directory -Force $build, (Split-Path $Out) | Out-Null
& "$here\make-engine.ps1" -Source "$here\..\Launcher.cs" -Out "$build\Engine.cs"
# One kind of line end, whatever git or an editor made of the files: texts over several lines go into the exe with theirs.
if (Test-Path "$build\src") { Remove-Item "$build\src" -Recurse -Force }   # an old file left here would be compiled in
New-Item -ItemType Directory -Force "$build\src" | Out-Null
$utf8 = New-Object Text.UTF8Encoding($true)
foreach ($f in @(Get-Item "$build\Engine.cs") + @(Get-ChildItem "$here\src\*.cs")) { [IO.File]::WriteAllText("$build\src\$($f.Name)", [IO.File]::ReadAllText($f.FullName).Replace("`r`n", "`n"), $utf8) }
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$csc = if (Test-Path $vswhere) { & $vswhere -latest -products '*' -find 'MSBuild\**\Roslyn\csc.exe' | Select-Object -First 1 }
if (-not $csc) { throw 'No C# compiler: install Visual Studio Build Tools 2022 or newer.' }
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$refs = 'mscorlib', 'System', 'System.Core', 'System.Drawing', 'System.Windows.Forms', 'System.Web.Extensions', 'System.Xaml', 'System.IO.Compression' | ForEach-Object { "$fw\$_.dll" }
$refs += 'WindowsBase', 'PresentationCore', 'PresentationFramework', 'UIAutomationProvider', 'UIAutomationTypes' | ForEach-Object { "$fw\WPF\$_.dll" }
Write-Host "Compiler: $((Get-Item $csc).VersionInfo.ProductVersion)"
$common = @('/nologo', '/noconfig', '/nostdlib+', '/deterministic+', '/debug-', '/optimize+', '/langversion:7.3', '/nowarn:0169,0414,0649', '/codepage:65001')
$common += $refs | ForEach-Object { "/reference:$_" }
$common += @(Get-ChildItem "$build\src\*.cs" | Sort-Object Name | ForEach-Object FullName)
& $csc $common /target:winexe "/win32icon:$here\dgi-next.ico" "/out:$Out" /main:DbhLauncher.NextProgram
if ($LASTEXITCODE -ne 0) { throw 'launcher: build failed' }
if ($Test) {
    & $csc $common /target:exe "/out:$Test" /main:DbhLauncher.NextTest "$here\tools\Test.cs"
    if ($LASTEXITCODE -ne 0) { throw 'launcher: test build failed' }
}
