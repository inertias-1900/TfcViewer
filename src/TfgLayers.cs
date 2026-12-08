using TfcViewer.Core;
using TfcViewer.World.Region;

namespace TfcViewer.World.Layer;

/// <summary>
/// TerraFirmaGreg（群峦格雷，TFC 3.2.28 fork + 移植自 TFC 4.1.x 的 overworld 世界生成）层链。
/// id 顺序取自 TFG jar 的 TFGLayers.&lt;clinit&gt; 中 register() 的调用顺序（0..108）。
/// 与 TFC 4.2.x（<see cref="TFCLayers"/>）相比：少了 atoll/rift/arc/collisional 等 16 个层，
/// shoreFor/lakeFor 映射也不同 —— 因此需要独立常量与独立层实现。
/// </summary>
public static class TfgLayers
{
    // ---- 109 个层 id（顺序 = TFGLayers 注册顺序，全部来自字节码实测） ----
    public const int DEEP_OCEAN_TRENCH = 0;
    public const int DEEP_OCEAN = 1;
    public const int OCEAN = 2;
    public const int OCEAN_REEF = 3;
    public const int PLAINS = 4;
    public const int HILLS = 5;
    public const int LOWLANDS = 6;
    public const int SALT_MARSH = 7;
    public const int LOW_CANYONS = 8;
    public const int ROLLING_HILLS = 9;
    public const int HIGHLANDS = 10;
    public const int BADLANDS = 11;
    public const int PLATEAU = 12;
    public const int PLATEAU_WIDE = 13;
    public const int CANYONS = 14;
    public const int MOUNTAINS = 15;
    public const int OLD_MOUNTAINS = 16;
    public const int OCEANIC_MOUNTAINS = 17;
    public const int VOLCANIC_MOUNTAINS = 18;
    public const int VOLCANIC_OCEANIC_MOUNTAINS = 19;
    public const int GUANO_ISLAND = 20;
    public const int SHORE = 21;
    public const int TIDAL_FLATS = 22;
    public const int SEA_STACKS = 23;
    public const int TERRACE_UPPER = 24;
    public const int TERRACE_LOWER = 25;
    public const int SETBACK_CLIFFS = 26;
    public const int COASTAL_DUNES = 27;
    public const int ROCKY_SHORES = 28;
    public const int EMBAYMENTS = 29;
    public const int LAKE = 30;
    public const int RIVER = 31;
    public const int MOUNTAIN_LAKE = 32;
    public const int OLD_MOUNTAIN_LAKE = 33;
    public const int OCEANIC_MOUNTAIN_LAKE = 34;
    public const int VOLCANIC_MOUNTAIN_LAKE = 35;
    public const int VOLCANIC_OCEANIC_MOUNTAIN_LAKE = 36;
    public const int PLATEAU_LAKE = 37;
    public const int MUD_FLATS = 38;
    public const int SALT_FLATS = 39;
    public const int DUNE_SEA = 40;
    public const int GRASSY_DUNES = 41;
    public const int WHORLED_CANYONS = 42;
    public const int STAIR_STEP_CANYONS = 43;
    public const int MESAS = 44;
    public const int BUTTES = 45;
    public const int HOODOOS = 46;
    public const int ROCKY_PLATEAU = 47;
    public const int TOWER_KARST_PLAINS = 48;
    public const int TOWER_KARST_CANYONS = 49;
    public const int TOWER_KARST_HILLS = 50;
    public const int TOWER_KARST_HIGHLANDS = 51;
    public const int TOWER_KARST_LAKE = 52;
    public const int TOWER_KARST_BAY = 53;
    public const int BURREN_PLATEAU = 54;
    public const int BURREN_BADLANDS = 55;
    public const int BURREN_BADLANDS_TALL = 56;
    public const int BURREN_PLAINS = 57;
    public const int BURREN_ROCHE_MOUTONEE = 58;
    public const int SHILIN_PLAINS = 59;
    public const int SHILIN_CANYONS = 60;
    public const int SHILIN_HILLS = 61;
    public const int SHILIN_HIGHLANDS = 62;
    public const int SHILIN_PLATEAU = 63;
    public const int DOLINE_PLAINS = 64;
    public const int DOLINE_HILLS = 65;
    public const int DOLINE_ROLLING_HILLS = 66;
    public const int DOLINE_HIGHLANDS = 67;
    public const int DOLINE_PLATEAU = 68;
    public const int DOLINE_CANYONS = 69;
    public const int CENOTE_PLAINS = 70;
    public const int CENOTE_HILLS = 71;
    public const int CENOTE_ROLLING_HILLS = 72;
    public const int CENOTE_CANYONS = 73;
    public const int CENOTE_HIGHLANDS = 74;
    public const int CENOTE_PLATEAU = 75;
    public const int EXTREME_DOLINE_PLATEAU = 76;
    public const int EXTREME_DOLINE_MOUNTAINS = 77;
    public const int ACTIVE_SHIELD_VOLCANO = 78;
    public const int DORMANT_SHIELD_VOLCANO = 79;
    public const int EXTINCT_SHIELD_VOLCANO = 80;
    public const int ANCIENT_SHIELD_VOLCANO = 81;
    public const int SUNKEN_SHIELD_VOLCANO = 82;
    public const int SHIELD_VOLCANO_SHORE = 83;
    public const int OLD_SHIELD_VOLCANO_SHORE = 84;
    public const int ICE_SHEET = 85;
    public const int ICE_SHEET_MOUNTAINS = 86;
    public const int ICE_SHEET_OCEANIC_MOUNTAINS = 87;
    public const int ICE_SHEET_SHIELD_VOLCANO = 88;
    public const int ICE_SHEET_TUYAS = 89;
    public const int SUBGLACIAL_LAKE = 90;
    public const int ICE_SHEET_EDGE = 91;
    public const int ICE_SHEET_TUYAS_EDGE = 92;
    public const int ICE_SHEET_MOUNTAINS_EDGE = 93;
    public const int ICE_SHEET_OCEANIC_MOUNTAINS_EDGE = 94;
    public const int MELTWATER_LAKE = 95;
    public const int ICE_SHEET_OCEANIC = 96;
    public const int ICE_SHEET_SHORE = 97;
    public const int GLACIATED_MOUNTAINS = 98;
    public const int GLACIATED_OCEANIC_MOUNTAINS = 99;
    public const int GLACIATED_SHIELD_VOLCANO = 100;
    public const int GLACIALLY_CARVED_MOUNTAINS = 101;
    public const int GLACIALLY_CARVED_OCEANIC_MOUNTAINS = 102;
    public const int DRUMLINS = 103;
    public const int TUYAS = 104;
    public const int KNOB_AND_KETTLE = 105;
    public const int PATTERNED_GROUND = 106;
    public const int INVERTED_PATTERNED_GROUND = 107;
    public const int STONE_CIRCLES = 108;

