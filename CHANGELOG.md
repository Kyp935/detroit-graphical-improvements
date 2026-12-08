# Changelog

## Unreleased (coming in 1.0.2)

- Steam: the exe patch for resolution presets below 70% (launcher and Patch Detroit exe) now also works on the Steam version (Build 12158144), not only the Epic one. New; please report problems.
- Launcher, Presets page: a suggested preset for your PC, picked from your graphics card's video memory (under 6 GB Performance, 6-8 GB Balanced, 10 GB or more Quality, Max for the strongest cards; one step lower on a 4K screen). Only a suggestion: nothing changes until you apply it.
- Launcher, Game page: "Make bug report" saves one zip on your desktop with ReShade.log, your mod and game settings and recent crash files, ready to attach to a bug report. Nothing is sent anywhere.
- Launcher: a note on the Ray Tracing and Upscaling pages when ray tracing and frame generation are both on with less than 10 GB of video memory (frame generation can run short of memory in long sessions and pause).
- Frame generation (AMD and NVIDIA): after running short of video memory it now pauses and comes back by itself once memory is free again, instead of staying off until the game restarts.
- Fixed: depth of field (Enhanced modes) on close objects that are out of focus, such as a fire hydrant in the street: sharp grass or background no longer shows through their blurred edges.
- Ray tracing (experimental): RT sun shadows now handle glass properly: sunlight comes through glass roofs and windows instead of the whole area underneath going dark.
- Ray tracing (experimental): fixed RT sun shadows that were too dark and flickered around fences and hills, and the sky shows again in ray-traced reflections.
- Launcher: its own icon and file details (company, product, description, version).
- NVIDIA DLSS frame generation: ReShade.log now records video memory use, and how full the card was when frame generation stopped, to find why it can switch itself off on 8 GB cards.
- Not in a download yet. Source: branch [`dgi-next`](https://github.com/Kyp935/renodx/tree/dgi-next).

## 1.0.1 (December 6, 2026)

- Fixed: Clean and Cinematic depth of field blurred the background while walking around. They now blur only where the game itself does (cutscenes and focus moments).
- Fixed (ultrawide): HUD pieces at the top and bottom, such as the chapter date card and the "Turn off" prompt, were cut off. They now sit where the 16:9 game puts them.
- Fixed (ultrawide): the aim box when scanning for clues sat too high, away from where the game actually aims. It now sits on the clues.
- Fixed: frame generation was shifted sideways when Aspect Ratio is set to Vanilla 16:9 on an ultrawide screen.
- Launcher: version 1.0.1, with these fixes on the "What's new" card.

## 1.0.0 (December 5, 2026)

- First public release.
- Global illumination: three methods (Visibility Bitmask, GT-VBGI, CORTAO), using the game's own material colours.
- Ambient occlusion: CORTAO and GT-VBAO alongside XeGTAO, a temporal filter, optional coloured bounce, and the game's own AO work skipped while DGI's replaces it.
- Reflections: optional reflection cache, AMD FidelityFX reflection denoiser, cubemap occlusion and contact hardening.
- New: contact shadows (experimental, Bend Studio's screen-space shadows).
- New: skin detail, softness and shine controls (experimental).
- New: Clean and Cinematic depth of field.
- New: colour looks (Film Print, Natural, Night Vision, Halation), bloom, film grain and motion blur settings.
- New: SDR support for the tone mapper, colour sliders and looks.
- New: frame generation (experimental): AMD FSR on any GPU, NVIDIA DLSS on RTX 40 / 50 (needs NVIDIA's Streamline files).
- New: frame limit, with an optional cap while alt-tabbed.
- New: Beyond Ultra settings (shadows, model detail, texture memory, volumetric lighting).
- New: ray tracing (experimental, Off by default): reflections, sun shadows, ambient occlusion and bounce light.
- New: Mod / Vanilla key, comparison screenshot key and split view.
- Launcher: new design with search, built-in and your own presets (import / export), a Game graphics page for the game's own options, Copy diagnostics, Large text for TVs.
- In-game menu cleaned up: about 60 fine-tuning settings hidden at tested values.
- Fixed: GI no longer shows through glass, and hair no longer gets over-brightened.
- Fixed: a GPU crash after some scene changes (Eden Club) with contact shadows on.
- Fixed: camera cuts no longer leave a faint ghost of the previous shot in DLSS / FSR, GI and frame generation.
