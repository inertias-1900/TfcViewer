using TfcViewer.Core;
using TfcViewer.Noise;
using TfcViewer.World.Layer;
using TfcViewer.World.River;

namespace TfcViewer.World.Region;

// TFG（TerraFirmaGreg，TFC 3.2.28 fork + 移植自 TFC 4.1.x）版本的 RegionTask。
// TfgChooseBiomes：ChooseBiomes（TFC 4.2.x）的 TFG 回退实现，以 .pi-tmp/javap_tfgcb.txt
// （TFGChooseBiomesTask 的 javap -c 字节码）为唯一权威逐条核对，不猜测。
// 与 4.2 版的主要差异（均出自字节码实测）：
//  1. 无 rift 分支（无 RIFT_VALLEY / RIFT_LAKE，无 DistanceToEdge/Divergence 判断）；
//  2. 无 river-valley 分支（无 RIVER_VALLEY）；
//  3. mountain 分支只有 coastalMountain 二分，无火山子分支（无 ICE_SHEET_VOLCANIC_* 等），
//     无 Divergence/Collisional 分支；暖端兜底为随机数组（MOUNTAIN/OCEANIC_MOUNTAIN_ALTITUDE_BIOMES），
//     coastal 阈值 +2/+6/+10（基数 -16+0.006*rain），非 coastal 先判 temp<max（基数 -14+0.006*rain）
//     再 +4/+10（注意：与 4.2 的 +4/+8/+11 不同）；
//  4. 无 barrierIsland 分支（无 BARRIER_ISLAND/VOLCANIC_ARC 数组）；
//  5. ocean 分支读 baseOceanDepth —— C# 里存该值的是 point.DistanceToLand（AnnotateBaseLandHeight 的 BFS 深度），
//     不是 point.OceanDepth（那是 4.2 遗留的大陆阶段分级，TFG 的 AddContinents 根本不写它）。
//     <3 → OCEAN；>9 → DEEP_OCEAN_TRENCH；<5 或 DistanceToEdge<2 → DEEP_OCEAN；否则 MID_DEPTH_OCEAN_BIOMES 随机；
//     无 volcanic/atoll/ridge 的 OCEANIC_VOLCANIC_ARC / OCEAN_ATOLLS / OCEAN_RIDGE / DEEP_OCEAN_ATOLLS 分支；
//  6. 数组全部按 TFGChooseBiomesTask.<clinit> 实测顺序照抄（见各字段）；
//  7. hotspot/低雨/StoneCircles/badlands/火山冰盖/karst/SaltMarsh 段与 4.2 逻辑相同，仅层常量换 TfgLayers
//     （getHotSpotBiome 等辅助方法经字节码核对与 4.2 一致，原样复制，常量换 TfgLayers）；
//  8. 结尾 lake 映射与 ToRenderId 第二遍为按任务要求补充：字节码 apply 本体在 SaltMarsh 分支后直接 return，
//     无 lake 处理、无第二遍循环（未验证项，见报告）。补充理由：层 id 是 TFG 的 0..108，渲染/查询用 TFC 4.2
//     名字表 id，必须经 TfgLayers.ToRenderId 映射；lake 旗由 TfgAddRiversAndLakes.PlaceLakeNear 置位。
/// <summary>TfgChooseBiomes（TFG 版，对应 TFC 4.1.x 回退逻辑）</summary>
public sealed class TfgChooseBiomes : RegionTask
{
    public static readonly TfgChooseBiomes Instance = new();
    private TfgChooseBiomes() { }

