using TfcViewer.Core;
using TfcViewer.Noise;

namespace TfcViewer.World.Region;

// TFG（TerraFirmaGreg，TFC 3.2.28 fork + 移植自 TFC 4.1.x）的 region 阶段任务。
// 权威来源：.pi-tmp/javap_tfg/region/ 下的 javap -p -c 输出，逐条对照，不估算：
//   RegionHelpers.txt（84 行）、TFGAddHotspots.txt（258 行）、
//   TFGAnnotateClimate.txt（209 行）、TFGAnnotateDistanceToWestCoast.txt（373 行）。
// 三个任务本身都不写 Biome，故本文件不引用任何层/biome 常量（无 TFCLayers/TfgLayers 需要替换）。
// 噪声一律走 RegionGenerator 现有字段（PlateRegionNoise / HotSpotIntensityNoise / HotSpotAgeNoise /
// TemperatureNoise / RainfallNoise / OceanicInfluenceNoise）——TFG 的 IRegionGenerator 取值器
// （tfg$getPlateRegionNoise 等）在 viewer 里没有对应接口，且本次范围禁止改噪声/生成器接线；
// Cellular2D.Cell 与 TFGCellular2D.TFGCell 的 f1/f2 语义相同，故直接映射（见 TfgRegionHelpers 注释）。

// TFG 的 RegionHelpers 是纯静态工具类，给 3.2.28 fork 的 region 补上 4.1.x 的访问方式。
// 映射依据（RegionHelpers.txt）：
//   atOffset(Region,int,int,int)：localX = dx + index % sizeX，localZ = dz + index / sizeX，
//       越界返回 null，否则 data[localX + sizeX * localZ] —— 与 viewer Region.AtOffset 逐条相同；
//   points(Region)：RegionHelpers$1 是 AbstractIterator，从 index = 0 递增遍历 data[]，跳过 null，
//       到 data.length 结束 —— 与 viewer Region.Points()（for i in 0..data.Length 跳过 null）等价；
//   size(Region)：sizeX * sizeZ —— 即 viewer Region.Size；
//   random(Region,RandomSource)：data[random.nextInt(data.length)] —— 即 viewer Region.Random。
/// <summary>TfgRegionHelpers（对应 TFG RegionHelpers，viewer Region API 的等价封装）</summary>
public static class TfgRegionHelpers
{
    /// <summary>对应 RegionHelpers.atOffset(Region, int, int, int)</summary>
    public static Region.RegionPoint? AtOffset(Region region, int index, int dx, int dz)
        => region.AtOffset(index, dx, dz);

    /// <summary>对应 RegionHelpers.points(Region)（index 升序、跳过 null）</summary>
    public static IEnumerable<Region.RegionPoint> Points(Region region) => region.Points();

    /// <summary>对应 RegionHelpers.size(Region)</summary>
    public static int Size(Region region) => region.Size;

    /// <summary>对应 RegionHelpers.random(Region, RandomSource)</summary>
    public static Region.RegionPoint? Random(Region region, RandomSource random) => region.Random(random);
}

// TfgAddHotspots：以 AddHotspots（RegionTasks.cs 300-360 行）为底稿，按 TFGAddHotspots.txt 修正。
// 与 4.2 版 C# / TFC 4.2 的唯一实质差异（字节码 apply 偏移 32-240）：
//   4.2 版首轮循环有 `if (generator.continentFactor(point) > 0.5f)` 守卫（有限大陆边界衰减），
//   TFG 版**没有**该守卫：直接对每个非 null 点算 plateRegionNoise.cell → |f1-f2| 与
//   hotSpotIntensityNoise.noise(shift(x), shift(z))，命中 intensity > 0.65 且 edgeDist > 0.05 即标记。
// 其余部分（0.65 / 0.15 阈值、age = (byte)(int)hotSpotAgeNoise、age != 4 → setLand、FIFO 扩散、
// 扩散时 age==0 才处理、else 分支 intensity.noise(shift(x)-dx, shift(z)-dz) 且不入队、
// dx 外层 dz 内层）与 4.2 版逐条一致，原样照抄。
/// <summary>TfgAddHotspots（TFG 版，对应 TFC 4.1.x 逻辑：无 continentFactor 守卫）</summary>
public sealed class TfgAddHotspots : RegionTask
{
    public static readonly TfgAddHotspots Instance = new();
    private TfgAddHotspots() { }

