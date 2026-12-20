# Changelog

## 1.0.4 (December 20, 2026)

- **New launcher.** A new design with one page per feature, comparison pictures for many options, a help panel with estimated GPU, VRAM and CPU cost, presets, a first-start setup, accent colours and larger text for TVs. It works fully offline. Your settings are kept. GitHub builds it from the public source. It also says when ReShade is missing, too old or without add-on support, and reads settings you changed in the game before it saves its own.
- **Ray Tracing Mode (experimental):** Quality ray traces every shiny surface, as before. Performance ray traces only the surfaces the game itself marks as reflective, such as wet streets. In one test scene the reflections went from 8.3 to 1.4 ms on an RTX 4060 (3440x1440), and from 30.1 to 5.9 ms on an RX 6750 XT (4K).
- **Other Shiny Surfaces:** with Performance, choose what the remaining surfaces show: the game's cubemaps (default) or SSSR (about 1.7 ms more on an RTX 4060 in the same scene).
- Ray tracing: Low / Medium / High for RT Sun Shadows and RT Ambient Occlusion. Reflections trace fewer pixels below 50 % render scale. Adaptive Rays (Off by default) uses one ray instead of two where the picture is calm.
- Ray-traced reflections (experimental): much less flicker and popping, and better shapes and colours of people, cars and objects outside the view. Heads and hands no longer go missing in reflections, and objects outside the view stay instead of vanishing.
- Ray tracing is faster: the reflection pass runs in two steps, which saved 1.5 to 3 ms per frame in two tests on an RTX 4060, with no difference found in the picture.
- Ray tracing: fixed freezes of several seconds while shaders were made for a new area (they are now made in the background). RT reflections, AO and bounce light behave better at camera cuts.
- Glass Reflections and Wider Culling (both experimental, Off by default) are taken out for now, because Glass Reflections still shows reflections in the wrong places. Saved settings for them do nothing.
- RT Global Illumination: less grain while the camera moves. Fixed video memory filling up together with Contact Shadows.
- RT Sun Shadows: sunlight that falls through windows and past one-sided walls is no longer filled in with shadow. They also cost a little less. Fixed a dark strip on some screens in the city.
- Global Illumination: GT-VBGI saves about 1 ms (measured on an RTX 4060, with RT Global Illumination off). Ambient Occlusion shares its working images.
- Contact Shadows: fixed the sun's shadows dropping out for a frame now and then, steadier Coloured Bounce, and a guard against the game deleting a shadow map DGI still uses.
- Depth of field: only Clean and Cinematic can be chosen for now, because Vanilla did not show with the mod. A saved Vanilla now loads as Clean.
- HDR: CAS sharpening is now off by default. A saved setting stays as it is.
- Compare (Mod / Vanilla): keeps the depth of field you chose.
- Launcher: remembers your frame generation and AO methods when they are switched off; the built-in presets leave unrelated settings alone.
- ReShade.log: far fewer lines.
- Known issues: a graphics driver crash was reported when leaving a level through the menu (cause not found). A few objects can still look white in ray-traced reflections.
- Source: branch [`dgi-1.0.4`](https://github.com/Kyp935/renodx/tree/dgi-1.0.4).

## 1.0.3 (December 13, 2026)

- NVIDIA multi frame generation: "DLSS Frame Generation Multiplier" from 2x to 6x, changes live (2x by default, as before).
- MFG Unlocker: DGI can load your own `MFGUnlocker.dll` for multi frame generation on cards that need it (Off by default; not included with DGI).
- DLSS upscaling now starts NVIDIA's NGX on the game's own graphics card handle (falls back to the old way if needed). Fixes a crash with MFG Unlocker and DLSS upscaling.
- Camera cuts: upscaling, global illumination, contact shadows and frame generation now reset exactly when the game resets its own anti-aliasing. The "Reset at camera cuts" option is gone.
- Global illumination: the noise filter uses 2 passes instead of 4 (about 1.5 ms faster, no visible difference measured) and the methods share one set of working images (about 340 MB less video memory).
- Contact shadows: steadier (shadow maps taken from the right frame, frame-number rules instead of timing windows, the Flicker Filter no longer rate-limited); fixed a crash when leaving a level and a race with the glass layer.
- Reflections: new Early Exit option (about 1.5 ms faster, Off by default); Cubemap Occlusion uses a fixed noise pattern and 12 steps, so it flickers less.
- Night Vision look: steadier exposure (the matched frame's own exposure, with a guard).
- Frame generation: turns off cleanly after a Streamline failure; while paused it checks video memory once a second.
- Ray tracing (experimental): reflection materials reworked (failed material lookups about 14% -> 2.5%, which removes most popping), texture detail chosen by a full ray cone, sun shadows on the current frame's scene, a memory budget that leaves room for frame generation, fewer Wider Culling flickers, Lamp Views ignore mirrored cameras; new Glass Reflections (experimental: windows and glass get ray-traced reflections; some angles can still lose them), Material Shine and Soft Sun Shadows options (all Off by default).
- Launcher: every in-game player option now also has a place in the launcher (DLSS Frame Generation Multiplier, MFG Unlocker, Early Exit and the ray-tracing reflection options, Glass Reflections included).
- Launcher: installs are all-or-nothing (rolled back if a step fails), steadier settings saving, safer exe restore and uninstall, bug reports zipped in the background and listing the new frame generation settings.
- Steam version (Build 12158144): the parts that worked only on the Epic version now also work on Steam: the Ultrawide menu crash fix, the longer jitter pattern for upscaling, the game's own frame number (steadier contact shadows and reflection cache), and Wider Culling (ray tracing). New on Steam; please report problems.
- The add-on files carry version 1.0.3.0 and build reproducibly.
- Source: branch [`dgi-1.0.3`](https://github.com/Kyp935/renodx/tree/dgi-1.0.3).

## 1.0.2 (December 8, 2026)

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
- Source: branch [`dgi-1.0.2`](https://github.com/Kyp935/renodx/tree/dgi-1.0.2).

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