    private static readonly int[] MOUNTAIN_ALTITUDE_BIOMES = {
        TfgLayers.MOUNTAINS, TfgLayers.MOUNTAINS, TfgLayers.MOUNTAINS, TfgLayers.OLD_MOUNTAINS, TfgLayers.OLD_MOUNTAINS, TfgLayers.PLATEAU, TfgLayers.HIGHLANDS,
    };
    private static readonly int[] OCEANIC_MOUNTAIN_ALTITUDE_BIOMES = {
        TfgLayers.VOLCANIC_MOUNTAINS, TfgLayers.VOLCANIC_OCEANIC_MOUNTAINS, TfgLayers.VOLCANIC_OCEANIC_MOUNTAINS, TfgLayers.OCEANIC_MOUNTAINS, TfgLayers.OCEANIC_MOUNTAINS, TfgLayers.ROLLING_HILLS,
    };
    private static readonly int[][] ALTITUDE_BIOMES = {
        new[]{TfgLayers.PLAINS, TfgLayers.PLAINS, TfgLayers.HILLS, TfgLayers.HILLS, TfgLayers.ROLLING_HILLS, TfgLayers.LOW_CANYONS, TfgLayers.LOWLANDS, TfgLayers.LOWLANDS},
        new[]{TfgLayers.PLAINS, TfgLayers.HILLS, TfgLayers.ROLLING_HILLS, TfgLayers.ROLLING_HILLS, TfgLayers.ROLLING_HILLS, TfgLayers.HIGHLANDS, TfgLayers.BUTTES, TfgLayers.MESAS, TfgLayers.BADLANDS, TfgLayers.PLATEAU_WIDE, TfgLayers.CANYONS, TfgLayers.CANYONS, TfgLayers.LOW_CANYONS},
        new[]{TfgLayers.HIGHLANDS, TfgLayers.HIGHLANDS, TfgLayers.HIGHLANDS, TfgLayers.HIGHLANDS, TfgLayers.ROLLING_HILLS, TfgLayers.ROLLING_HILLS, TfgLayers.BADLANDS, TfgLayers.BADLANDS, TfgLayers.STAIR_STEP_CANYONS, TfgLayers.PLATEAU, TfgLayers.PLATEAU, TfgLayers.PLATEAU, TfgLayers.PLATEAU_WIDE, TfgLayers.OLD_MOUNTAINS, TfgLayers.OLD_MOUNTAINS, TfgLayers.OLD_MOUNTAINS, TfgLayers.OLD_MOUNTAINS},
    };
    private static readonly int[][] ICE_SHEET_ALTITUDE_BIOMES = {
        new[]{TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET_TUYAS},
        new[]{TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET_TUYAS, TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET_TUYAS},
        new[]{TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET, TfgLayers.ICE_SHEET_TUYAS, TfgLayers.ICE_SHEET_TUYAS, TfgLayers.ICE_SHEET_MOUNTAINS, TfgLayers.ICE_SHEET_MOUNTAINS},
    };
    private static readonly int[][] PALEO_ICE_SHEET_ALTITUDE_BIOMES = {
        new[]{TfgLayers.PATTERNED_GROUND, TfgLayers.INVERTED_PATTERNED_GROUND, TfgLayers.KNOB_AND_KETTLE, TfgLayers.KNOB_AND_KETTLE, TfgLayers.KNOB_AND_KETTLE, TfgLayers.DRUMLINS, TfgLayers.TUYAS, TfgLayers.LOWLANDS, TfgLayers.LOWLANDS},
        new[]{TfgLayers.PATTERNED_GROUND, TfgLayers.KNOB_AND_KETTLE, TfgLayers.DRUMLINS, TfgLayers.DRUMLINS, TfgLayers.DRUMLINS, TfgLayers.DRUMLINS, TfgLayers.TUYAS, TfgLayers.TUYAS},
        new[]{TfgLayers.DRUMLINS, TfgLayers.DRUMLINS, TfgLayers.DRUMLINS, TfgLayers.BADLANDS, TfgLayers.BADLANDS, TfgLayers.PLATEAU, TfgLayers.PLATEAU, TfgLayers.PLATEAU, TfgLayers.PLATEAU_WIDE, TfgLayers.ICE_SHEET_MOUNTAINS},
    };
    private static readonly int[][] DESERT_ALTITUDE_BIOMES = {
        new[]{TfgLayers.BUTTES, TfgLayers.GRASSY_DUNES, TfgLayers.DUNE_SEA, TfgLayers.DUNE_SEA, TfgLayers.DUNE_SEA, TfgLayers.SALT_FLATS, TfgLayers.SALT_FLATS},
        new[]{TfgLayers.DUNE_SEA, TfgLayers.BUTTES, TfgLayers.BUTTES, TfgLayers.HOODOOS, TfgLayers.MESAS, TfgLayers.MESAS, TfgLayers.STAIR_STEP_CANYONS, TfgLayers.BADLANDS, TfgLayers.PLATEAU, TfgLayers.CANYONS, TfgLayers.WHORLED_CANYONS},
        new[]{TfgLayers.HOODOOS, TfgLayers.MESAS, TfgLayers.STAIR_STEP_CANYONS, TfgLayers.STAIR_STEP_CANYONS, TfgLayers.ROCKY_PLATEAU, TfgLayers.ROCKY_PLATEAU, TfgLayers.OLD_MOUNTAINS, TfgLayers.OLD_MOUNTAINS, TfgLayers.OLD_MOUNTAINS, TfgLayers.WHORLED_CANYONS},
    };
    private static readonly int[][] SEMI_ARID_ALTITUDE_BIOMES = {
        new[]{TfgLayers.PLAINS, TfgLayers.HILLS, TfgLayers.HILLS, TfgLayers.GRASSY_DUNES, TfgLayers.GRASSY_DUNES, TfgLayers.GRASSY_DUNES, TfgLayers.GRASSY_DUNES, TfgLayers.LOW_CANYONS, TfgLayers.LOWLANDS, TfgLayers.LOWLANDS, TfgLayers.MUD_FLATS},
        new[]{TfgLayers.PLAINS, TfgLayers.HILLS, TfgLayers.ROLLING_HILLS, TfgLayers.ROLLING_HILLS, TfgLayers.HIGHLANDS, TfgLayers.HIGHLANDS, TfgLayers.BADLANDS, TfgLayers.BADLANDS, TfgLayers.PLATEAU_WIDE, TfgLayers.CANYONS, TfgLayers.LOW_CANYONS, TfgLayers.WHORLED_CANYONS, TfgLayers.BUTTES, TfgLayers.MESAS, TfgLayers.MESAS, TfgLayers.HOODOOS},
        new[]{TfgLayers.HIGHLANDS, TfgLayers.HIGHLANDS, TfgLayers.MESAS, TfgLayers.HOODOOS, TfgLayers.ROLLING_HILLS, TfgLayers.ROLLING_HILLS, TfgLayers.BADLANDS, TfgLayers.BADLANDS, TfgLayers.PLATEAU_WIDE, TfgLayers.ROCKY_PLATEAU, TfgLayers.STAIR_STEP_CANYONS, TfgLayers.STAIR_STEP_CANYONS, TfgLayers.OLD_MOUNTAINS, TfgLayers.OLD_MOUNTAINS, TfgLayers.WHORLED_CANYONS},
    };
    private static readonly int[] KNOB_AND_KETTLE_BIOMES = { TfgLayers.KNOB_AND_KETTLE, TfgLayers.PATTERNED_GROUND, TfgLayers.INVERTED_PATTERNED_GROUND };
    /// <summary>诊断：最近一次 ChooseBiomes 取的 rngSeed/climateSeed（仅供 --dump-points 对照）</summary>
    public static long LastRngSeed, LastClimateSeed;