    public void Apply(RegionGenerator.Context context)
    {
        var region = context.Region;
        const double threshold = 0.65;
        const double expansionThreshold = 0.15;

        var queue = new LinkedList<int>();

        foreach (var point in TfgRegionHelpers.Points(region))
        {
            // TFG 用自己的 TFGCellular2D plate 噪声（RegionGeneratorMixin: tfg$plateRegionNoise）
            var tfCells = context.Generator.TfgPlateRegionNoise;
            double f1, f2;
            if (tfCells != null)
            {
                var c = tfCells.Cell(point.X, point.Z);
                f1 = c.F1;
                f2 = c.F2;
            }
            else
            {
                var c = context.Generator.PlateRegionNoise.GetCell(point.X, point.Z);
                f1 = c.f1;
                f2 = c.f2;
            }
            double edgeDistance = Math.Abs(f1 - f2);

            double intensity = context.Generator.HotSpotIntensityNoise.Noise(Shift(point.X), Shift(point.Z));
            if (intensity > threshold && edgeDistance > 0.05)
            {
                sbyte age = (sbyte)(int)context.Generator.HotSpotAgeNoise.Noise(Shift(point.X), Shift(point.Z));
                point.HotSpotAge = age;
                if (age != 4) point.SetLand();
                queue.AddLast(point.Index);
            }
        }

        while (queue.Count > 0)
        {
            int index = queue.First.Value;
            queue.RemoveFirst();
            sbyte lastAge = region.AtIndex(index).HotSpotAge;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    var next = TfgRegionHelpers.AtOffset(region, index, dx, dz);
                    if (next != null && next.HotSpotAge == 0)
                    {
                        if (context.Generator.HotSpotIntensityNoise.Noise(Shift(next.X), Shift(next.Z)) > expansionThreshold)
                        {
                            queue.AddLast(next.Index);
                            next.HotSpotAge = lastAge;
                            if (lastAge != 4) next.SetLand();
                        }
                        else if (!next.Land && context.Generator.HotSpotIntensityNoise.Noise(Shift(next.X) - dx, Shift(next.Z) - dz) > expansionThreshold)
                        {
                            next.HotSpotAge = lastAge;
                            if (lastAge != 4) next.SetLand();
                        }
                    }
                }
            }
        }
    }

    private static double Shift(int point) => point + 0.5;
}

// TfgAnnotateClimate：以 AnnotateClimate（RegionTasks.cs 990-1036 行）为底稿，按 TFGAnnotateClimate.txt 修正。
// 与 4.2 版 C# 的实质差异（字节码 apply 只到偏移 313 就 return，之后没有代码）：
//   1. TFG **不写** point.RainfallVariance（4.2 版有两处：首轮 ClampedMap(DistanceToWestCoast + varianceNoise, 0, 80, -1, 1)
//      与尾部的 edgeBiasScale/Clamp 二次修正），TFG 的 apply 里完全没有 RainfallVariance 字段访问；
//   2. 因此也不消费 RainfallVarianceNoise（噪声序列不受影响，但字段值保持默认 0）；
//   3. land 点有 Java assert（distanceToOcean >= 0）——javap 的 $assertionsDisabled 分支在生产构建里为 true
//      （断言关闭），此处仅留注释，不引入运行时检查；
//   4. 环境温度/降雨偏移、bias（= min(ClampedMap(distanceToEdge,2,6,0,1), ClampedMap(distanceToOcean,2,6,0,1))）、
//      biasTargetTemperature/biasTargetRainfall、oceanicInfluence → tempDelta、rainDelta = ClampedMap(Δtemp,-2,2,0,0.25)、
//      最后 Mth.clamp(lerp(rainDelta, rainfall, biasTargetRainfall), 0, 500) 与 4.2 版逐条一致，原样照抄。
/// <summary>TfgAnnotateClimate（TFG 版：不写 RainfallVariance）</summary>
public sealed class TfgAnnotateClimate : RegionTask
{
    public static readonly TfgAnnotateClimate Instance = new();
    private TfgAnnotateClimate() { }

    public void Apply(RegionGenerator.Context context)
    {
        foreach (var point in TfgRegionHelpers.Points(context.Region))
        {
            int x = point.X;
            int z = point.Z;

            point.Temperature = (float)context.Generator.TemperatureNoise.Noise(x, z);
            point.Rainfall = (float)context.Generator.RainfallNoise.Noise(x, z);

            // Java: assert !point.land() || point.distanceToOcean >= 0（生产构建断言关闭，此处不校验）
            float bias;
            if (point.Land)
            {
                float potentialBias = Mth.ClampedMap(point.DistanceToEdge, 2f, 6f, 0f, 1f);
                float oceanProximityBias = Mth.ClampedMap(point.DistanceToOcean, 2f, 6f, 0f, 1f);
                bias = Math.Min(potentialBias, oceanProximityBias);
            }
            else
            {
                bias = 0;
            }

            float biasTargetTemperature = Mth.Lerp(bias, 5f, point.Temperature);
            float biasTargetRainfall = Mth.Lerp(bias, Math.Min(point.Rainfall + 350f, 500f), point.Rainfall);

            float tempDelta = (float)Mth.ClampedMap(context.Generator.OceanicInfluenceNoise.Noise(x, z), -0.8f, 0.9f, -0.07f, 0.23f);
            float oldTemp = point.Temperature;
            point.Temperature = Mth.Lerp(tempDelta, oldTemp, biasTargetTemperature);

            float rainDelta = (float)Mth.ClampedMap(point.Temperature - oldTemp, -2f, 2f, 0f, 0.25f);
            point.Rainfall = Math.Clamp(Mth.Lerp(rainDelta, point.Rainfall, biasTargetRainfall), 0f, 500f);
        }
    }
}