    public const int Count = 109;

    /// <summary>层 id → biome 路径（不含命名空间，与 TFGBiomes 字段同名小写）</summary>
    public static readonly string[] Names =
    {
        "deep_ocean_trench", "deep_ocean", "ocean", "ocean_reef", "plains", "hills", "lowlands", "salt_marsh",
        "low_canyons", "rolling_hills", "highlands", "badlands", "plateau", "plateau_wide", "canyons", "mountains",
        "old_mountains", "oceanic_mountains", "volcanic_mountains", "volcanic_oceanic_mountains", "guano_island", "shore",
        "tidal_flats", "sea_stacks", "terrace_upper", "terrace_lower", "setback_cliffs", "coastal_dunes", "rocky_shores",
        "embayments", "lake", "river", "mountain_lake", "old_mountain_lake", "oceanic_mountain_lake",
        "volcanic_mountain_lake", "volcanic_oceanic_mountain_lake", "plateau_lake", "mud_flats", "salt_flats", "dune_sea",
        "grassy_dunes", "whorled_canyons", "stair_step_canyons", "mesas", "buttes", "hoodoos", "rocky_plateau",
        "tower_karst_plains", "tower_karst_canyons", "tower_karst_hills", "tower_karst_highlands", "tower_karst_lake",
        "tower_karst_bay", "burren_plateau", "burren_badlands", "burren_badlands_tall", "burren_plains",
        "burren_roche_moutonee", "shilin_plains", "shilin_canyons", "shilin_hills", "shilin_highlands", "shilin_plateau",
        "doline_plains", "doline_hills", "doline_rolling_hills", "doline_highlands", "doline_plateau", "doline_canyons",
        "cenote_plains", "cenote_hills", "cenote_rolling_hills", "cenote_canyons", "cenote_highlands", "cenote_plateau",
        "extreme_doline_plateau", "extreme_doline_mountains", "active_shield_volcano", "dormant_shield_volcano",
        "extinct_shield_volcano", "ancient_shield_volcano", "sunken_shield_volcano", "shield_volcano_shore",
        "old_shield_volcano_shore", "ice_sheet", "ice_sheet_mountains", "ice_sheet_oceanic_mountains",
        "ice_sheet_shield_volcano", "ice_sheet_tuyas", "subglacial_lake", "ice_sheet_edge", "ice_sheet_tuyas_edge",
        "ice_sheet_mountains_edge", "ice_sheet_oceanic_mountains_edge", "meltwater_lake", "ice_sheet_oceanic",
        "ice_sheet_shore", "glaciated_mountains", "glaciated_oceanic_mountains", "glaciated_shield_volcano",
        "glacially_carved_mountains", "glacially_carved_oceanic_mountains", "drumlins", "tuyas", "knob_and_kettle",
        "patterned_ground", "inverted_patterned_ground", "stone_circles",
    };

