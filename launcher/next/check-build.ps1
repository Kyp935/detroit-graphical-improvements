# Stops the build when the exe's version information is missing or does not match Launcher.cs, and reports its hash.
$ErrorActionPreference = 'Stop'
$exe = Join-Path $PSScriptRoot 'build\Detroit DGI Launcher.exe'
$source = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\Launcher.cs') -Raw
$match = [regex]::Match($source, 'AssemblyInformationalVersion\("([^"]+)"\)')
if (-not $match.Success) { throw 'Launcher.cs has no AssemblyInformationalVersion.' }
$version = $match.Groups[1].Value
$info = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
if ($info.ProductName -ne 'DGI - Detroit Graphical Improvements') { throw "Product name is '$($info.ProductName)'." }
if ($info.ProductVersion -ne $version) { throw "Product version is '$($info.ProductVersion)', the source says '$version'." }
if (-not $info.FileVersion.StartsWith($version)) { throw "File version is '$($info.FileVersion)', the source says '$version'." }
$hash = (Get-FileHash -LiteralPath $exe).Hash
Write-Host "Detroit DGI Launcher $version, unsigned SHA-256 $hash"
if ($env:GITHUB_OUTPUT) { "version=$version" >> $env:GITHUB_OUTPUT }
if ($env:GITHUB_STEP_SUMMARY) { "Detroit DGI Launcher $version, SHA-256 (unsigned) $hash" >> $env:GITHUB_STEP_SUMMARY }
