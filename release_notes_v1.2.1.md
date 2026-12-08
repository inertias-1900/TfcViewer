# TFC Biome Viewer v1.2.1

修复版：TFG（群峦格雷）模式的图例颜色与群系名。

## 修了什么

**现象**：切到「群峦格雷 TFG」后，左侧图例的群系名和色块全不对，而且和 TFC 模式下同一群系的颜色对不上。

**根因**：GUI 的渲染与图例路径把「层 id → 群系名」写死成 TFC 的 125 层名字表
（`TFCLayers.GetFromLayerId`），但 TFG 只有 109 层，且 id 顺序与 TFC **完全不同**：

| 层 id | TFC 4.2.x | TFG 3.2.28 |
|---|---|---|
| 4 | `tfc:deep_ocean_atolls` | `tfc:plains` |
| 23 | `tfc:mountains` | `tfc:sea_stacks` |
| 31 | `tfc:shore` | `tfc:river` |

于是 TFG 模式查出来的群系名整体错位 → `biome_colors.json` 里查不到这些（错位的）名字 →
渲染回退到「按名字哈希生成 HSL 随机色」，图例色块与地图配色因此全乱。
`biome_colors.json` / `biome_zh.json` 本身是完整的（125 个群系全覆盖，TFG 的 109 个层名在表里 100% 存在），
缺的只是「按 worldgen 选名字表」这一层。

**修法**（一处新增 + 三处调用点，配色表本身没有改动）：

- 新增 `src/BiomeNames.cs`：`BiomeNames.Get(worldgen, layerId)`
  —— TFG 走 `TfgLayers.GetName()`、TFC 走 `TFCLayers.GetFromLayerId()`，越界返回 `tfc:/tfg:unknown_<id>` 占位名（不抛异常，渲染线程不会崩）
- `src/TFCLayers.cs`：补 `public static int Count`（越界判断用）
- `gui/ViewRenderer.cs`（地图配色）、`gui/MainForm.cs`（左侧图例）、`src/InfoQuery.cs`（点击气泡）三处改为调 `BiomeNames.Get(rg.Worldgen, id)`

**结果**：TFG 模式与 TFC 用同一套配色口径——同名群系同色（如 `tfc:plains` 始终是 `#64C864`），
图例名称/中文名正确，选中高亮与小地图配色同步正确。TFC 模式输出不变（同名同表，逐 id 等价）。

## 验证

- 图例数据层：`tmp/LegendCheck` 实跑 `ViewRenderer.Render`
  - TFC 模式：72 类，无配色 0、无中文 0、回退色 0
  - TFG 模式：55 类，无配色 0、无中文 0、回退色 0
  - TFG 109 层名在 `biome_colors.json` 中缺失 0
- GUI 实跑截图（`tmp/GuiShot`，用真实 `MainForm` 切换 worldgen 下拉框后 `DrawToBitmap`）：
  `tmp/shots/gui-tfc.png`、`tmp/shots/gui-tfg.png`
- 模拟侧（层链/region/chunk/quart 对拍）本次未改动，v1.2.0 的 100% 对拍结论继续有效

## 其它

- 版本号 1.2.0 → 1.2.1（窗口标题、csproj、README）
- 发布物：`publish/TfcViewerGui-v1.2.1-win-x64/`（框架依赖版，需 .NET 8 Desktop Runtime）、
  `publish/TfcViewerGui_win-x64_v1.2.1.zip`