    public static string GetName(int id) => "tfc:" + Names[id];

    /// <summary>TFG 层 id → 渲染用 id（TFC 4.2.x 名字表里同名的 id）</summary>
    public static int ToRenderId(int id)
    {
        int mapped = TFCLayers.IdOf(GetName(id));
        return mapped >= 0 ? mapped : id;
    }

    // ---- 判定（全部按 TFGLayers 字节码逐条还原） ----

    /// <summary>
    /// 群系是否有河流（等价 BiomeExtension.hasRivers()，即 TFGBiomes 注册时**未**调 .noRivers() 的群系）。
    /// 取自 TFGBiomes 字节码逐行核对：与 TFC 4.2.x 的 <see cref="TFCLayers2.HasRivers"/> 名单不同——
    /// TFG 把 4 个 ocean/deep_ocean/trench/reef 和**全部** lake 都标了 noRivers，TFC 没有。
    /// RIVER 自己也未调 .noRivers()（hasRivers()=true），但层链不会产出 RIVER，故不影响。
    /// </summary>
    public static bool HasRivers(int v)
        => !(v == DEEP_OCEAN_TRENCH || v == DEEP_OCEAN || v == OCEAN || v == OCEAN_REEF
             || v == SHORE || v == TIDAL_FLATS || v == SEA_STACKS
             || v == TERRACE_UPPER || v == TERRACE_LOWER || v == SETBACK_CLIFFS
             || v == COASTAL_DUNES || v == ROCKY_SHORES || v == EMBAYMENTS
             || v == LAKE || v == MOUNTAIN_LAKE || v == OLD_MOUNTAIN_LAKE
             || v == OCEANIC_MOUNTAIN_LAKE || v == VOLCANIC_MOUNTAIN_LAKE
             || v == VOLCANIC_OCEANIC_MOUNTAIN_LAKE || v == PLATEAU_LAKE
             || v == SUBGLACIAL_LAKE || v == MELTWATER_LAKE);
    public static bool IsOcean(int v)
        => v == OCEAN || v == DEEP_OCEAN || v == DEEP_OCEAN_TRENCH || v == OCEAN_REEF;

    public static bool IsFlats(int v) => v == MUD_FLATS || v == SALT_FLATS;

    public static bool IsFlatIceSheet(int v) => v == ICE_SHEET || v == ICE_SHEET_TUYAS || v == SUBGLACIAL_LAKE;

