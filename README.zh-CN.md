# TFC 群系查看器 v1.1.0

TerraFirmaCraft（MC 1.21 / NeoForge 21.1 世界生成；季节气候按 1.20.x 分支移植）的**离线群系 + 气候查看器**：无需 Java、无需游戏本体，输入世界种子即可查看群系分布、**季节温度范围**、降水、柯本气候分类，并支持点击查询、多选高亮。

> 本工具（引擎移植 + CLI + WinForms 图形界面）**完全由「什亭之匣」 Vibe Coding 制作**。
> 引擎为零外部依赖的 .NET 8 移植，已与 Java 版逻辑**逐像素 100% 对拍一致**（512×512 全图 0 差异，种子 testseed2 与 12345 验证）。

## 功能

- **筛选模式**（右侧面板）：`群系 / 温度 / 降水 / 气候` 四选一，切换即**重涂地图 + 换图例 + 换高亮分类**；滚轮以鼠标为中心缩放
- **语言切换**：右上角按钮一键切换 中文界面 ⇄ English UI（英文界面群系名直接显示 tfc:xxxx）
- **点击气泡**：区块坐标、方块坐标、预测群系、基础温度、**年温范围（最低 ~ 最高）**、年均温与年温差、降水、预测群系类型（世界生成阈值线）、**气候分类（柯本，TFC 原版 12 类）**、冬季表现（会结冰/会积雪）、置信度（启发式）
- **左侧图例**：列出当前视图出现的分类（群系 / 温度档 / 降水档 / 气候类，带占画面百分比），点击**多选**；选中后其他分类灰度显示、选中项原色 + 白色描边高亮；"✕ 取消选择"一键清除
- **右下角整体预览**：白色边框标记当前视图范围，**左键点击/拖动即跳转到该点**
- **纬度刻度**：主画布左右两侧（TFC 纬度轴：z=0 赤道，|z| = temperatureScale/2 为 90°）
- **并行渲染**：按行分带，每带独立 RegionGenerator
- **CLI**：命令行直接出 PNG（`tfcviewer <种子> [大小] [块每像素] [图层] [输出.png]`）、`--info` 单点查询、`--selftest` 气候自洽校验

季节气候模型、数值来源（从实际 jar / 源码中读出）与已知限制见 `release_notes_v1.1.0.md`。

## 下载与使用

- 图形界面发布包：`publish/TfcViewerGui_win-x64.zip`（Windows x64，需 .NET 8 Desktop Runtime）
- 用法：`TfcViewerGui.exe <种子>`（数字或字符串，如 `testseed2`）；各功能说明见发布包内《使用说明.txt》

## 置信度与预览不确定性
信息气泡中的"置信度"是一个**启发式指标**：点选位置周围 5×5 quart 网格（约 20×20 方块）中与中心同群系的比例（0-100%）。它不代表概率，而是"这个采样点能代表多大范围的同质区域"。

**什么情况下置信度会低于 100%**（种子预览产生不确定）：

- **群系交界/过渡带**：山脉↔平原、森林↔草原等大边界附近，邻域内多个不同群系交错；
- **海岸线**：海洋/海岸群系边界的一两条像素带；
- **河流附近**：河流及其 fractal 缓冲带会覆盖多个群系，河道两侧取样容易落在混合区；
- **高缩放级别**：块/像素值较大时，一个像素代表 16×16 块甚至更大的区域，像素内可能横跨多种群系；
- **小尺度交错群系**：喀斯特系（cenote / doline / 石林）等天然琐碎分布的群系，同质区域很小。

补充：世界生成本身是**确定性**的——同一种子、同一位置永远得到同一结果；置信度低不代表"结果可能错误"，只表示该取样点所处的区域内部并不纯粹。需要精确定位时，可缩小"块/像素"数值（或滚轮放大）后重新点击。

## 从源码构建

需要 .NET 8 SDK。

```bash
# GUI（Windows 查看器，交叉编译）
cd gui
dotnet publish TfcViewerGui.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true

# CLI（引擎 + 命令行出图，Linux/Windows 均可）
cd ..
dotnet build -c Release
./bin/Release/net8.0/tfcviewer testseed2 512 16 biome out.png
```

## 群峦格雷（TFG）模式

除官方 TFC 外，本工具支持 **TerraFirmaGreg Modern 0.13.19**（内含 TFC fork 3.2.28 + 自有世界生成）的离线预览：

```bash
# TFG 模式出图（也接受 --worldgen=tfg / --worldgen=terrafirmagreg）
tfcviewer 4829447027606615135 512 16 biome out.png --tfg
```

TFG 的 region 层生成已与真实服务器**逐字段一致**：种子 `4829447027606615135` 的
102×130 区域、8136 点、**19/19 字段 100%**（温度/降水/群系/海拔/海洋深度/岩石/喀斯特/
河流/湖泊/热点/山脉标记…）。对拍基线见 `tests/truth/`。

诊断子命令（用于与服务器逐点对拍）：

| 命令 | 用途 |
|---|---|
| `--dump-points <seed> <gx0> <gz0> <gx1> <gz1> [--tfg]` | 导出窗口内 region 点字段 CSV |
| `--dump-region <seed> <gx> <gz>` | 导出点所在**整区域**的全部点（对拍用） |
| `--dump-cells <gx:gz;...> <seed>` | 导出 sampleCell 结果（Voronoi 中心） |
| `--solve-rng <csv> <maxK> [seed]` | 反解 ChooseBiomes 用的 rngSeed（已用于定位随机流错位） |
| `TFC_TASK_LOG=1` | 每个 region 任务结束时的随机抽取计数与探针值 |

> 会改变生成结果的调试后门已全部移除；上述开关均为只读诊断。

## 目录结构

- `src/` — 引擎（Core/Mth/随机源、Noise、Settings、Region 生成任务、河流生成、群系层链）+ CLI + 查询 API
- `src/Tfg*` — TFG fork 的独立世界生成实现（109 层群系、自定义 region 任务链），TFC 路径不受影响
- `gui/` — WinForms 查看器（共享引擎源码）
- `tests/truth/` — 服务器导出的真值基线（TFG region 快照）
- `docs/TODO.md` — 未完成项与已知差异
- `publish/` — Windows 发布包

## 一致性验证

- 河流生成：562 条（与 Java 一致）、任务随机探针逐值一致
- 区域数据：15251 点全量 dump（biome/land/ocean/河流/湖泊标记）0 差异
- 512×512 渲染：testseed2（= -1162099057）与 12345 均 0/262144 像素差异
- **TFG region 层**：8136 点 × 19 字段 100%（基线 `tests/truth/tfg_region_102x130.csv.gz`）
- **TFG chunk 层**：15174/15174 chunk 100%（15 个 region，基线 `tests/truth/tfg_chunks_15regions_truth.csv.gz`）
- **TFG quart 层**：242784/242784 quart 100%（1 quart = 4 方块，1:1 真实分辨率，基线 `tests/truth/tfg_quarts_15regions_truth.csv.gz`）

对拍方法见 `tests/truth/README.md`。

## 许可说明

本工具为 TFC（[TerraFirmaCraft](https://www.curseforge.com/minecraft/mc-mods/terrafirmacraft)，EUPL-1.2 许可）世界生成逻辑的独立离线复刻，使用官方配色数据；不含第三方程式库，不包含游戏资源。