# TFG 真值基线

三份数据都从**运行中的 TerraFirmaGreg 0.13.19 服务器**（种子 `4829447027606615135`）取得，
用来对拍 `tfcviewer --worldgen=tfg`。三层分辨率互补：region（128 方块）→ chunk（16 方块）→ quart（4 方块）。

| 文件 | 粒度 | 规模 | 来源 | 对拍脚本 |
|---|---|---|---|---|
| `tfg_region_102x130.csv.gz` | region point（128 方块） | 8136 点 × 19 字段 | KubeJS 反射导出 region 字段 | `tests/compare_region.js` |
| `tfg_chunks_15regions_truth.csv.gz` | chunk（16 方块） | 15174 chunk | `.mca` 的 `sections[].biomes` | `tests/compare_chunks.js` |
| `tfg_quarts_15regions_truth.csv.gz` | quart（4 方块） | 242784 quart | `.mca` 的 paletted container | `tests/compare_quarts.js` |

**当前状态（2026-12-08）：三层全部 100%。**
region 19/19 字段 8136/8136；chunk 15174/15174；quart 242784/242784。

## 1. region 层

```
gx,gz,biome,temperature,rainfall,biomeAltitude,discAltitude,baseOceanDepth,
baseLandHeight,distOcean,distEdge,rock,land,island,mountain,coastalMountain,
lake,river,shore,hotspotAge,karst
```

覆盖 grid `[-58,43] × [-95,34]`（region cell 中心 `(-13.441977, -39.741817)`）。

```bash
./bin/Release/net8.0/tfcviewer.exe --dump-region 4829447027606615135 -32 -32 > /tmp/cs.csv
gunzip -c tests/truth/tfg_region_102x130.csv.gz > /tmp/srv.csv
node tests/compare_region.js /tmp/cs.csv /tmp/srv.csv
```

float 列容差 0.01，布尔列忽略大小写，其余按字符串比较。

**这份数据怎么来的（仅作记录，不要重跑）**：KubeJS 脚本在 `ServerEvents.tick` 里反射拿到
`RegionBiomeSource.regionGenerator`，调 `getOrCreateRegion(-32,-32)` 后逐点读字段并 `console.info`
输出，再从 `logs/latest.log` 抓出。脚本用完即删（服务器上只做热重载，未改任何存档）。

## 2. chunk 层

15 个 region 文件（`r.-9,-9`…`r.-8,-7` 与远处 8 个），每个 32×32 chunk：

```
cx,cz,biome,mid,distinct,status
```

`mid` = chunk 中心 quart 的群系（**与 `--dump-chunks` 的输出同口径，对拍用它**）；
`biome` = 全 chunk 16 个 quart 的 dominant（chunk 内跨群系边界时会与 `mid` 不同，共 2901/15174 个，占 19%）；
`distinct` = 该 chunk 内地表 section 出现的群系种类数；`status` = chunk 生成阶段。

```bash
# 逐 region 导出预测（cx0/cz0 = rx*32, rz*32）
./bin/Release/net8.0/tfcviewer.exe --dump-chunks 4829447027606615135 -256 -256 32 32 --tfg > /tmp/pred.csv
gunzip -c tests/truth/tfg_chunks_15regions_truth.csv.gz > /tmp/truth.csv
node tests/compare_chunks.js /tmp/truth.csv /tmp/pred.csv
```

**真值采集的坑（已修，见 `tmp/mca_biomes.js`）**：`Structure` 阶段的 chunk 不能当真实值。
`minecraft:structure_starts` / `structure_references` 的 chunk 还没走到 `biomes` 阶段，
`sections[].biomes` 是默认单值容器 `minecraft:plains`，拿来对拍会把正常预测全判成错
（曾据此误记「186 个 chunk 的 `mc:plains` 未映射」，其实是没生成完）。

## 3. quart 层

```
cx,cz,qx,qz,biome     # qx = cx*4+x, qz = cz*4+z，与 viewer 的 quart 坐标同域
```

每个 chunk 取 Y=4 section（y=64..79）的 y=1 层 4×4 = 16 个 quart。这是 1:1 的真实分辨率，
比 chunk 级严格（一个 chunk 可以跨群系边界）。

```bash
# 逐 region 导出预测（qx0/qz0 = rx*128, rz*128）
./bin/Release/net8.0/tfcviewer.exe --dump-quarts 4829447027606615135 -1024 -1024 128 128 --tfg > /tmp/qpred.csv
gunzip -c tests/truth/tfg_quarts_15regions_truth.csv.gz > /tmp/qtruth.csv
node tests/compare_quarts.js /tmp/qtruth.csv /tmp/qpred.csv
```

## 改动生成路径后必须重跑

三层任一层不一致都算回归。另加一条 TFC 模式的冒烟：

```bash
./bin/Release/net8.0/tfcviewer.exe testseed2 512 16 biome /tmp/tfc.png
md5sum /tmp/tfc.png   # 期望 49eacd23c9d430886f3716a77e42d2fa
```

（TFC 路径与 TFG 路径共用层链代码，但走 `TFCLayers` 表；这个 md5 是当前的 TFC 基线。）