    public static bool IsMountains(int v)
        => v == MOUNTAINS || v == OCEANIC_MOUNTAINS || v == OLD_MOUNTAINS || v == VOLCANIC_MOUNTAINS || v == VOLCANIC_OCEANIC_MOUNTAINS;

    public static bool IsLow(int v)
        => v == PLAINS || v == HILLS || v == LOW_CANYONS || v == LOWLANDS || v == SALT_MARSH || v == MUD_FLATS || v == SALT_FLATS || v == DUNE_SEA;

    public static bool HasShore(int v)
        => !(v == LOW_CANYONS || v == CANYONS || v == OCEANIC_MOUNTAINS || v == VOLCANIC_OCEANIC_MOUNTAINS
             || v == TOWER_KARST_BAY || v == SUNKEN_SHIELD_VOLCANO || v == GLACIALLY_CARVED_OCEANIC_MOUNTAINS
             || v == GLACIATED_OCEANIC_MOUNTAINS || v == ICE_SHEET_OCEANIC_MOUNTAINS_EDGE
             || v == ICE_SHEET_SHIELD_VOLCANO || v == GLACIATED_SHIELD_VOLCANO || v == GUANO_ISLAND);

    public static bool HasLake(int v)
        => !(IsOcean(v) || v == BADLANDS || v == ACTIVE_SHIELD_VOLCANO || v == DORMANT_SHIELD_VOLCANO
             || v == EXTINCT_SHIELD_VOLCANO || v == ANCIENT_SHIELD_VOLCANO || v == ICE_SHEET_MOUNTAINS
             || v == ICE_SHEET_MOUNTAINS_EDGE || v == ICE_SHEET_OCEANIC_MOUNTAINS
             || v == ICE_SHEET_OCEANIC_MOUNTAINS_EDGE || v == ICE_SHEET_SHIELD_VOLCANO || v == ICE_SHEET_SHORE
             || v == GLACIATED_SHIELD_VOLCANO || v == GLACIATED_MOUNTAINS || v == GLACIATED_OCEANIC_MOUNTAINS
             || v == GLACIALLY_CARVED_MOUNTAINS || v == GLACIALLY_CARVED_OCEANIC_MOUNTAINS);

    public static int ShoreFor(int v)
    {
        if (v == LOWLANDS || v == SALT_MARSH) return SALT_MARSH;
        if (v == MOUNTAINS) return OCEANIC_MOUNTAINS;
        if (v == VOLCANIC_MOUNTAINS) return VOLCANIC_OCEANIC_MOUNTAINS;
        if (v == TOWER_KARST_LAKE) return TOWER_KARST_BAY;
        if (v == ACTIVE_SHIELD_VOLCANO) return SHIELD_VOLCANO_SHORE;
        if (v == DORMANT_SHIELD_VOLCANO || v == EXTINCT_SHIELD_VOLCANO || v == ANCIENT_SHIELD_VOLCANO) return OLD_SHIELD_VOLCANO_SHORE;
        if (IsFlatIceSheet(v) || v == ICE_SHEET_EDGE || v == ICE_SHEET_OCEANIC) return ICE_SHEET_SHORE;
        if (v == ICE_SHEET_OCEANIC_MOUNTAINS) return ICE_SHEET_OCEANIC_MOUNTAINS_EDGE;
        if (v == GLACIALLY_CARVED_OCEANIC_MOUNTAINS || v == GLACIALLY_CARVED_MOUNTAINS) return GLACIATED_OCEANIC_MOUNTAINS;
        if (v == OLD_MOUNTAINS || v == EXTREME_DOLINE_MOUNTAINS) return TERRACE_LOWER;
        if (v == PLATEAU || v == EXTREME_DOLINE_PLATEAU || v == BURREN_PLATEAU || v == SHILIN_PLATEAU) return SEA_STACKS;
        if (v == PLATEAU_WIDE || v == ROCKY_PLATEAU || v == DOLINE_PLATEAU) return SETBACK_CLIFFS;
        if (v == HIGHLANDS || v == CENOTE_HIGHLANDS || v == DOLINE_HIGHLANDS || v == SHILIN_HIGHLANDS || v == TOWER_KARST_HIGHLANDS) return ROCKY_SHORES;
        if (v == ROLLING_HILLS || v == DOLINE_ROLLING_HILLS || v == CENOTE_ROLLING_HILLS) return EMBAYMENTS;
        if (v == HILLS || v == CENOTE_HILLS || v == DOLINE_HILLS || v == SHILIN_HILLS || v == TOWER_KARST_HILLS
            || v == GRASSY_DUNES || v == DUNE_SEA) return COASTAL_DUNES;
        return TIDAL_FLATS;
    }

