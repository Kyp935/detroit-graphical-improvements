<p align="center"><img src="images/header.jpg" alt="DGI - Detroit Graphical Improvements"></p>

# DGI - Detroit Graphical Improvements

A free graphics mod for **Detroit: Become Human** on PC. It adds DLSS / FSR upscaling, HDR, ultrawide, better reflections and ambient occlusion, global illumination, contact shadows, frame generation and experimental ray tracing. Everything is set up in one launcher, and **new effects start Off** (except depth of field, which always uses one of DGI's two styles): turn on what you like, or pick a built-in preset (Quality, Balanced, Performance, Max).

<p align="center">
  <a href="https://github.com/Kyp935/detroit-graphical-improvements/releases/latest"><b>Download from GitHub Releases</b></a> &nbsp;·&nbsp;
  <a href="https://kyp935.github.io/detroit-graphical-improvements/"><b>Interactive comparisons</b></a> &nbsp;·&nbsp;
  <a href="https://github.com/Kyp935/renodx/tree/dgi-1.0.4">Source code</a>
</p>

> **Requires ReShade 6.8 or newer with Full Add-On support** (Vulkan renderer) from [reshade.me](https://reshade.me). See [Installation](#installation).

This is an unofficial, community-made mod built on top of [decoded-brain's Detroit: Become Human RenoDX mod](https://github.com/decoded-brain/game-graphical-mods/tree/main/mods/detroit-become-human) (MIT licensed), which is itself built on [RenoDX](https://github.com/clshortfuse/renodx). It is a separate release and is not made or endorsed by decoded-brain. Please go and check out the original mod too.

![Vanilla vs DGI with all effects: Markus in Capitol Park](images/01-overall-markus.jpg)

## Main features

- **Upscaling:** DLSS (RTX cards) or AMD FSR 3.1 (any GPU) in place of the game's TAA, from Native AA down to Ultra Performance. DLSS 5 Neural Rendering is supported. The launcher patches the exe (Epic, and Steam Build 12158144) so render scales below the game's 70% minimum work.
- **Frame rate:** uncap FPS, a frame limit (with an optional cap while alt-tabbed), and **frame generation** (experimental, Off by default): AMD FSR on any GPU, or NVIDIA DLSS on RTX 40 / 50 cards (needs NVIDIA's Streamline files, see [Requirements](#requirements)). NVIDIA multi frame generation goes from 2x to 6x: above 2x needs an RTX 50 card, or your own copy of MFG Unlocker on an RTX 40 card (not included).
- **Reflections:** the game's SSR is replaced with AMD FidelityFX SSSR (stochastic screen-space reflections), with the AMD FidelityFX reflection denoiser and an optional reflection cache. Cubemap occlusion stops the game's baked reflections glowing under cars, feet and furniture.
- **Ambient occlusion:** the game's AO is replaced with Intel XeGTAO, CORTAO or GT-VBAO, with a temporal filter and optional coloured bounce (creases in light surfaces keep their colour instead of going grey).
- **Global illumination:** adds screen-space GI, which the game does not have, using the game's own material colours. Three methods (Visibility Bitmask, GT-VBGI, CORTAO), so you can choose between quality and performance.
- **Contact shadows** (experimental): fine sun shadows under shoes, in folds of clothing and behind small objects, where the game's shadow maps are too coarse.
- **Skin** (experimental): brings back pores and fine detail that the game's skin softening blurs away.
- **Depth of field:** Clean or Cinematic, with sharp full-resolution edges instead of blocky half-resolution ones.
- **HDR:** HDR10 output through RenoDX, with tone mapping, peak-brightness handling and HDR-aware UI brightness. Colour grading, bloom and film grain controls, four colour looks (Film Print, Natural, Night Vision, Halation) and motion blur settings. The tone mapper, colour sliders and looks also work in SDR.
- **Ultrawide:** automatic support for displays wider than 16:9 (for example 3440x1440), with the HUD and text kept aligned and centred. Works on Steam and Epic copies.
- **Beyond Ultra** (experimental): larger shadow maps, longer model detail distance, more texture memory and finer volumetric lighting than the game's own Ultra.
- **Ray tracing** (experimental, Off by default): ray-traced reflections that can show what is off screen, plus ray-traced sun shadows, ambient occlusion and bounce light. Needs an NVIDIA RTX 20 series / AMD RX 6000 or newer card, and costs a lot of speed and up to about 1 GB of video memory. Ray Tracing Mode: Quality traces every shiny surface; Performance traces only the surfaces the game marks as reflective and costs far less. In one test scene the reflections alone took 8.3 ms per frame in Quality and 1.4 ms in Performance on an RTX 4060 (3440x1440), and 30.1 and 5.9 ms on an RX 6750 XT (4K).
- **Compare:** a Mod / Vanilla key, a comparison screenshot key (one press saves both) and a split view.

## Why these methods?

Rather than tweaking the game's own effects, each one is replaced with a modern, well-tested technique:

- **AMD FidelityFX SSSR instead of the game's SSR.** SSSR traces its reflection rays through a hierarchical depth buffer and then denoises the result. That gives continuous, stretched reflections that follow the surface, where the game's own reflections break up into blocky dots on glossy floors (the Eden Club corridor floor is the clearest example).
- **XeGTAO, CORTAO or GT-VBAO instead of the game's AO.** XeGTAO is a practical implementation of ground-truth ambient occlusion, designed to be accurate and fast. CORTAO is softer at large radii; GT-VBAO keeps thin objects thin without dark halos. They darken the right places, such as creases, folds and the base of objects, so surfaces look grounded instead of floating.
- **Global illumination, which the game does not have.** Indirect light normally has to be baked or faked. Screen-space GI adds bounce light computed from what is on screen, so shadowed areas pick up colour and fill from the surfaces around them. Three methods are included, so you can choose looks over speed or the other way round.
- **Built to work with upscaling.** These effects are designed to run alongside DLSS or FSR, and all the screenshots here were taken with DLSS Quality (67% internal resolution upscaled to 1440p).

These are improvements, not magic: some differences are subtle, and because the non-ray-traced effects are screen-space, their reflections and GI can only use what is visible on screen. Ray tracing (experimental) is the way around that.

## Comparisons

Every comparison is the same frame with the camera and time frozen, taken at 3440x1440 in HDR and tone-mapped for normal screens. Upscaling is the same in every shot, so only the effects change.

**[Open the interactive comparison page](https://kyp935.github.io/detroit-graphical-improvements/)**: drag sliders and zoom across 14 scenes, plus a flip-through of every effect one at a time in the same frame.

**Vanilla vs DGI, Eden Club**
![Vanilla vs DGI with all effects: Eden Club](images/02-overall-eden-club.jpg)

**Reflections, wet plaza:** the game's own, DGI screen-space and DGI ray-traced

<p align="center"><img src="images/05-reflections-wet-plaza.jpg" width="70%" alt="Reflections in the wet plaza: the game's own, DGI screen-space and DGI ray-traced"></p>

**Global illumination, Markus in the snow and the Eden Club pods:** none (the game has no GI), DGI screen-space GI and DGI ray-traced GI

<p align="center"><img src="images/08-gi-markus.jpg" width="49%" alt="Global illumination, Markus in the snow: none, DGI screen-space GI and DGI ray-traced GI"> <img src="images/09-gi-eden-club.jpg" width="49%" alt="Global illumination, Eden Club pods: none, DGI screen-space GI and DGI ray-traced GI"></p>

**Ambient occlusion, snowy bushes:** the game's AO against DGI's ray-traced AO

![Ambient occlusion, snowy bushes: the game's AO against DGI's ray-traced AO](images/11-ao-bushes.jpg)

## Settings

Everything is set in the **Detroit DGI Launcher**: upscaling, frame rate, every effect, HDR, ultrawide, ray tracing and the game's own graphics options, with presets you can save, import and export. In game, press **Home**: the RenoDX tabs of the ReShade overlay (and the DGI Ray Tracing window) have the same settings and change live.

## Requirements

- Detroit: Become Human (PC), Steam or Epic copy (the optional exe patch for lower resolution presets supports Epic and Steam Build 12158144).
- The game's native Vulkan renderer.
- ReShade 6.8 or newer with Full Add-On support (not included; get it from [reshade.me](https://reshade.me)).
- A GPU that supports your chosen upscaler (DLSS needs an RTX card, FSR works on most modern GPUs).
- For DLSS: **nvngx_dlss.dll** placed beside the game executable. NVIDIA runtime files are **not** included; it is in the same NVIDIA Streamline download as the frame generation files (see below).
- For NVIDIA DLSS frame generation only: an RTX 40 or 50 series card and six files from NVIDIA's Streamline SDK (`bin\x64`) in the game folder: **sl.interposer.dll, sl.common.dll, sl.dlss_g.dll, sl.reflex.dll, sl.pcl.dll, nvngx_dlssg.dll**. The launcher tells you if any are missing. AMD FSR frame generation needs nothing extra.
- **Where to get NVIDIA's files:** NVIDIA's free Streamline SDK on GitHub, [Streamline 2.14.16](https://github.com/NVIDIA-RTX/Streamline/releases/tag/v2.14.16) (the version DGI is tested with). Download **streamline-sdk-v2.14.16.zip** (not the aarch64 or arm64ec ones), open its `bin\x64` folder and copy the six files above into the game folder (the one with DetroitBecomeHuman.exe). For DLSS upscaling, copy **nvngx_dlss.dll** from the same folder.
- For ray tracing only: an NVIDIA RTX 20 series or newer, or AMD RX 6000 or newer card.

## Download

Get the newest version from [GitHub Releases](https://github.com/Kyp935/detroit-graphical-improvements/releases/latest). Each release lists the zip's SHA-256, so you can check your copy. The [Nexus Mods page](https://www.nexusmods.com/detroitbecomehuman/mods/159) still has version 1.0.1; newer versions are only on GitHub for now.

### Files in the download

Unzip the download anywhere and keep the **mod** folder next to the launcher. The launcher copies the mod files into your game folder for you.

- **Detroit DGI Launcher.exe**: the launcher. It finds the game, installs or updates the mod files, holds every setting and preset, and launches the game.
- **mod\renodx-detroitbecomehuman.addon64**: the main RenoDX Detroit add-on (HDR and core rendering).
- **mod\renodx-detroitbecomehuman-effects.addon64**: the effects add-on (the Effects tab in ReShade, including upscaling).
- **mod\rt\renodx-detroitbecomehuman-effects.addon64**: the same effects add-on with ray tracing; the launcher swaps it in only while its Ray tracing switch is on.
- **mod\amd_fidelityfx_loader_vk.dll** and **mod\amd_fidelityfx_upscaler_vk.dll**: the AMD FSR 3.1 runtime.
- **mod\amd_fidelityfx_framegeneration_vk.dll**: AMD's frame generation runtime (only loaded when AMD FSR frame generation is on).
- **Patch Detroit exe.cmd** and **patch-detroit-exe.ps1**: optional, only if you don't use the launcher. They lower the game's resolution-scaling minimum (Epic, or Steam Build 12158144; a backup of the original exe is kept).
- **INSTALL.txt**: the install steps and notes, in a text file.
- Licence files: **LICENSE**, **THIRD_PARTY_NOTICES.md**, **LICENSE-FidelityFX.md** and the **licenses** folder (RenoDX, CORTAO, Bend Studio, Streamline).
- Not included, supply yourself: **nvngx_dlss.dll** (for DLSS) and NVIDIA's Streamline files (for DLSS frame generation), both from NVIDIA's Streamline SDK (see [Requirements](#requirements)), and the ReShade 6.8 or newer Full Add-On installer.

## Installation

1. Unzip the download anywhere. Keep the **mod** folder next to the launcher.
2. Clear out old attempts in the game folder: OptiScaler (winmm.dll, OptiScaler.ini), any other DLSS or frame-generation mod, and older `renodx-detroitbecomehuman*.addon64` files.
3. Install ReShade 6.8 or newer **with Full Add-On support**: run the installer, pick DetroitBecomeHuman.exe, choose Vulkan, and pick the version with add-on support.
4. Run **Detroit DGI Launcher.exe**. It finds the game by itself (if not, choose the game folder). Then click **Install**. This also patches the exe so the lower resolution presets work. If it says access was denied, click Yes to restart it as administrator.
5. For DLSS on an RTX card, place **nvngx_dlss.dll** in the game folder (from the `bin\x64` folder of NVIDIA's Streamline SDK, see [Requirements](#requirements)). Without it, Auto uses FSR.
6. Choose your settings (or a preset) in the launcher and click **Play**. Start the game once, quit at the main menu, then start it again (the first launch registers the add-on).
7. In game, press **Home** to open ReShade. After a game update or an Epic / Steam "verify", click **Reinstall mod files** on the Troubleshooting page.
8. **Updating:** close the game and the launcher, unzip the new version over the old launcher folder and click **Install**. Your mod settings are kept in the game folder. If you unzip into a new folder instead, copy `launcher.ini` from the old one to keep your own presets and the launcher's look.
9. If you use HDR, turn off Windows Auto HDR and NVIDIA RTX HDR so the picture is not converted twice. Turn NVIDIA Smooth Motion off while using frame generation.

The launcher also has **Uninstall mod**, which removes the mod files and restores the original exe (ReShade itself is not touched), and **Copy diagnostics**, which puts your settings and the key lines of ReShade.log on the clipboard for bug reports. Steam and Epic copies are both supported; the exe patch works on Epic and on Steam Build 12158144.

## Performance

The effects are tuned for visual quality first, and every one can be switched off. The built-in presets trade quality for speed (Performance renders at 50% with lighter GI, reflections and AO). Frame generation and lower render scales win back the most. Ray tracing is the most expensive option by far.

## Known issues

- Experimental: tested on two PCs (RTX 4060 and RX 6750 XT), but not across the whole game. Features marked experimental may still change.
- The non-ray-traced reflections and GI are screen-space, so they can only use what is visible on screen.
- Ray tracing has had most of its testing on an RTX 4060, and less on an RX 6750 XT.
- A graphics driver crash was reported when leaving a level through the menu; the cause has not been found.
- A few objects can still look white in ray-traced reflections.
- Ray tracing with frame generation can run short of video memory on 8 GB cards. Frame generation then pauses and comes back by itself.
- In Windowed display mode the game uses an SDR picture: HDR and frame generation need Full screen or Borderless windowed.

## Help and community

Questions, bug reports or ideas? Open an [issue](https://github.com/Kyp935/detroit-graphical-improvements/issues), post on the [Nexus page](https://www.nexusmods.com/detroitbecomehuman/mods/159), or message me on Discord: my username is **.kyp.** (display name Kyp). You can also find me and other RenoDX modders in the [RenoDX Discord](https://discord.gg/F6AUTeWJHM). For bug reports, click **Copy diagnostics** in the launcher and paste what it copies.

## Changelog

See [CHANGELOG.md](CHANGELOG.md).

## Source code

The launcher's source is in [`launcher`](launcher) in this repository. GitHub [builds it](https://github.com/Kyp935/detroit-graphical-improvements/actions/workflows/launcher.yml) from there.

The full source of each release is on its own branch of [Kyp935/renodx](https://github.com/Kyp935/renodx), for example [`dgi-1.0.4`](https://github.com/Kyp935/renodx/tree/dgi-1.0.4). Build steps are in `DGI-README.md` on that branch.

The MIT licence in this repository covers the launcher's source. Detroit: Become Human and the images of it belong to their owners.

## Code signing policy

Releases are not signed yet. The plan: free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Committers and reviewers: [Kyp935](https://github.com/Kyp935)
- Approvers: [Kyp935](https://github.com/Kyp935)

Only `Detroit DGI Launcher.exe` will be signed. GitHub Actions builds it from [`launcher`](launcher) with [this workflow](.github/workflows/launcher.yml), and every signing is approved by hand.

**Privacy:** this program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

**What it changes on your PC:** the launcher copies the mod's files into the game folder and writes the mod's and the game's settings. It can also lower the 70% render-scale minimum in the game's exe, after saving the original as `DetroitBecomeHuman_orig.exe`. "Uninstall mod" removes the mod's files and restores the original exe.

## Credits

- **decoded-brain**: the Detroit RenoDX mod this is based on (MIT, link above).
- **Carlos Lopez Jr. (clshortfuse)** and RenoDX contributors: [RenoDX](https://github.com/clshortfuse/renodx) (MIT).
- RenoDX Vulkan support (RenoDX PR #564): the Detroit Vulkan base.
- **Rose**: published ultrawide research (PCGamingWiki).
- **crosire**: ReShade (not included; get the Full Add-On build from reshade.me).
- **NVIDIA**: DLSS / NGX and Streamline (no NVIDIA DLLs or SDK headers included; Streamline MIT notice in the download).
- **AMD**: FidelityFX SSSR, FidelityFX Reflection Denoiser (MIT), FSR upscaling and frame generation runtimes.
- **Playdead**: history clipping (ClipAABB) from their temporal reprojection code, used in the reflection denoiser (MIT).
- **Intel**: XeGTAO (MIT).
- **theagentd**: CORTAO, used for GI and ambient occlusion (MIT).
- **Bend Studio (Sony Interactive Entertainment)**: screen-space shadows, used for contact shadows (Apache 2.0).
- **Aurélien Pierre / darktable project**: darktable Uniform Color Space, used by the RenoDX colour-correction code (MIT with attribution; [source](https://eng.aurelienpierre.com/2022/02/color-saturation-control-for-the-21th-century/)).
- **Musa (mqhaji)**: suggested GT-VBGI and shared his modified GT-VBGI implementation from his RenoDX fork (mgsv branch, `src/games/mgsv/lighting/indirect`), which the GT-VBGI global illumination and GT-VBAO ambient occlusion methods are based on (MIT licensed; notice included in the download).
- **Mirko Salm (TinyTexel)**: GT-VBGI reference the GI core is adapted from (MIT option).
- **bjornornorn**: GT-VBAO thickness heuristic, adapted for occluder thickness (MIT option).
- Visibility-bitmask method: Therrien, Levesque and Gilet, "Screen Space Indirect Lighting with Visibility Bitmask".
- **Muhammad A. Moniem**: [Behind the Pretty Frames: Detroit Become Human](https://mamoniem.com/behind-the-pretty-frames-detroit-become-human/), a frame breakdown of the game, used as background research for the ray tracing.

## Licence

DGI is MIT licensed, like decoded-brain's mod it is built on. Most components (RenoDX, AMD FidelityFX SSSR and Reflection Denoiser, Intel XeGTAO, GT-VBGI, CORTAO, NVIDIA Streamline headers) are MIT. The contact shadows are Apache 2.0 (Bend Studio / Sony Interactive Entertainment), and AMD's FidelityFX runtime DLLs keep AMD's own licence (redistribute them unmodified; no reverse engineering). The full licence texts and notices are in the download (LICENSE, THIRD_PARTY_NOTICES.md, LICENSE-FidelityFX.md and the licenses folder) and on the source branch.

You may use, modify, fork and redistribute the mod, including re-uploads, provided you keep the copyright and licence notices and credit the original authors. Provided as is, without warranty. Please do not sell it.

## Legal

This is an unofficial mod and includes no game assets. Detroit: Become Human and its trademarks belong to their owners. Not affiliated with or endorsed by Quantic Dream, decoded-brain, NVIDIA, AMD, Intel or Sony Interactive Entertainment. NVIDIA's DLSS and Streamline libraries are not distributed.