    private static readonly int[] ISLAND_BIOMES = { TfgLayers.PLAINS, TfgLayers.HILLS, TfgLayers.ROLLING_HILLS, TfgLayers.VOLCANIC_OCEANIC_MOUNTAINS, TfgLayers.VOLCANIC_OCEANIC_MOUNTAINS, TfgLayers.GUANO_ISLAND };
    private static readonly int[] MID_DEPTH_OCEAN_BIOMES = { TfgLayers.DEEP_OCEAN, TfgLayers.OCEAN, TfgLayers.OCEAN, TfgLayers.OCEAN_REEF, TfgLayers.OCEAN_REEF, TfgLayers.OCEAN_REEF };

    /// <summary>诊断用：ChooseBiomes 之前的整表快照 + 区域引用（反解 rngSeed 用）</summary>
    public static Region.RegionPoint[]? Snapshot;
    public static Region? SnapshotRegion;
    public static bool ForceSeeds;
    public static long ForcedRngSeed, ForcedClimateSeed;

    public void Apply(RegionGenerator.Context context)
    {
        var region = context.Region;
        if (Snapshot == null && Environment.GetEnvironmentVariable("TFC_SNAPSHOT") == "1")
        {
            Snapshot = region.SnapshotPoints();
            SnapshotRegion = region;
        }
        ApplyCore(region, context.Generator, context.Random);
    }