    public static int LakeFor(int v)
    {
        if (v == MOUNTAINS) return MOUNTAIN_LAKE;
        if (v == VOLCANIC_MOUNTAINS) return VOLCANIC_MOUNTAIN_LAKE;
        if (v == OLD_MOUNTAINS) return OLD_MOUNTAIN_LAKE;
        if (v == OCEANIC_MOUNTAINS) return OCEANIC_MOUNTAIN_LAKE;
        if (v == VOLCANIC_OCEANIC_MOUNTAINS) return VOLCANIC_OCEANIC_MOUNTAIN_LAKE;
        if (v == PLATEAU) return PLATEAU_LAKE;
        if (IsFlatIceSheet(v)) return SUBGLACIAL_LAKE;
        if (v == ICE_SHEET_EDGE) return MELTWATER_LAKE;
        return LAKE;
    }

    // ---- TFG 的四个替换层 ----

    /// <summary>TFGRegionEdgeBiomeLayer（与 TFC 4.2 的 RegionEdgeBiomeLayer 同构，无 RIVER_VALLEY 分支）</summary>
    public static Area.Factory RegionEdgeBiome(long seed, Area.Factory prev)
        => LayerHelpers.Adjacent(seed, prev, (ctx, area, north, east, south, west, center) =>
        {
            bool M(Func<int, bool> p) => p(north) || p(east) || p(south) || p(west);

            if (IsLow(center))
            {
                if (M(IsOcean) && M(IsMountains)) return OCEANIC_MOUNTAINS;
                else if (M(IsOcean) && M(v => v == LOWLANDS)) return SALT_MARSH;
            }
            if (IsFlats(center))
            {
                if (M(IsOcean) && M(IsFlats)) return CANYONS;
            }
            if (center == PLATEAU || center == BADLANDS)
            {
                if (M(v => v == LOW_CANYONS || v == LOWLANDS)) return HILLS;
                else if (M(v => v == PLAINS || v == HILLS)) return ROLLING_HILLS;
            }
            else if (IsMountains(center))
            {
                if (M(IsLow)) return ROLLING_HILLS;
            }
            else if (center == LOWLANDS || center == LOW_CANYONS)
            {
                if (M(v => v == PLATEAU || v == BADLANDS)) return HILLS;
                else if (M(IsMountains)) return ROLLING_HILLS;
            }
            else if (center == PLAINS || center == HILLS)
            {
                if (M(v => v == PLATEAU || v == BADLANDS)) return HILLS;
                else if (M(IsMountains)) return ROLLING_HILLS;
            }
            else if (center == DEEP_OCEAN_TRENCH)
            {
                if (M(v => !IsOcean(v))) return OCEAN;
            }
            return center;
        });

    /// <summary>TFGShoreLayer</summary>
    public static Area.Factory Shore(long seed, Area.Factory prev)
        => LayerHelpers.Adjacent(seed, prev, (ctx, area, north, east, south, west, center) =>
        {
            bool M(Func<int, bool> p) => p(north) || p(east) || p(south) || p(west);
            if (!IsOcean(center) && HasShore(center) && M(IsOcean)) return ShoreFor(center);
            return center;
        });

