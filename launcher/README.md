# Detroit DGI Launcher

The launcher of DGI - Detroit Graphical Improvements, a C# program for Windows. It:

- copies the mod's files into the game folder and writes the mod's settings to `ReShade.ini`, and the game's own options to its settings files;
- reads the graphics card's name and memory from the registry to pick default settings;
- can lower the 70% render-scale minimum in the game's exe (Epic, or Steam Build 12158144), keeping the original as `DetroitBecomeHuman_orig.exe`;
- starts the game.

It makes no network connections; its GitHub and ReShade links open in your browser. It asks to restart as administrator only when Windows blocks writing to the game folder. "Uninstall mod" removes the mod's files and restores the original exe.

## Source
- `Launcher.cs`: settings, install, exe patch and game start.
- `next/src/`: the window. `next/make-engine.ps1` joins the two at build time.
- `next/data/rows.json`: the options the launcher shows. In a release they are in `mod\launcher-data.zip`, together with the help and pictures. That file holds no program code.

## Build
Run `powershell -ExecutionPolicy Bypass -File next\build-exe.ps1`. It needs Visual Studio 2022 or its Build Tools, and writes `next\build\Detroit DGI Launcher.exe`. The same source and the same compiler version always give the same file. To start it, put it next to the `mod` folder of a release.

GitHub runs the same script in [`.github/workflows/launcher.yml`](../.github/workflows/launcher.yml) and shows the file's SHA-256 in each run's summary.
