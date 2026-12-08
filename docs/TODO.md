# TODO

## 已完成（2026-12-08）

### A. region 层 19/19 字段 100%（commit `113a56e5`）

TFG（TerraFirmaGreg 0.13.19 / TFC fork 3.2.28）的 region 层生成与服务器逐字段一致：
种子 `4829447027606615135`、102×130 区域、8136 点。

当初踩掉的 8 个坑（详见 commit message）：rock_layer_settings 层数、Cellular2D 采样邻域、
JITTER 精度、多出的 AnnotateRiverGridScale、漏 `setRiver()`、`placeLakeNear` 的 hasLake 门槛、
`ChooseBiomes` 读错字段（`baseOceanDepth`）、两处 BFS 初始入队顺序。

### B. chunk / quart 层 100%（本轮）

15 个 region、**chunk 15174/15174、quart 242784/242784**，逐群系全部 100%。
真值与对拍脚本见 `tests/truth/README.md`。

三个根因（按发现顺序）：

**1. 河流覆写用错了群系 id 表**（river 833 chunk 全错成 `grassy_dunes`）

`ViewerQuery.GetBiomeId` 无论 worldgen 都硬编码 `TFCLayers.HasRivers` / `TFCLayers.RIVER`。
两张表数值正好交叉：TFC 表 `RIVER=41`、`SHORE=31`；TFG 表 `RIVER=31`、`GRASSY_DUNES=41`。
于是 TFG 的 `GRASSY_DUNES(41)` 被当成 TFC 的 RIVER 而去查河道、命中后返回 41（=grassy_dunes），
真正的 river(31) 被当成 TFC 的 SHORE 而跳过河流检测。
修法：按 `rg.Worldgen` 选表，并补 `TfgLayers.HasRivers`——TFG 的 noRivers 名单与 TFC 的 10 项不同，
多了 4 个 ocean/deep_ocean/trench/reef 和**全部** lake（逐行取自 `TFGBiomes` 的 `.noRivers()` 注册）。

**2. `mc:plains` 是假问题**（真值采集口径错，非渲染 bug）

那批 chunk 的 `.mca` Status 是 `minecraft:structure_starts`，根本没生成到 `biomes` 阶段，
`sections[].biomes` 是默认单值容器 `minecraft:plains`。`tmp/mca_biomes.js`/`mca_quarts.js`
已加 Status 过滤（跳过 empty / structure_starts / structure_references）。

**3. 层链 seed 取法错（这是剩余 18% 的唯一根因）**

Java `TFCChunkGenerator.initRandomState`：

```java
RegionGenerator regionGenerator = new RegionGenerator(settings, random);
RegionChunkDataGenerator.create(random.nextLong(), ...);                     // 先吃掉 1 个 long
AreaFactory factory = TFGLayers.createRegionBiomeLayer(gen, random.nextLong()); // 再取 1 个 long 作 worldSeed
```

`createRegionBiomeLayer` 内部用 `Seed.of(worldSeed)` **新开一条流**再 `next()` 十次，
作为 RegionLayer / RegionEdge / Zoom×5 / Shore / MoreShores / IceSheetEdge / Smooth 的 seed。

C# 原来是直接用 `RegionGenerator.seed` 的**当前流位置**当层链输入，等于十层 seed 全部错位，
zoom 的随机选边与 smooth 的随机取邻整个换掉 → 边界带族内相邻群系互换
（`badlands↔mesas`、`rolling_hills↔hills`、`rolling_hills↔badlands` 等，占错配 100%）。

修法（`RegionCore.cs`）：TFG 分支在构造末尾按 Java 顺序 `seed.Next()` 一次（chunkDataGenerator），
再 `seed.Next()` 取 worldSeed，`Seed.Of(worldSeed)` 新开流建链。命中率 81.87% → 100%。

诊断过程中新增的命令（保留，见 P2 收敛项）：
`--dump-chunks` / `--dump-quarts` / `--dump-region-quarts` / `--trace-layers`
（后者逐层打印 biome 层链在某 quart 上的输出，是定位这次的直接工具）。

顺带对照 `TFGLayers` 字节码修掉 3 处层实现笔误（当前数据未触发，不改变基线）：
`TFGMoreShoresLayer` 少 `|| SHORE`、`TFGIceSheetEdgeLayer` 的 LAKE 分支否定集合抄错、
MELTWATER 分支把 `isNotIceSheet` 写成了冰盖集合。

---

## P0 — 无