    /// <summary>TFGMoreShoresLayer（注意：条件是 center != OCEAN，与 4.2 的 MoreShoresLayer 不同）</summary>
    public static Area.Factory MoreShores(long seed, Area.Factory prev)
        => LayerHelpers.Adjacent(seed, prev, (ctx, area, north, east, south, west, center) =>
        {
            bool M(Func<int, bool> p) => p(north) || p(east) || p(south) || p(west);
            if (center != OCEAN)
            {
                if (M(v => v == TERRACE_LOWER)) return TERRACE_UPPER;
                if (M(v => v == SEA_STACKS)) return SEA_STACKS;
                if (M(v => v == TIDAL_FLATS || v == SHORE)) return SHORE;
                if (M(v => v == COASTAL_DUNES)) return COASTAL_DUNES;
                if (M(v => v == SETBACK_CLIFFS)) return SETBACK_CLIFFS;
                if (M(v => v == ROCKY_SHORES)) return ROCKY_SHORES;
                if (M(v => v == EMBAYMENTS)) return EMBAYMENTS;
            }
            return center;
        });

    /// <summary>TFGIceSheetEdgeLayer</summary>
    public static Area.Factory IceSheetEdge(long seed, Area.Factory prev)
        => LayerHelpers.Adjacent(seed, prev, (ctx, area, north, east, south, west, center) =>
        {
            bool M(Func<int, bool> p) => p(north) || p(east) || p(south) || p(west);
            bool MIn(params int[] ids) => M(v => Array.IndexOf(ids, v) >= 0);

            if (center == KNOB_AND_KETTLE || center == PATTERNED_GROUND || center == INVERTED_PATTERNED_GROUND || center == STONE_CIRCLES)
            {
                if (M(v => v == ICE_SHEET_TUYAS)) return ICE_SHEET_TUYAS_EDGE;
                if (M(IsFlatIceSheet)) return ICE_SHEET_EDGE;
            }
            if (center == ICE_SHEET_OCEANIC_MOUNTAINS && M(IsNotIceSheet)) return ICE_SHEET_OCEANIC_MOUNTAINS_EDGE;
            if (center == ICE_SHEET_MOUNTAINS && M(IsNotIceSheet)) return ICE_SHEET_MOUNTAINS_EDGE;
            if (center == ICE_SHEET_EDGE && MIn(ICE_SHEET_MOUNTAINS, ICE_SHEET_MOUNTAINS_EDGE, ICE_SHEET_OCEANIC_MOUNTAINS, ICE_SHEET_OCEANIC))
                return KNOB_AND_KETTLE;
            if (center == LAKE && M(IsFlatIceSheet)
                && !MIn(ICE_SHEET_MOUNTAINS, ICE_SHEET_MOUNTAINS_EDGE, ICE_SHEET_OCEANIC_MOUNTAINS, ICE_SHEET_OCEANIC))
                return SUBGLACIAL_LAKE;
            if (IsFlatIceSheet(center) && M(v => v == MELTWATER_LAKE) && M(IsNotIceSheet))
                return SUBGLACIAL_LAKE;
            if (IsFlatIceSheet(center) && MIn(OCEAN, OCEAN_REEF, DEEP_OCEAN, DEEP_OCEAN_TRENCH, ICE_SHEET_SHORE))
                return ICE_SHEET_OCEANIC;
            if (IsNotIceSheetOrGlaciated(center))
            {
                if (M(v => v == GLACIATED_MOUNTAINS)) return GLACIALLY_CARVED_MOUNTAINS;
                else if (M(v => v == GLACIATED_OCEANIC_MOUNTAINS)) return GLACIALLY_CARVED_OCEANIC_MOUNTAINS;
            }
            if ((center == PLATEAU || center == BADLANDS || center == BURREN_BADLANDS || center == BURREN_BADLANDS_TALL)
                && M(v => v == ICE_SHEET_OCEANIC_MOUNTAINS_EDGE))
                return GLACIATED_OCEANIC_MOUNTAINS;
            if ((center == ICE_SHEET || center == ICE_SHEET_TUYAS) && M(v => v == ICE_SHEET_OCEANIC_MOUNTAINS_EDGE))
                return ICE_SHEET_OCEANIC;
            if (center == ICE_SHEET_MOUNTAINS && M(v => v == ICE_SHEET_OCEANIC_MOUNTAINS_EDGE))
                return ICE_SHEET_OCEANIC_MOUNTAINS;
            return center;
        });