    /// <summary>核心逻辑（与 Apply 相同，随机源/生成器显式传入以便反解时注入种子）</summary>
    public void ApplyCore(Region region, RegionGenerator generator, RandomSource randomIn)
    {
        var blobArea = generator.BiomeArea;
        long rngDrawn = randomIn.NextLong();
        long climateDrawn = randomIn.NextLong();
        long rngSeed = ForceSeeds ? ForcedRngSeed : rngDrawn;
        long climateSeed = ForceSeeds ? ForcedClimateSeed : climateDrawn;
        LastRngSeed = rngSeed; LastClimateSeed = climateSeed; // 诊断用（--dump-points 导出）

        if (LastArray != null) System.Array.Clear(LastArray, 0, LastArray.Length);
        foreach (var point in region.Points())
        {
            _curIndex = point.Index;
            int areaSeed = blobArea.Get(point.X, point.Z);
            if (point.Island)
            {
                point.Biome = RandomSeededFrom(rngSeed, areaSeed, ISLAND_BIOMES);
            }
            else if (point.Mountain)
            {
                float temp = point.Temperature;
                if (point.CoastalMountain)
                {
                    float maxIceSheetTemp = -16f + 0.006f * point.Rainfall;
                    if (temp < maxIceSheetTemp + 2) point.Biome = TfgLayers.ICE_SHEET_OCEANIC_MOUNTAINS;
                    else if (temp < maxIceSheetTemp + 6) point.Biome = TfgLayers.GLACIATED_OCEANIC_MOUNTAINS;
                    else if (temp < maxIceSheetTemp + 10) point.Biome = TfgLayers.GLACIALLY_CARVED_OCEANIC_MOUNTAINS;
                    else point.Biome = RandomSeededFrom(rngSeed, areaSeed, OCEANIC_MOUNTAIN_ALTITUDE_BIOMES);
                }
                else
                {
                    float maxIceSheetTemp = -14f + 0.006f * point.Rainfall;
                    if (temp < maxIceSheetTemp) point.Biome = TfgLayers.ICE_SHEET_MOUNTAINS;
                    else if (temp < maxIceSheetTemp + 4) point.Biome = TfgLayers.GLACIATED_MOUNTAINS;
                    else if (temp < maxIceSheetTemp + 10) point.Biome = TfgLayers.GLACIALLY_CARVED_MOUNTAINS;
                    else point.Biome = RandomSeededFrom(rngSeed, areaSeed, MOUNTAIN_ALTITUDE_BIOMES);
                }
            }
            else if (point.Land)
            {
                float rain = point.Rainfall;
                float maxIceSheetTemp = -17f + 0.006f * rain;
                float temp = point.Temperature;
                if (temp < maxIceSheetTemp)
                {
                    int biome = RandomSeededFrom(rngSeed, areaSeed, ICE_SHEET_ALTITUDE_BIOMES[point.DiscreteBiomeAltitude]);
                    if (point.DistanceToOcean < 3 && TfgLayers.IsFlatIceSheet(biome))
                    {
                        biome = TfgLayers.ICE_SHEET_OCEANIC;
                    }
                    point.Biome = biome;
                }
                else if (temp < maxIceSheetTemp + 1)
                {
                    point.Biome = TfgLayers.ICE_SHEET_EDGE;
                }
                else if (temp < maxIceSheetTemp + 2.5)
                {
                    point.Biome = RandomSeededFrom(rngSeed, areaSeed, KNOB_AND_KETTLE_BIOMES);
                }
                else if (temp < maxIceSheetTemp + 6)
                {
                    point.Biome = RandomSeededFrom(rngSeed, areaSeed, PALEO_ICE_SHEET_ALTITUDE_BIOMES[point.DiscreteBiomeAltitude]);
                }
                else if (rain < 60)
                {
                    point.Biome = RandomSeededFrom(rngSeed, areaSeed, DESERT_ALTITUDE_BIOMES[point.DiscreteBiomeAltitude]);
                }
                else if (rain < 155)
                {
                    point.Biome = RandomSeededFrom(rngSeed, areaSeed, SEMI_ARID_ALTITUDE_BIOMES[point.DiscreteBiomeAltitude]);
                }
                else
                {
                    point.Biome = RandomSeededFrom(rngSeed, areaSeed, ALTITUDE_BIOMES[point.DiscreteBiomeAltitude]);
                }
            }
            else if (point.DistanceToLand < 3)
            {
                point.Biome = TfgLayers.OCEAN;
            }
            else if (point.DistanceToLand > 9)
            {
                point.Biome = TfgLayers.DEEP_OCEAN_TRENCH;
            }
            else if (point.DistanceToLand >= 5 || point.DistanceToEdge < 2)
            {
                point.Biome = TfgLayers.DEEP_OCEAN;
            }
            else
            {
                point.Biome = RandomSeededFrom(rngSeed, areaSeed, MID_DEPTH_OCEAN_BIOMES);
            }

            sbyte age = point.HotSpotAge;
            if (age > 0)
            {
                if (age == 4 && (point.Biome == TfgLayers.OCEAN || point.Biome == TfgLayers.DEEP_OCEAN || point.Biome == TfgLayers.OCEAN_REEF || point.Biome == TfgLayers.DEEP_OCEAN_TRENCH))
                {
                    point.Biome = TfgLayers.SUNKEN_SHIELD_VOLCANO;
                }
                else
                {
                    point.Biome = GetHotSpotBiome(point.HotSpotAge);
                }
            }

            float minRainForLowFreshWaterBiomes = 90f + Mth.FloorMod(areaSeed ^ climateSeed, 40);
            float rainfall = point.Rainfall;
            float temperature = point.Temperature;
            if (rainfall < minRainForLowFreshWaterBiomes)
            {
                if (rainfall <= 55)
                {
                    if (point.Biome == TfgLayers.LOWLANDS || point.Biome == TfgLayers.LOW_CANYONS) point.Biome = TfgLayers.SALT_FLATS;
                    else if (point.Biome == TfgLayers.HILLS || point.Biome == TfgLayers.ROLLING_HILLS || point.Biome == TfgLayers.PLATEAU) point.Biome = TfgLayers.DUNE_SEA;
                }
            }
            if (rainfall < 145 && (point.Biome == TfgLayers.PATTERNED_GROUND || point.Biome == TfgLayers.INVERTED_PATTERNED_GROUND)) point.Biome = TfgLayers.STONE_CIRCLES;

            float maxRainfallForBadlands = 420f + Mth.FloorMod(areaSeed ^ climateSeed, 40);
            if (rainfall > maxRainfallForBadlands)
            {
                if (point.Biome == TfgLayers.BADLANDS) point.Biome = TfgLayers.HIGHLANDS;
            }

            float maxIceSheetTemp2 = -14f + 0.006f * rainfall;
            if (point.Land && temperature < maxIceSheetTemp2)
            {
                int biome = point.Biome;
                if (biome == TfgLayers.ACTIVE_SHIELD_VOLCANO || biome == TfgLayers.DORMANT_SHIELD_VOLCANO || biome == TfgLayers.EXTINCT_SHIELD_VOLCANO) point.Biome = TfgLayers.ICE_SHEET_SHIELD_VOLCANO;
            }
            else if (temperature < maxIceSheetTemp2 + 4f)
            {
                int biome = point.Biome;
                if (biome == TfgLayers.ACTIVE_SHIELD_VOLCANO || biome == TfgLayers.DORMANT_SHIELD_VOLCANO || biome == TfgLayers.EXTINCT_SHIELD_VOLCANO) point.Biome = TfgLayers.GLACIATED_SHIELD_VOLCANO;
            }

            if (point.IsSurfaceRockKarst)
            {
                if (rainfall > 375)
                {
                    if (rainfall > 425 && rainfall + 10 * temperature > 500)
                    {
                        point.Biome = GetTowerKarstBiome(point.Biome);
                    }
                    else if (temperature > 9)
                    {
                        point.Biome = GetShilinBiome(point.Biome);
                    }
                    else if (temperature < 0)
                    {
                        point.Biome = GetBurrenBiome(point.Biome);
                    }
                    else
                    {
                        point.Biome = GetDolineBiome(point.Biome);
                    }
                }
                else if (rainfall > 250)
                {
                    point.Biome = temperature > 5 ? GetCenoteBiome(point.Biome) : GetDolineBiome(point.Biome);
                }
            }

            if (point.DistanceToOcean <= 2 && point.Biome == TfgLayers.LOWLANDS && point.Rainfall > 220 && point.Temperature > 18)
            {
                point.Biome = TfgLayers.SALT_MARSH;
            }
        }
        _curIndex = -1;
        // 字节码 TFGChooseBiomesTask.apply 在 SaltMarsh 分支后直接 return：
        // **没有** lake 映射、**没有** ToRenderId 第二遍循环。point.Biome 保持 TFG 层 id（0..108）。
        // 渲染时再由渲染路径按名字映射到 TFC 颜色表（见 BiomeColor）。
    }