// TfgAnnotateDistanceToWestCoast：逐条核对 TFGAnnotateDistanceToWestCoast.txt 后确认与
// AnnotateDistanceToWestCoast（RegionTasks.cs 548-643 行）逻辑完全一致——级数相同的两段：
//   第一段（偏移 0-382）：按 x 外层/z 内层（index = x + sizeX * z）逐点；
//     x==0 → 0；左邻为 null → land ? (byte)(25 + distanceToOcean) : 0；
//     !land → max(左邻-2, 0)；否则 function = |f*z - f*floor(f*z+0.75)| - 1（f = 128/(2*temperatureScale)），
//     start = -2 + (function > 0.1 ? 1 : 0)、end = 2 - (function < -0.1 ? 1 : 0)，
//     sum（邻居为 null 时用左邻值）→ (byte)(ceil(sum / (1 + end - start)) + 1)；
//   第二段（偏移 385-676）：BitSet(size) + FIFO，种子为所有 land 点，出队点 lastDistance 与 40 比较得 ±1，
//     邻居 distanceToWestCoast == 0 时若未探索则赋值并入队，无论如何 set 已探索。
// 唯一实现层差异：TFG 走 RegionHelpers.atOffset / Region.maybeAt / RegionHelpers.size（mixin 桥接），
// viewer 直接有 region.AtOffset / region.At / region.Size，语义相同。故此处照抄 C# 版结构，
// 仅把 atOffset 调用换成 TfgRegionHelpers.AtOffset、BitSet 换成等价的 bool[]。
/// <summary>TfgAnnotateDistanceToWestCoast（TFG 版，与 4.2 版逻辑等价）</summary>
public sealed class TfgAnnotateDistanceToWestCoast : RegionTask
{
    public static readonly TfgAnnotateDistanceToWestCoast Instance = new();
    private TfgAnnotateDistanceToWestCoast() { }

    public void Apply(RegionGenerator.Context context)
    {
        var region = context.Region;

        for (int x = 0; x < region.SizeX; x++)
        {
            for (int z = 0; z < region.SizeZ; z++)
            {
                int index = x + region.SizeX * z;
                var point = region.AtIndex(index);
                if (point != null)
                {
                    if (x == 0)
                    {
                        point.DistanceToWestCoast = 0;
                    }
                    else
                    {
                        var lastCenterPoint = region.AtIndex(index - 1);
                        if (lastCenterPoint == null)
                        {
                            point.DistanceToWestCoast = point.Land ? (sbyte)(25 + point.DistanceToOcean) : (sbyte)0;
                        }
                        else
                        {
                            int lastCenterVal = lastCenterPoint.DistanceToWestCoast;
                            if (!point.Land)
                            {
                                point.DistanceToWestCoast = (sbyte)Math.Max(lastCenterVal - 2, 0);
                            }
                            else
                            {
                                int sum = 0;
                                float scale = context.Generator.Settings.TemperatureScale;
                                float frequency = Units.GRID_WIDTH_IN_BLOCK / (2f * scale);
                                float function = Math.Abs(4f * frequency * point.Z - 4f * Mth.Floor(frequency * point.Z + 0.75f)) - 1f;
                                int start = -2 + (function > 0.1 ? 1 : 0);
                                int end = 2 - (function < -0.1 ? 1 : 0);
                                for (int dz = start; dz <= end; dz++)
                                {
                                    var lastPoint = TfgRegionHelpers.AtOffset(region, point.Index, -1, dz);
                                    sum += lastPoint != null ? lastPoint.DistanceToWestCoast : lastCenterVal;
                                }
                                point.DistanceToWestCoast = (sbyte)(Mth.Ceil(sum / (1f + end - start)) + 1);
                            }
                        }
                    }
                }
            }
        }

        // Java: BitSet(RegionHelpers.size(region))，只 get/set，用 bool[] 等价实现
        var explored = new bool[TfgRegionHelpers.Size(region)];
        var queue = new LinkedList<int>();

        for (int x = 0; x < region.SizeX; x++)
        {
            for (int z = 0; z < region.SizeZ; z++)
            {
                int index = x + region.SizeX * z;
                // Java: region.maybeAt(x + region.minX(), z + region.minZ())
                var point = region.At(x + region.MinX, z + region.MinZ);
                if (point != null && point.Land)
                {
                    explored[index] = true;
                    queue.AddLast(index);
                }
            }
        }

        while (queue.Count > 0)
        {
            int last = queue.First.Value;
            queue.RemoveFirst();
            var lastPoint = region.AtIndex(last);
            if (lastPoint != null)
            {
                int lastDistance = lastPoint.DistanceToWestCoast;
                int nextDistance = lastDistance + (lastDistance > 40 ? -1 : 1);

                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        var point = TfgRegionHelpers.AtOffset(region, last, dx, dz);
                        if (point != null && point.DistanceToWestCoast == 0)
                        {
                            if (!explored[point.Index])
                            {
                                point.DistanceToWestCoast = (sbyte)nextDistance;
                                queue.AddLast(point.Index);
                            }
                            explored[point.Index] = true;
                        }
                    }
                }
            }
        }
    }
}
