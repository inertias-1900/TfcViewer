# TFC Biome Viewer v1.2.5

修复版：**TFG 模式的纬度读数与温度对不上**（v1.2.4 引入的映射错误）＋ 纬度刻度绘制的红叉 bug。

## 现象

v1.2.4 里 TFG 模式把 z = +10000 和 z = +30000 都标成 90°（极点），但用服务器种子实测：

| z | v1.2.4 纬度读数 | TFG 基温 avgTemp | TFG 年温范围 |
|---|---|---|---|
| 10000 | **90.0°** | +28.71 ℃ | 14.7 ~ 42.9 ℃ |
| 30000 | **90.0°** | −15.78 ℃ | −35.7 ~ 4.3 ℃ |

一个是全年最热、一个是全年最冷，却标成同一个纬度——这正是"显示的纬度和温度对不上"。

## 根因：TFG 没有地理纬度，v1.2.4 却套了折返映射

TFG（TFC 3.2.28 fork）里有两个不同的东西：

1. **世界生成基础温度**（决定群系/气候，玩家感知的"冷热"）：
   `BaseNoise(false, temperatureScale, …)` → 纬度因子 `L(z) = triangle(1, 0, 1/(2·scale), z)` ∈ [−1, +1]，
   **+1 = 最热，−1 = 最冷**。周期 2·scale = 40000 格，热带有两条（z ≈ ±10000 mod 40000）。
2. **运行期季节项**：`mf × (15 − 3·L)` —— 15 的偏置 + 3 的幅度只调**季节摆动大小**，不移动均值。

v1.2.4 用的折返映射 `|z|=scale/2 → 90°、周期 2·scale` 只在 z=±10000 处对（那里最冷？不，那里最热），
z=±30000 处直接反了。服务器 region 真值也能看出温度随 z 单调变化（z≈+10000 最热、z≈−10000 最冷），
和折返映射完全不是一回事。

## 改法

- `ClimateModel.BaseTemperatureLatitude(z)`：暴露世界生成基础温度的纬度因子 L(z)，并注释清楚它与运行期季节项的区别。
- `CanvasView.LatitudeDegAt`（TFG 分支）：`纬度 = 90 × (1 − L) / 2`
  —— L=+1（最热）→ 0°（赤道），L=−1（最冷）→ 90°（极地），L=0 → 45°。
  即在每条温度带内，纬度读数与温度严格反向单调（见下表）。
- 顺手修一个绘制崩溃：`LatitudeCrossings` 只找到一个交点时另一个输出是 `NaN`，
  而原来的 `if (y < 0 || y > Height)` 拦不住 `NaN` → `Graphics.DrawLine(NaN)` 抛异常 → 画布整块红叉。
  现在先判 `double.IsNaN`。

TFC 4.x 侧不动：那边有游戏自己的 `SolarCalculator.getLatitude`（弧度带南北符号），本来就是温度的纬度项
（月温度项 = `mf × 18 × latDeg/90`），显示即真值。

## 验证（服务器种子 4829447027606615135，x=0）

| z | 新纬度读数 | TFG 基温 | 年温范围 |
|---|---|---|---|
| 0 | 45.0° | 5.00 | −12.0 ~ 22.2 |
| 5000 | 22.5° | 15.19 | −0.3 ~ 30.9 |
| 10000 | **0.0°** | **28.71** | 14.7 ~ 42.9 |
| 20000 | 45.0° | 5.84 | −11.1 ~ 23.0 |
| 30000 | **90.0°** | **−15.78** | −35.7 ~ 4.3 |
| 40000 | 45.0° | 3.91 | −13.1 ~ 21.1 |
| −10000 | 90.0° | −20.36 | −40.3 ~ −0.2 |
| −30000 | 0.0° | 28.58 | 14.5 ~ 42.8 |

纬度越大温度越低，逐点一致。GUI 截图：`tmp/shots/lat-tfg.png`（中心纬度 36.0°、回归线在视图内）、
`tmp/shots/lat-tfc.png`（TFC 模式同一 z → −36.0°，与 `getLatitude` 一致）。

## 交付

- 版本 1.2.4 → **1.2.5**（csproj / 窗口标题 / README）
- Release 附件：`TfcViewerGui_win-x64.zip`（单文件 exe + 中英文使用说明；需 .NET 8 Desktop Runtime）
- 仓库内同步：`publish/win-x64/TfcViewerGui.exe`、`publish/TfcViewerGui_win-x64.zip`

## 下载

- **Windows x64**：[`TfcViewerGui_win-x64.zip`](https://github.com/inertias-1900/TfcViewer/releases/download/v1.2.5/TfcViewerGui_win-x64.zip)
  解压后双击 `TfcViewerGui.exe`；需安装 [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)（x64）