    private static int GetHotSpotBiome(int age)
    {
        if (age == 4) return TfgLayers.ANCIENT_SHIELD_VOLCANO;
        if (age == 3) return TfgLayers.EXTINCT_SHIELD_VOLCANO;
        if (age == 2) return TfgLayers.DORMANT_SHIELD_VOLCANO;
        if (age == 1) return TfgLayers.ACTIVE_SHIELD_VOLCANO;
        return TfgLayers.PLAINS;
    }

    private static int GetTowerKarstBiome(int biome)
    {
        if (biome == TfgLayers.SALT_MARSH) return TfgLayers.TOWER_KARST_BAY;
        else if (biome == TfgLayers.LOWLANDS) return TfgLayers.TOWER_KARST_LAKE;
        else if (biome == TfgLayers.PLAINS || biome == TfgLayers.LOW_CANYONS) return TfgLayers.TOWER_KARST_PLAINS;
        else if (biome == TfgLayers.CANYONS) return TfgLayers.TOWER_KARST_CANYONS;
        else if (biome == TfgLayers.HILLS || biome == TfgLayers.ROLLING_HILLS || biome == TfgLayers.BADLANDS) return TfgLayers.TOWER_KARST_HILLS;
        else if (biome == TfgLayers.HIGHLANDS) return TfgLayers.TOWER_KARST_HIGHLANDS;
        else if (biome == TfgLayers.PLATEAU || biome == TfgLayers.PLATEAU_WIDE) return TfgLayers.EXTREME_DOLINE_PLATEAU;
        else if (biome == TfgLayers.OLD_MOUNTAINS || biome == TfgLayers.MOUNTAINS || biome == TfgLayers.OCEANIC_MOUNTAINS) return TfgLayers.EXTREME_DOLINE_MOUNTAINS;
        else return biome;
    }

