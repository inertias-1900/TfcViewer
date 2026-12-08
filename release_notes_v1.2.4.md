# TFC Biome Viewer v1.2.4

修复版：**纬度/气候模型按 worldgen 分流**（TFG 与 TFC 的公式本来就不同）。

## 事实（都是从 jar 字节码反编译出来的，不是猜的）

| | **TFG（TFC 3.2.28 fork）** | **TFC 4.x（1.21）** |
|---|---|---|
| 月温度纬度项 | `mf × triangle(-3, 15, 1/(2·scale), z)`，值域 12~18 ℃ | `mf × triangle(-18, 0, 1/(4·scale), z − scale/2)`，值域 −18~18 ℃ |
| 显式纬度 | 无 | `SolarCalculator.getLatitude(z, hemiScale) = triangle(-π/2, 0, 1/(4·scale), z − scale/2)`（弧度） |
| 日变化 | 只看当日小时（`hourOfDay/6−1`）+ 当天随机数 | 太阳天顶角模型：`getSunBasedDayTime(z, hemiScale, fractionOfYear, fractionOfDay)` → 日内修正 |
| 半球 | 无 | `getInNorthernHemisphere` / 月因子按半球取反 |
| 海拔修正 | `clamp((y−63)·0.16225, 0, 17.822)` | 同上（两边一致） |

服务器 `level.dat`：`temperature_scale = 20000`、`rainfall_scale = 20000`（两个模组都不改配置），所以纯算法差异。

**v1.2.3 之前**：`ClimateModel` 只有一套公式，恰好等于 TFG 3.2.28 那套 —— TFG 模式是对的，
**TFC 模式的温度其实一直用的是 TFG 公式**（README 里写的就是"气候从 1.20.x 分支移植"），
4.x 的纬度/太阳/半球模型完全没实现。GUI 的"纬度刻度"也是自造的 `|z|=scale/2 → 90°` 折返，两边都不对应。

## 改法

- 新增 `src/SolarModel.cs`：等价 TFC 4.x 的 `SolarCalculator`（纬度三角波 → 太阳赤纬/时角 → 天顶角 → 太阳时），
  连 `org.joml.Math.cosFromSin` 的 `±√(1−sin²)` 近似路径都照抄，避免末尾舍入差异。
- `ClimateModel` 增加 `Worldgen` 维度：`LatitudeTerm(z)` 按模式选公式；`CalcDailyTemperature(z, ticks, daysInMonth)`
  按模式选"只看小时"或"太阳时"。海拔修正两边相同，未改。
- `ClimateProfile`（年温包络）：纬度项按模式算；TFC 模式下日内项随纬度变化，改为按 z 现算（每小时一次，成本可忽略）。
- GUI：`CanvasView.LatitudeDegAt` 按模式给纬度——TFC 用 `SolarCalculator.getLatitude` 的弧度换度（带南北符号），
  TFG 用原来的折返映射；纬度刻度线改为在视图内**扫描求交点**（新模式不再是线性映射，解析反解会有多解）。
- CLI `--info` 多打一行「气候模型: ...」，一眼能看出当前用的哪套。

## 验证

1. **TFG 与改动前逐位一致**：用 `git worktree` 取出改动前的 HEAD 编译，两边 `--selftest --tfg`
   7 个采样点（含 y=64/70/120/20/−20 与 z=0/40/−1234/999/500/−300）年温包络与均值全部相同。
2. **自洽**：`--selftest` 在两种模式下都验证「`ClimateProfile` 预计算包络 == 逐小时暴力扫描」，7/7 通过。
3. **与 Java 参考实现逐行对拍**（`tmp/jref`，用 JDK 25 跑 `TerraFirmaCraft-NeoForge-1.21.1-4.1.2.jar` 的
   `Helpers.triangle` 与 `SolarCalculator`，`net.minecraft.util.Mth` 用 stub 提供官方映射名字）：

   ```
   lat4,0,9.000000        (TFC 4.x 纬度项)
   lat4,10000,0.000000
   lat4,30000,-18.000000
   latTfg,0,15.000000     (TFG 纬度项)
   latTfg,30000,18.000000
   solarLat,0,0.785398    (45°)
   solarLat,30000,-1.570796  (-90°)
   sdt,...                (太阳时，48 组)
   ```

   C# 输出 **75/75 行与 Java 完全一致**，只有一处极地退化情形差 1 个单位
   （`z=−10000, fy=0.5, fd=0.1` 太阳时 5999 vs 6000，占一天 1/24000，对温度影响约 2e-5 ℃）。

4. GUI 截图：`tmp/shots/clim-tfc.png`（TFC 模式，z=20000 → 中心纬度 −45.0°，与 `getLatitude` 一致）、
   `tmp/shots/clim-tfg.png`（TFG 模式，同一 z → 折返显示 0.0°，赤道线在中心）。

## 影响面

- 温度 / 降水 / 气候（Köppen）三个筛选图层、点击气泡的「年温范围 / 年均温 / 冬季表现」数值都会变
  （TFC 模式变化明显：同一 z 的年温差从 TFG 的 ~34 ℃ 量级降到 ~22 ℃ 量级）；
- **群系分布不受影响**：世界生成的群系用的是 region 阶段的 `point.temperature` 噪声，与运行期气候模型无关，
  v1.2.0 的 100% 群系对拍结论依然成立。

## 交付

- 版本 1.2.3 → **1.2.4**（csproj / 窗口标题 / README）
- `publish/TfcViewerGui-v1.2.4-win-x64/TfcViewerGui.exe`
- `publish/TfcViewerGui_win-x64_v1.2.4.zip`
