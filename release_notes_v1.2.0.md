# TFC Biome Viewer v1.2.0

An offline biome **and climate** viewer for TerraFirmaCraft. Two world-generation pipelines are supported:
**TFC** (MC 1.21 / NeoForge 21.1) and **TerraFirmaGreg** (群峦格雷, MC 1.20.1 / TFG 0.13.19, TFC fork 3.2.28).
**Fully vibecoded by 什亭之匣 (Shitingzhixia).**

## Download

- **Windows x64**: `TfcViewerGui_win-x64.zip` — single exe + 中/EN usage notes
  (requires [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0))
- Source: this repository (engine is zero-dependency .NET 8; GUI needs `net8.0-windows`)

## Headline: TerraFirmaGreg world generation is now pixel-exact

The TFG pipeline (`--worldgen=tfg`) was rebuilt against a live TFG 0.13.19 server and now matches it
on **all three output resolutions**, every biome included:

| Layer | Resolution | Verified |
|---|---|---|
| region point | 128 blocks | **8136 / 8136 points, 19/19 fields** |
| chunk | 16 blocks | **15174 / 15174 chunks** |
| quart | 4 blocks | **242784 / 242784 quarts** |

Truth baselines are committed in `tests/truth/` and `tests/regress_tfg.sh` re-runs the whole check
in one command (region 19 fields + chunk + quart + a TFC smoke test).

Three root causes were found and fixed (details in `docs/TODO.md`):

1. **River override used the wrong biome id table.** TFC and TFG number their layers differently —
   TFC `RIVER=41 / SHORE=31`, TFG `RIVER=31 / GRASSY_DUNES=41` — so in TFG mode every real river chunk
   was skipped and every grassy-dunes chunk was rewritten into "river". Fixed by selecting the table
   from `Worldgen` and adding `TfgLayers.HasRivers` (TFG marks 4 oceans + *all* lakes `noRivers`, TFC does not).
2. **`minecraft:plains` was a measurement artefact.** Those chunks were still at `.mca` status
   `structure_starts`, i.e. never generated to the `biomes` stage, so their `sections[].biomes` was the
   default single-value container. The truth extractor now filters by chunk status.
3. **Biome-layer seeds were taken from the wrong stream position.** Java calls
   `createRegionBiomeLayer(generator, random.nextLong())`, which internally does `Seed.of(worldSeed)`
   and opens a *new* stream for the ten layer seeds. The C# port consumed the original stream instead,
   shifting all ten seeds — which replaced every random edge choice in `ZoomLayer` / `SmoothLayer`
   and swapped neighbouring biomes along every boundary.

## Engine: TFC output unchanged

The TFC pipeline was **not** touched by the above. Its 512×512 rendering (seed `testseed2`) is
byte-identical to v1.1.0: `md5 49eacd23c9d430886f3716a77e42d2fa` (verified against a clean checkout of the
previous commit with `git worktree`).

## GUI (v1.2 series)

- **Filter modes** (right panel): `Biome / Temperature / Rainfall / Climate` — switching a mode recolours
  the map, rebuilds the legend and changes what click-highlighting selects.
- **Click bubble**: chunk/block coords, biome, base temperature, **year range (low ~ high)**, year mean +
  swing, rainfall, worldgen zone, **Köppen climate**, winter behaviour (freezes / snow settles / no frost),
  confidence (heuristic).
- **Legend**: lists the categories present in the current view, each with its share of the visible area;
  multi-select greys out everything else and outlines the selection.
- **Latitude ticks** on both canvas edges (TFC latitude axis: `z=0` equator, `|z| = temperatureScale/2` → 90°).
- **Parallel rendering** (row-banded, one `RegionGenerator` per band).
- Language toggle: English ⇄ 中文.

## Diagnostics added

- `--dump-chunks <seed> <cx> <cz> <w> <h> [--tfg]` — predicted biome per chunk
- `--dump-quarts <seed> <qx> <qz> <w> <h> [--tfg]` — per quart (4 blocks), 1:1 with a chunk's paletted container
- `--dump-region-quarts` — region layer vs final prediction side by side
- `--trace-layers <qx> <qz> <seed> [--tfg]` — prints the biome layer chain stage by stage at one quart
  (this is what localised root cause #3)

Comparison scripts: `tests/compare_region.js`, `tests/compare_chunks.js`, `tests/compare_quarts.js`.