    private static int GetShilinBiome(int biome)
    {
        if (biome == TfgLayers.PLAINS) return TfgLayers.SHILIN_PLAINS;
        if (biome == TfgLayers.CANYONS) return TfgLayers.SHILIN_CANYONS;
        if (biome == TfgLayers.ROLLING_HILLS || biome == TfgLayers.BADLANDS) return TfgLayers.SHILIN_HILLS;
        if (biome == TfgLayers.PLATEAU || biome == TfgLayers.PLATEAU_WIDE) return TfgLayers.SHILIN_PLATEAU;
        if (biome == TfgLayers.HIGHLANDS) return TfgLayers.SHILIN_HIGHLANDS;
        return biome;
    }

    private static int GetBurrenBiome(int biome)
    {
        if (biome == TfgLayers.PLAINS || biome == TfgLayers.CANYONS) return TfgLayers.BURREN_PLAINS;
        if (biome == TfgLayers.BADLANDS || biome == TfgLayers.HILLS || biome == TfgLayers.ROLLING_HILLS) return TfgLayers.BURREN_BADLANDS;
        if (biome == TfgLayers.DRUMLINS) return TfgLayers.BURREN_ROCHE_MOUTONEE;
        if (biome == TfgLayers.HIGHLANDS) return TfgLayers.BURREN_BADLANDS_TALL;
        if (biome == TfgLayers.PLATEAU || biome == TfgLayers.PLATEAU_WIDE) return TfgLayers.BURREN_PLATEAU;
        return biome;
    }

    private static int GetDolineBiome(int biome)
    {
        if (biome == TfgLayers.CANYONS) return TfgLayers.DOLINE_CANYONS;
        else if (biome == TfgLayers.PLAINS || biome == TfgLayers.LOW_CANYONS) return TfgLayers.DOLINE_PLAINS;
        else if (biome == TfgLayers.HILLS) return TfgLayers.DOLINE_HILLS;
        else if (biome == TfgLayers.ROLLING_HILLS) return TfgLayers.DOLINE_ROLLING_HILLS;
        else if (biome == TfgLayers.HIGHLANDS) return TfgLayers.DOLINE_HIGHLANDS;
        else if (biome == TfgLayers.PLATEAU || biome == TfgLayers.PLATEAU_WIDE) return TfgLayers.DOLINE_PLATEAU;
        return biome;
    }

    private static int GetCenoteBiome(int biome)
    {
        if (biome == TfgLayers.CANYONS) return TfgLayers.CENOTE_CANYONS;
        else if (biome == TfgLayers.PLAINS || biome == TfgLayers.LOW_CANYONS) return TfgLayers.CENOTE_PLAINS;
        else if (biome == TfgLayers.HILLS) return TfgLayers.CENOTE_HILLS;
        else if (biome == TfgLayers.ROLLING_HILLS) return TfgLayers.CENOTE_ROLLING_HILLS;
        else if (biome == TfgLayers.HIGHLANDS) return TfgLayers.CENOTE_HIGHLANDS;
        else if (biome == TfgLayers.PLATEAU || biome == TfgLayers.PLATEAU_WIDE) return TfgLayers.CENOTE_PLATEAU;
        return biome;
    }

    /// <summary>诊断用：记录每个点实际用到的选择数组与基准群系（反解 rngSeed 用）</summary>
    public static int[]?[]? LastArray;
    public static int[]? LastBaseBiome;
    private static int _curIndex = -1;

    private static int RandomSeededFrom(long rngSeed, int areaSeed, int[] choices)
    {
        if (LastArray != null && _curIndex >= 0 && _curIndex < LastArray.Length) LastArray[_curIndex] = choices;
        return choices[Mth.FloorMod(rngSeed ^ areaSeed, choices.Length)];
    }
}