---

## P1 — 两个基线口径需要你拍板

### 1. TFC 路径的层链 seed 也错着（未改）

Java 对 TFC 4.2 同样是 `createRegionBiomeLayer(generator, random.nextLong())`，即取一个 long 新开流。
C# 的 TFC 分支仍在用原流（`RegionCore.CreateBiomeLayer`）。改它是"修对"，但会再次改变 TFC 的
512×512 输出（当前 md5 `49eacd23c9d430886f3716a77e42d2fa`）。

TFC 路径没有真值（没有跑过纯 TFC 服务器），改完只能自证"与 Java 语义一致"，无法逐像素验证。

### 2. TFC 基线 md5 的历史记录已过时

`docs/TODO.md` 之前记的 `0abe4ea941d5d341df7c56ac7504c59a` 与当前 HEAD 的实测不符：
**干净 HEAD（`7da70207`）实测就是 `49eacd23c9d430886f3716a77e42d2fa`**，与本轮改动后的输出逐字节相同
（已用 `git worktree` 对照验证）。也就是说那个 md5 是在更早的代码上记录的，应作废。

`Cellular2D sample=2→1` 那个 62.58% 像素变化的影响仍在，但当前基线以 `49eacd…` 为准。

---

## P2 — 清理项

- **诊断开关收敛**：现在有 4 个子命令（`--dump-chunks` / `--dump-quarts` / `--dump-region-quarts` /
  `--trace-layers`）+ 6 个只读环境变量（`TFC_SEED_LOG`、`TFC_TASK_LOG`、`TFC_DEBUG_RIVER`、
  `TFC_RIVER_TRACE`、`TFC_CB_DEBUG`）。建议统一成一个 `TFC_DEBUG=<mask>` 并写进 README。
  会改变生成结果的后门（`TFC_NO_MOUNTAIN_FLAG`、`TFC_RNG_SKIP`、`TFC_NO_RIVER`、本轮实验用的
  `TFC_LAYER_SEED_SKIP`）已全部移除。
- **`--dump-region-quarts` 可删**：它只是"region 层 vs 最终预测"的判别工具，本轮已得出结论，`--trace-layers` 更强。
- **`--solve-rng` 的静态状态**：`TfgChooseBiomes` 上挂的 `Snapshot` / `SnapshotRegion` / `ForceSeeds` /
  `LastArray` 等公开静态字段可以整体删掉，只保留 `--dump-region` 这个稳定出口。
- **`src/RegionCore.cs` 的中文注释在 git checkout 事故中丢失**，当前是 ilspycmd 反编译重建版，
  逻辑已验证等价但可读性差，值得按 fork 字节码重新补注释。
- **TFC 模式的层链 seed 对齐**（见 P1-1）：改完要重建 TFC 基线。
- **`tmp/` 308MB**（`cfr` 反编译 135MB + `.mca` 172MB）已加 `.gitignore`。
  `.mca` 是原始真值，如需复核可保留；`tmp/srv/*.csv` 里的中间预测可删。

---

## 环境备忘（下次接着干要先看）

- 构建：`export DOTNET_ROOT="E:/RmDownloads/Codex/pi-agent/.pi/tooling/dotnet-sdk"` 然后用该目录下的 `dotnet.exe`
- 反编译工具：CFR 在 `tmp/cfr/cfr.jar`；`javap` 在 `E:/Program Files/jdk-17.0.19.10-hotspot/bin/`
- **反编译源是 `TerraFirmaGreg-Core-Modern-0.9.36.jar`，内含 TFC 3.2.28 fork 的全部类**
  （`tmp/cfr/src/net/dries007/tfc/...` 就是 3.2.28，不是 4.2.x），对拍层链/framework 以它为准
- 服务器：`114.66.40.180:42196`，按键 `E:\RmDownloads\server op\tool\putty\win-winscp-38-20261202.ppk`，
  控制台走 `tmux send-keys -t mc`，KubeJS 热重载 `kubejs reload server_scripts`
- 服务器 mods：`/data/mcserver/terrafirmagreg-0.13.19/mods/`，
  关键 jar = `TerraFirmaGreg-Core-Modern-0.9.36.jar`
- 本地也有同一份 modpack：`E:/RmDownloads/MC/DeceasedCraft_Beta/.minecraft/versions/TerraFirmaGreg-Modern-0.13.19/mods/`
- **只读纪律**：服务器上只做热重载与导出，不改存档、不装东西、不重启