    public static bool IsNotIceSheet(int v)
        => v != ICE_SHEET && v != ICE_SHEET_TUYAS && v != SUBGLACIAL_LAKE && v != ICE_SHEET_MOUNTAINS && v != ICE_SHEET_OCEANIC_MOUNTAINS;

    public static bool IsNotIceSheetOrGlaciated(int v)
        => IsNotIceSheet(v) && v != GLACIATED_MOUNTAINS && v != GLACIATED_OCEANIC_MOUNTAINS;

    /// <summary>TFGLayers.createRegionBiomeLayer（顺序与 seed 消费完全按字节码）</summary>
    public static Area.Factory CreateRegionBiomeLayer(RegionGenerator generator, Seed seed)
    {
        var regionLayer = new RegionLayer(generator).Apply(seed.Next());
        Area.Factory layer = RegionBiomeLayer.Apply(regionLayer);

        layer = RegionEdgeBiome(seed.Next(), layer);
        layer = ZoomLayer.ApplyNormal(seed.Next(), layer);

        layer = Shore(seed.Next(), layer);
        layer = MoreShores(seed.Next(), layer);
        layer = IceSheetEdge(seed.Next(), layer);
        layer = ZoomLayer.ApplyNormal(seed.Next(), layer);
        layer = ZoomLayer.ApplyNormal(seed.Next(), layer);
        layer = ZoomLayer.ApplyNormal(seed.Next(), layer);
        layer = ZoomLayer.ApplyNormal(seed.Next(), layer);

        layer = SmoothLayer.Apply(seed.Next(), layer);
        return layer;
    }

    /// <summary>
    /// 诊断：把 biome 层链在某一 quart 坐标上的每层输出记下来（阶段名 + 值 + 该阶段坐标右移位）。
    /// 安全性：TFC 的 AreaContext.SetSeed(x,z) 使每个坐标的结果只依赖 (x,z) 与该层 seed，
    /// 与访问顺序无关，所以按点重放得到的值与整链渲染时的值一致。
    /// </summary>
    public static List<(string Stage, int Value, int Shift)> TraceBiomeChain(RegionGenerator generator, Seed seed, int qx, int qz)
    {
        var result = new List<(string, int, int)>();
        var typed = new RegionLayer(generator).Apply(seed.Next());
        result.Add(("regionLayer", typed.Get(qx >> 5, qz >> 5).Biome, 5));

        var layer = RegionBiomeLayer.Apply(typed);
        result.Add(("regionBiome", layer().Get(qx >> 5, qz >> 5), 5));

        layer = RegionEdgeBiome(seed.Next(), layer);
        result.Add(("regionEdgeBiome", layer().Get(qx >> 5, qz >> 5), 5));

        layer = ZoomLayer.ApplyNormal(seed.Next(), layer);
        result.Add(("zoom1", layer().Get(qx >> 4, qz >> 4), 4));

        layer = Shore(seed.Next(), layer);
        result.Add(("shore", layer().Get(qx >> 4, qz >> 4), 4));

        layer = MoreShores(seed.Next(), layer);
        result.Add(("moreShores", layer().Get(qx >> 4, qz >> 4), 4));

        layer = IceSheetEdge(seed.Next(), layer);
        result.Add(("iceSheetEdge", layer().Get(qx >> 4, qz >> 4), 4));

        for (int i = 2; i <= 5; i++)
        {
            layer = ZoomLayer.ApplyNormal(seed.Next(), layer);
            int shift = 5 - i;
            result.Add(("zoom" + i, layer().Get(qx >> shift, qz >> shift), shift));
        }

        layer = SmoothLayer.Apply(seed.Next(), layer);
        result.Add(("smooth", layer().Get(qx, qz), 0));
        return result;
    }
}