// TfgAddRiversAndLakes：与 AddRiversAndLakes（RegionTasks.cs 1107-1322 行）逻辑完全等价，仅 id 替换。
// 核对结论（javap 直接 diff：tfgcore 的 TFGAddRiversAndLakes vs tfc121 的 AddRiversAndLakes）：
// 结构、常量（RIVER_LENGTH/RIVER_DEPTH/RIVER_FEATHER）、随机消费顺序完全一致；仅有三处命名级差异——
//  1. 层类 TFGLayers ↔ TFCLayers（仅 placeLakeNear 的 hasLake/lakeFor 两处调用）；
//  2. RegionHelpers.points/atOffset（mixin 桥接）↔ region 直接调用；
//  3. placeLakeNear 用 Region.maybeAt ↔ Region.at（两者在 C# 版都对应可空的 region.At，已判空，等价）。
// 注意：C# 版 AddRiversAndLakes.PlaceLakeNear 为移植改写（SetLake 置旗 + rainfall，不做 hasLake/lakeFor 映射，
// 此时 Biome 恒为 0，TFG/TFC 字节码的 hasLake(0) 均为 false 即 dormant），此处照抄 C# 版保持行为一致，
// 以便 TfgChooseBiomes 的 Lake→LakeFor 映射能起作用。C# 版内无 TFCLayers 常量，故无可替换项，逐字照抄仅改类名。
/// <summary>TfgAddRiversAndLakes（TFG 版，与 AddRiversAndLakes 逻辑等价）</summary>
public sealed class TfgAddRiversAndLakes : RegionTask
{
    public static readonly TfgAddRiversAndLakes Instance = new();
    private TfgAddRiversAndLakes() { }

    public const float RIVER_LENGTH = 2.7f;
    public const int RIVER_DEPTH = 17;
    public const float RIVER_FEATHER = 0.8f;

    public void Apply(RegionGenerator.Context context)
    {
        if (Environment.GetEnvironmentVariable("TFC_NO_RIVER") != null) return; // 临时禁用
        var region = context.Region;
        var random = context.Random;

        if (Environment.GetEnvironmentVariable("TFC_RIVER_TRACE") != null)
        {
            Console.Error.WriteLine($"RTR region=({region.MinX},{region.MinZ})-({region.MaxX},{region.MaxZ}) size=({region.SizeX},{region.SizeZ})");
        }

        var riverGenerator = new RegionRiverGenerator(region);
        CreateInitialDrains(context, region, riverGenerator);

        if (Environment.GetEnvironmentVariable("TFC_DEBUG_RIVER") != null)
        {
            Console.Error.WriteLine($"[RIVER-DBG] After CreateInitialDrains: builder count = {riverGenerator.BuilderCount}");
        }

        var rivers = riverGenerator.Build(e => new RiverEdge(e, random));

        region.SetRivers(rivers);
        if (rivers.Count > 0)
        {
            AnnotateRiverGridScale(region, random, rivers);
        }

        if (Environment.GetEnvironmentVariable("TFC_TASK_LOG") != null)
        {
            var probe = RandomSourceDump.TryClone(random);
            Console.Error.WriteLine($"[TASK] TfgAddRiversAndLakes done: rivers={rivers.Count} probeNextLong={probe!.NextLong()} probeNextInt13={probe.NextInt(13)}");
        }
    }

    private void CreateInitialDrains(RegionGenerator.Context context, Region region, RegionRiverGenerator riverGenerator)
    {
        foreach (var point in region.Points())
        {
            if (point.Shore)
            {
                float bestAngle = FindBestStartingAngle(region, context.Random, point.Index);
                if (!float.IsNaN(bestAngle))
                {
                    long riverSeed = context.Random.NextLong();
                    var rng = new XoroshiroRandomSource(riverSeed);
                    riverGenerator.Add(new RiverGen.Builder(rng, point.X + 0.5f, point.Z + 0.5f, bestAngle, RIVER_LENGTH, RIVER_DEPTH, RIVER_FEATHER));
                    // Java: point.setRiver() —— 建好 builder 后置 river 旗（漏了这句会导致 river 全 false）
                    point.SetRiver();
                }
            }
        }
    }

