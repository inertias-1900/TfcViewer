# TFC Biome Viewer v1.2.3

修复版：**种子显示**（防止拿错世界对照）＋沿用 v1.2.2 的南北朝向修复。

## 现象

GUI 和服务器 BlueMap 对照时，大坐标处"群系完全不对"：比如 (30271,2503)、(30208,2464)、
(30000,2500)、(30316,2412) 在 GUI 里是 `deep_ocean` / `shore`，BlueMap 上是陆地/海岸。

## 根因：GUI 里的种子不是服务器的种子

GUI 默认种子是 `-1162099057`（testseed2），而服务器世界种子是 `4829447027606615135`
（服务器 `world/level.dat` 的 `WorldGenSettings.seed`）。两边根本不是同一个世界。

同一批点，两个种子的引擎结果：

| 点 | testseed2 `-1162099057` | 服务器 `4829447027606615135` | 服务器 .mca 真值 |
|---|---|---|---|
| (30271,2503) | deep_ocean | rolling_hills | rolling_hills |
| (30208,2464) | deep_ocean | rolling_hills | rolling_hills |
| (30000,2500) | deep_ocean | ocean | ocean |
| (30316,2412) | deep_ocean | rolling_hills | rolling_hills |
| (34996,3396) | shore | rolling_hills | rolling_hills |

即"GUI 显示深海"是 testseed2 下的正确答案。GUI 之前把种子藏在顶部输入框里、标题栏不带种子，
很容易在换过种子后忘了当前看的是哪个世界。

## 修法

- 窗口标题：`TFC 群系查看器 v1.2.3 — 种子 4829447027606615135（群峦格雷 TFG）`，
  种子 + 世界生成都写进标题，截图自证。
- 右侧状态栏新增一行 `种子: <seed>`。
- 载入新种子 / 切换世界生成时同步刷新标题。

## 同时包含（v1.2.2）

地图南北朝向修复：旧版把"北"当成大 Z（MC 的北是 -Z），整张图上下镜像，导致与 BlueMap
形状相反；z≈0 附近看不出、|z| 越大越离谱。现在统一「顶部 = 北 = 较小 Z」。

## 验证

- r.58.4 / r.59.4（含上述所有点）与服务器 `.mca` quart 级对拍 **16384+16384 = 100%**
- r.60.5+r.61.6+r.62.7 45° 对角连通区 45264/45264 = 100%；斜线 1536 格 16 段群系边界逐段吻合
- GUI 实跑截图（服务器种子、中心 30271,2503）：`tmp/shots/v123-server-seed-30271-2503.png`
  标题含种子，地图为大片陆地（rolling_hills / old_mountains / stair_step_canyons / buttes…），与 BlueMap 一致
- 朝向断言（`tmp/GuiCheck`）：第 0 行 = 最小 Z、点击与像素一致、贴图 1:1，7/7 通过

## 交付

- 版本 1.2.2 → **1.2.3**（csproj / 标题 / README）
- `publish/TfcViewerGui-v1.2.3-win-x64/TfcViewerGui.exe`（单文件，需 .NET 8 Desktop Runtime）
- `publish/TfcViewerGui_win-x64_v1.2.3.zip`
