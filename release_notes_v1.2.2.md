# TFC Biome Viewer v1.2.2

修复版：GUI 地图的**南北朝向**（此前整张图上下翻转，北在下）。

## 现象

用 GUI 和服务器 BlueMap / 游戏内地图对照时，原点（z≈0）附近看着还行，但 |z| 一大就"对不上"：
明明服务器上是陆地/海岸，GUI 同一坐标看着是海。用户报的点：(30000, 2500)、(30319, 2412)、(35000, 3400)。

## 根因（GUI 显示层，与模拟引擎无关）

GUI 把「北」当成了**大 Z**，而 Minecraft 的北是 **-Z**。于是：

| 位置 | GUI 实际映射 | 应有映射 |
|---|---|---|
| `ViewRenderer` 行序 | 第 0 行 = 最大 Z（南在上） | 第 0 行 = 最小 Z（北在上） |
| `CanvasView.ToWorld` / `WorldZAtRow` | `bz = center + (H/2 - y) * bpp` | `bz = center + (y - H/2) * bpp` |
| `CanvasView.OnPaint` srcTop | 取缓冲底部 | 取缓冲顶部 |
| `CanvasView.DrawLatitude` 纬度线 | `y = H/2 - (z - center)/bpp` | `y = H/2 + (z - center)/bpp` |
| `MinimapView` 白框 / 点击跳转 | 北（大 Z）在上 | 北（小 Z）在上 |
| `MainForm.OnWheel` 滚轮定点缩放 | `bz = center + (h/2 - y) * bpp` | `bz = center + (y - h/2) * bpp` |

GUI 内部各口径彼此自洽（点击气泡给出的坐标和画的那个像素一致），所以问题不在"点击错位置"，
而是**整张图上下镜像**：z≈0 附近镜像前后几乎一样，|z| 越大越离谱。相反的纬度标注
（`y = H/2 - ...`，本来就是北朝上写法）与镜像图片互相矛盾，也是这个 bug 的旁证。

CLI 出图一直是北朝上（`bz = minZ + iz*bpp`），所以 GUI 与 CLI 此前也是镜像关系。

## 修法

上表六处全部改成「顶部 = 北 = 较小 Z」，与游戏 / BlueMap / CLI 一致。引擎（`src/`）未改动。

## 验证

修完用 `tmp/GuiCheck`（反射驱动真实 `MainForm`）断言，中心 (30000,2500)、TFG、服务器种子：

```
[buf] 512x512 minX=25904 minZ=-1596 bpp=16
      缓冲顶部 Z = -1596（最小=北），底部 Z = 6580（最大=南）
  行   0: 像素 #46A0FA ↔ 引擎(30000,-1596) tfc:ocean_reef     OK
  行 128: 像素 #BEA000 ↔ 引擎(30000,452)   tfc:buttes          OK
  行 256: 像素 #0000DC ↔ 引擎(30000,2500)  tfc:ocean           OK
  行 511: 像素 #E6B400 ↔ 引擎(30000,6580)  tfc:hoodoos         OK
  ToWorld 顶行 → (25904,-1596)，底行 → (25904,6580)  → 北在上 OK
  画布贴图与缓冲不同行数 = 2（纬度/气泡叠加，正常）
  结论：7 通过 / 0 失败
```

同区域图像对照（r.58.4，512×512 方块，GUI 1 方块/像素 vs 服务器 `.mca` 真值 4 方块/像素）：
`tmp/shots/gui-r58_4.png` ↔ `tmp/shots/truth-r58_4.png` —— 形状与配色逐块吻合。

## 顺便确认：引擎在大坐标上没有问题

用服务器**自己的** region 文件（`world/region/*.mca`，seed `4829447027606615135`）做 quart 级对拍：

| region | 覆盖范围（方块） | quart 一致 |
|---|---|---|
| r.58.4 | x 29696..30207, z 2048..2559 | 16384 / 16384 = 100% |
| r.59.4 | x 30208..30719, z 2048..2559 | 16384 / 16384 = 100% |
| r.60.5 + r.61.6 + r.62.7（45° 对角） | x 30720..32255, z 2560..4095 | 45264 / 45264 = 100% |

对角线上还做了"连续变化"验证（`tmp/diag_line.js`，1536 格 45° 斜线，384 个 quart 点）：
16 段群系边界（rolling_hills → dune_sea → river → whorled_canyons → old_mountains → hoodoos →
stair_step_canyons → canyons → buttes）与服务器逐段吻合，唯一 8 个"不一致"是真值缺失
（服务器那边的 chunk 还没生成到 biomes 阶段）。

⚠️ 注意 (30000,2500) 这一点的语义：服务器 `.mca` 里它**就是 `ocean`**，±96 方块几乎全是 ocean，
`shore/tidal_flats/embayments` 在紧邻的海岸带。BlueMap 上看到的"沙滩"是方块贴图（浅海海底/岸线），
不是群系变了。GUI 现在着色与服务器群系一致。

## 其它

- 版本号 1.2.1 → 1.2.2（csproj、窗口标题、README）
- 发布物：`publish/TfcViewerGui-v1.2.2-win-x64/`、`publish/TfcViewerGui_win-x64_v1.2.2.zip`
