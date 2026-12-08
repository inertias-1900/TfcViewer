# TFC Biome Viewer v1.2.5

An **offline biome & climate viewer** for TerraFirmaCraft. Two world-generation pipelines are supported: **TFC** (MC 1.21 / NeoForge 21.1; seasonal climate ported from the 1.20.x branch) and **TerraFirmaGreg 0.13.19** (群峦格雷, MC 1.20.1, TFC fork 3.2.28). No Java, no game client required — type in a world seed and get biome, seasonal temperature, rainfall and Köppen climate maps, with click-to-inspect, multi-select highlighting, and an overview minimap.

> This tool (engine port + CLI + WinForms GUI) was **fully vibecoded by 什亭之匣 (Shitingzhixia — "The Ark of Shittim")**.
> The engine is a zero-dependency .NET 8 port verified against the game on **both** pipelines:
> TFC 1.21 — 512×512 full-image diff = 0 (seeds `testseed2`, `12345`);
> TerraFirmaGreg — region 8136/8136 points × 19 fields, chunk 15174/15174, quart 242784/242784 (all 100%, against a live server's saved chunks).

## Features

- **Filter modes** (right panel): `Biome / Temperature / Rainfall / Climate` — a mode recolours the map, rebuilds the legend, and changes what click-highlighting selects; wheel zooms around the cursor
- **Click bubble**: chunk/block coords, biome, base temperature, **year range (low ~ high)**, year mean + swing, rainfall, worldgen zone, **Köppen climate**, winter behaviour (freezes / snow settles / no frost), confidence (heuristic)
- **Left legend**: lists categories present in the current view (biomes, temperature bins, rainfall bins or Köppen classes — each with its share of the visible area); click to **multi-select** — unselected categories turn grayscale, selected keep their color with a white outline; "✕ Clear selection" deselects all
- **Overview minimap** (right panel, bottom): white frame marks the current view; left-click/drag jumps the main view there
- **Latitude ticks** on both canvas edges (TFC latitude axis: `z=0` equator, `|z| = temperatureScale/2` → 90°)
- **Parallel rendering** (row-banded, one `RegionGenerator` per band)
- **Language**: toggle button in the top-right corner — `English UI` ⇄ `中文界面`
- **CLI**: render PNGs from the command line (`tfcviewer <seed> [size] [blocks_per_pixel] [layer] [out.png]`), `--info` for a single point, `--selftest` for the climate self-check

See `release_notes_v1.2.4.md` for the per-worldgen climate/latitude split, `release_notes_v1.2.3.md` for the seed display, `release_notes_v1.2.2.md` for the north-up orientation fix, `release_notes_v1.2.1.md` for the TFG legend-colour fix, `release_notes_v1.2.0.md` for the TerraFirmaGreg alignment (three root causes), the v1.2 GUI changes, and `release_notes_v1.1.0.md` for the seasonal-climate model and its provenance.

## Download & Usage

- Windows x64 build: `publish/TfcViewerGui_win-x64.zip` (requires .NET 8 Desktop Runtime)
- Run: `TfcViewerGui.exe <seed>` (numeric, or any string — hashed like Minecraft does, e.g. `testseed2`)

## Confidence & Preview Uncertainty

"Confidence" in the info bubble is a **heuristic**: the fraction of the 5×5 quart grid (≈20×20 blocks) around the clicked position that shares the center biome (0–100%). It is not a probability — it measures how homogeneous the sampled area is.

**Confidence drops below 100% when:**

- **Biome borders / transition zones** — mountain↔plains, forest↔grassland and other large edges mix several biomes nearby;
- **Coastlines** — the 1–2 pixel band between ocean and coastal biomes;
- **Near rivers** — a river and its fractal buffer overlays several biomes;
- **High zoom-out** — with a large blocks/pixel value, one pixel represents a 16×16 block area or more, possibly spanning multiple biomes;
- **Small-scale interleaved biomes** — karst families (cenote / doline / stone forests) are naturally fragmented with tiny homogeneous patches.

Note: world generation is **deterministic** — the same seed and position always yields the same result. Low confidence does not mean the result may be wrong; it means the sampled spot sits in a mixed region. To pinpoint, lower the "Blocks/px" value (or zoom in with the wheel) and click again.

## Building from Source

Requires .NET 8 SDK.

```bash
# GUI (Windows viewer; cross-compile from Linux works)
cd gui
dotnet publish TfcViewerGui.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true

# CLI (engine + command-line rendering; Linux/Windows)
cd ..
dotnet build -c Release
./bin/Release/net8.0/tfcviewer testseed2 512 16 biome out.png
```

`assets/wheat.ico` (the app icon, derived from a Minecraft texture) is **not** in the repository;
`gui/TfcViewerGui.csproj` only references it when it exists, so a fresh clone builds with the
OS default icon. Drop the file in `assets/` if you want the original icon.

Regression baseline (needs Node.js; the truth data is in `tests/truth/`):

```bash
bash tests/regress_tfg.sh
# region 8136/8136 (19 fields), chunk 15174/15174, quart 242784/242784, TFC md5 49eacd23...
```

## Repository Layout

- `src/` — engine (Core/Mth/random, Noise, Settings, Region tasks, river generation, biome layer chain) + CLI + query API
- `gui/` — WinForms viewer (shares engine sources)
- `publish/` — Windows release package

## Verification

- River generation: 562 rivers, identical to Java; per-value random-state probe identical
- Region data: 15,251-point full dump (biome/land/ocean/river/lake flags) — 0 diffs
- 512×512 rendering: seeds `testseed2` (= -1162099057) and `12345` — **0/262,144 pixel diffs**

## License Notes

An independent offline re-implementation of the world-gen logic of [TerraFirmaCraft](https://www.curseforge.com/minecraft/mc-mods/terrafirmacraft) (EUPL-1.2), using official biome color data and the official zh_cn translations for Chinese names. No third-party libraries, no game assets included.