    private float FindBestStartingAngle(Region region, RandomSource random, int index)
    {
        float bestDistanceMetric = float.Epsilon; // 等价 Java Float.MIN_VALUE（最小正数）！不是 float.MinValue（最负数）
        int bestDistanceCount = 0;
        float bestAngle = float.NaN;

        for (int dirX = -1; dirX <= 1; dirX++)
        {
            for (int dirZ = -1; dirZ <= 1; dirZ++)
            {
                if (dirX == 0 && dirZ == 0) continue;

                var dirPoint = region.AtOffset(index, 4 * dirX, 4 * dirZ);
                if (dirPoint != null && dirPoint.Land)
                {
                    float dirDistanceMetric = dirPoint.DistanceToOcean - Math.Abs(dirX) - Math.Abs(dirZ);
                    if (dirDistanceMetric > bestDistanceMetric || (dirDistanceMetric == bestDistanceMetric && random.NextInt(1 + bestDistanceCount) == 0))
                    {
                        if (dirDistanceMetric > bestDistanceMetric)
                        {
                            bestDistanceMetric = dirDistanceMetric;
                            bestDistanceCount = 0;
                        }
                        bestDistanceCount += 1;
                        bestAngle = (float)Math.Atan2(dirZ, dirX);
                    }
                }
            }
        }
        if (!float.IsNaN(bestAngle))
        {
            bestAngle += random.NextFloat() * 0.2f - 0.1f;
        }
        return bestAngle;
    }

    private void AnnotateRiverGridScale(Region region, RandomSource random, List<RiverEdge> rivers)
    {
        var sourceVertexToEdge = new Dictionary<RiverGen.Vertex, RiverEdge>();
        foreach (var edge in rivers)
        {
            sourceVertexToEdge[edge.Source] = edge;
        }

        foreach (var edge in rivers)
        {
            edge.LinkToDrain(sourceVertexToEdge.GetValueOrDefault(edge.Drain));
        }

        foreach (var edge in rivers)
        {
            if (!edge.SourceEdge)
            {
                int width = RiverEdge.MIN_WIDTH;
                var e = edge;
                while (e != null)
                {
                    e.Width = Math.Max(e.Width, width);
                    e = e.DrainEdge;
                    width = Math.Min(width + 2, RiverEdge.MAX_WIDTH);
                }
            }
        }

        foreach (var edge in rivers)
        {
            // TFG annotateRiver: if (edge.sourceEdge() || random.nextInt(3) != 0) continue;
            // 之后只有 4 次 placeLakeNear —— TFG **没有** TFC 4.2 的 annotateRiverGridScale 分支。
            if (edge.SourceEdge || random.NextInt(3) != 0) continue;
            PlaceLakeNear(region, edge, 1, 1);
            PlaceLakeNear(region, edge, -1, 1);
            PlaceLakeNear(region, edge, 1, -1);
            PlaceLakeNear(region, edge, -1, -1);
        }
    }

    private void PlaceLakeNear(Region region, RiverEdge edge, int offsetX, int offsetZ)
    {
        int gridX = (int)(edge.Source.x + 0.3f * offsetX);
        int gridZ = (int)(edge.Source.y + 0.3f * offsetZ);

        var point = region.At(gridX, gridZ);
        // Java: if (point != null && land && distanceToOcean>=2 && distanceToEdge>=2 && TFGLayers.hasLake(biome))
        // —— hasLake 是门槛条件之一，且 biome/rainfall 两处改动都在它**内部**（早先把 rainfall 放在外面，多上调了 36 个点）。
        if (point != null && point.Land && point.DistanceToOcean >= 2 && point.DistanceToEdge >= 2 && TfgLayers.HasLake(point.Biome))
        {
            point.Biome = TfgLayers.LakeFor(point.Biome);
            point.Rainfall += 0.09f * (500f - point.Rainfall);
        }
    }

    private sealed class RegionRiverGenerator : RiverGen.MultiParallelBuilder
    {
        private readonly Region region;

        public RegionRiverGenerator(Region region)
        {
            this.region = region;
        }

        protected override bool IsLegal(RiverGen.Vertex prev, RiverGen.Vertex vertex)
        {
            var prevPoint = Vertex2Point(prev);
            var newPoint = Vertex2Point(vertex);
            return newPoint != null && prevPoint != null
                && newPoint.Land
                && newPoint.DistanceToOcean >= prevPoint.DistanceToOcean
                && newPoint.DistanceToOcean >= Math.Min(3, prev.distance / 2);
        }

        private Region.RegionPoint? Vertex2Point(RiverGen.Vertex vertex)
        {
            int gridX = (int)Math.Floor(vertex.x + 0.5);
            int gridZ = (int)Math.Floor(vertex.y + 0.5);
            return region.At(gridX, gridZ);
        }
    }
}
