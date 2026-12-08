namespace TfcViewer.World.Region;

// TFG（TerraFirmaGreg）region 阶段任务的第二批翻译。
// 权威来源：.pi-tmp/javap_tfg/region/ 下的 javap -p -c 输出，逐条对照，不估算：
//   TFGInitTask.txt（224 行）、TFGAddContinents.txt（88 行）、TFGAddIslands.txt（141 行）、
//   TFGAnnotateDistanceToOcean.txt（172 行）、TFGChooseRocks.txt（183 行）、
//   TFGKarstSurfaceRocks.txt（87 行）；辅助类 RegionHelpers.txt / RegionHelpers$1.txt /
//   RockSettingsHelpers.txt 已逐条对照（映射说明见 TfgRegionHelpers 与各类注释）。
// 底稿：RegionTasks.cs 里的 4.2 版实现（Init / AddContinentsAndSetOceanDepths / AddIslands /
//   AnnotateDistanceToOcean / ChooseRocks / KarstSurfaceRocks），按字节码逐条修正差异。
// 本文件 6 个任务都不写 biome，故不需要 TfgLayers 常量；只依赖 Region/RegionPoint 与
//   Settings.RockLayerSettings（岩石层选择），与 TFG 侧取值路径一致。

/// <summary>TfgInit（TFG 的 Init，对应 net.dries007.tfc.world.region.Init）</summary>
public sealed class TfgInit : RegionTask
{
    public static readonly TfgInit Instance = new();
    private TfgInit() { }

    public void Apply(RegionGenerator.Context context)
    {
        var region = context.Region;
        // Java 用 BitSet(RegionHelpers.size(region)) 存"属于本 cell 的 index"。
        // RegionHelpers.size = sizeX * sizeZ 只算 BitSet 容量，不影响语义；这里用默认容量的 HashSet<int>。
        var cell = new HashSet<int>();

        int minX = int.MaxValue, minZ = int.MaxValue;
        int maxX = int.MinValue, maxZ = int.MinValue;

        // TFGInitTask.apply 33-195：dx/dz 各 0..2*REGION_RADIUS_IN_GRID（含），dx 外层 dz 内层。
        // 注意：TFG 的 fork 里 Units.RegionRadiusInGrid = 100（内联成 sipush 200 / 201），
        // viewer 的 Units 是 TFC 4.1.2 的 101（宽 203）；region 自身尺寸由 viewer Units 决定，
        // 故此处必须用 Units 常量，不能照抄字节码里的 200/201（否则扫描窗口与索引步长会和
        // Region.IndexOf 用的 203 不一致，丢边区点）。
        for (int dx = 0; dx <= 2 * Units.RegionRadiusInGrid; dx++)
        {
            for (int dz = 0; dz <= 2 * Units.RegionRadiusInGrid; dz++)
            {
                int gridX = region.MinX + dx;
                int gridZ = region.MinZ + dz;
                int index = region.IndexOf(gridX, gridZ);
                var otherCell = context.Generator.SampleCell(gridX, gridZ);

                if (otherCell.x == context.RegionCell.x && otherCell.y == context.RegionCell.y)
                {
                    cell.Add(index);
                    if (gridX < minX) minX = gridX;
                    if (gridZ < minZ) minZ = gridZ;
                    if (gridX > maxX) maxX = gridX;
                    if (gridZ > maxZ) maxZ = gridZ;
                }
            }
        }

        int modifiedSizeX = 1 + maxX - minX;
        int modifiedSizeZ = 1 + maxZ - minZ;
        int offsetX = minX - region.MinX;
        int offsetZ = minZ - region.MinZ;
        // TFGInitTask.apply 232-235：sipush 201 == Units.RegionWidthInGrid（= 1 + 2 * REGION_RADIUS）。
        int prevSizeX = Units.RegionWidthInGrid;

        // TFG 调 5 参 setRegionArea(new Point[sizeX * sizeZ], minX, minZ, maxX, maxZ)（数组由 mixin 提供，
        // 内容全是 null，与 viewer 内部自建同尺寸数组等价）。
        region.SetRegionArea(minX, minZ, maxX, maxZ);

        for (int dx = 0; dx < modifiedSizeX; dx++)
        {
            for (int dz = 0; dz < modifiedSizeZ; dz++)
            {
                if (cell.Contains((offsetX + dx) + prevSizeX * (offsetZ + dz)))
                {
                    // region.atInit(x, z)（TFG 版 Region 的方法名）== viewer Region.Init(x, z)
                    region.Init(minX + dx, minZ + dz);
                }
            }
        }
    }
}

/// <summary>TfgAddContinents（TFG 版 AddContinents，只标记陆地，不再算海深）</summary>
public sealed class TfgAddContinents : RegionTask
{
    public static readonly TfgAddContinents Instance = new();
    private TfgAddContinents() { }

    public void Apply(RegionGenerator.Context context)
    {
        // TFGAddContinents.apply 32-84：唯一的判断是 continentNoise > 4.4d → setLand()。
        // 相对 AddContinentsAndSetOceanDepths 少了 finiteWorldMultiplier、AddRiftSeas。
        // 海深：TFG 的 16 个 region 任务里没有任何一个写 point.oceanDepth（已核对 TFGRegionTask 枚举的
        // 全部任务 + su/ 下所有 mixin），oceanDepth 在 TFG 世界里恒为 0，故本任务也不赋值。
        foreach (var point in TfgRegionHelpers.Points(context.Region))
        {
            double continent = context.Generator.ContinentNoise.Noise(point.X, point.Z);
            if (continent > 4.4)
            {
                point.SetLand();
            }
        }
    }
}

/// <summary>TfgAddIslands（TFG 版 AddIslands）</summary>
public sealed class TfgAddIslands : RegionTask
{
    public static readonly TfgAddIslands Instance = new();
    private TfgAddIslands() { }

    public void Apply(RegionGenerator.Context context)
    {
        var region = context.Region;
        var random = context.Random;

        // TFGAddIslands.apply 10-198：attempts < 130 && islands < 15，attempts 每轮必 +1，
        // islands 只在真正种下一座岛时 +1（4.2 版 C# 把两个计数合成一个 for，这里按字节码拆开）。
        for (int attempts = 0, islands = 0; attempts < 130 && islands < 15; attempts++)
        {
            var point = TfgRegionHelpers.Random(region, random);
            if (point == null) continue;
            if (point.Land || point.Shore || point.DistanceToEdge <= 2) continue;

            // 与 4.2 版 C# 的差异（偏移 78-186）：
            //   1. TFG 没有 `continentFactor(point) > 0.5f` 守卫；
            //   2. TFG 没有 `point.distanceToOcean = 1`；
            //   3. TFG 用 maybeAt（= viewer Region.At，越界/未初始化返回 null）；
            //   4. TFG 没有 `point.oceanDepth == 1` 这个 break 条件；
            //   5. TFG 每轮的候选坐标一律取**外层捕获的那个点**（IRegionPoint 在偏移 40-43 捕获一次，
            //      内层只更新 var6 的 point，坐标仍读捕获对象）——即不是 4.2 版那样的逐渐游走，
            //      而是始终在原点 ±3 内抖动。为与 TFG 一致，这里显式保存 originX/originZ。
            int originX = point.X;
            int originZ = point.Z;

            for (int i = 0; i < 12; i++)
            {
                point.SetLand();
                point.SetIsland();
                var next = region.At(
                    originX + random.NextInt(4) - random.NextInt(4),
                    originZ + random.NextInt(4) - random.NextInt(4));
                if (next == null || (next.Land && !next.Island) || next.DistanceToEdge <= 2)
                {
                    break;
                }
                point = next;
            }
            islands += 1;
        }
    }
}

/// <summary>TfgAnnotateDistanceToOcean（TFG 版，与 4.2 版实现逐条一致）</summary>
public sealed class TfgAnnotateDistanceToOcean : RegionTask
{
    public static readonly TfgAnnotateDistanceToOcean Instance = new();
    private TfgAnnotateDistanceToOcean() { }

    public void Apply(RegionGenerator.Context context)
    {
        var region = context.Region;
        // Java: BitSet(RegionHelpers.size) + IntArrayFIFOQueue。HashSet/LinkedList 语义等价
        // （FIFO 队列 + visited 标记，index 为 key）。
        var explored = new HashSet<int>();
        var queue = new LinkedList<int>();

        // 偏移 26-108：points() 跳过 null，故只需要判 !land()。
        foreach (var point in TfgRegionHelpers.Points(region))
        {
            if (!point.Land)
            {
                point.DistanceToOcean = -1;
                queue.AddLast(point.Index);
                explored.Add(point.Index);
            }
        }

        // 偏移 111-283：BFS，dx/dz 各 -1..1，RegionHelpers.atOffset == viewer Region.AtOffset。
        while (queue.Count > 0)
        {
            int last = queue.First.Value;
            queue.RemoveFirst();
            var lastPoint = region.AtIndex(last);
            int nextDistance = lastPoint.DistanceToOcean + 1;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    var point = TfgRegionHelpers.AtOffset(region, last, dx, dz);
                    if (point != null && point.Land && point.DistanceToOcean == 0)
                    {
                        if (!lastPoint.Land && !point.Island)
                        {
                            lastPoint.SetShore();
                        }
                        if (!explored.Contains(point.Index))
                        {
                            point.DistanceToOcean = (sbyte)nextDistance;
                            queue.AddLast(point.Index);
                        }
                        explored.Add(point.Index);
                    }
                }
            }
        }
    }
}

/// <summary>TfgChooseRocks（TFG 版，岩石类型位与 4.2 版实现有一处差异）</summary>
public sealed class TfgChooseRocks : RegionTask
{
    public static readonly TfgChooseRocks Instance = new();
    private TfgChooseRocks() { }

    public void Apply(RegionGenerator.Context context)
    {
        var region = context.Region;
        var rockArea = context.Generator.RockArea;

        // 偏移 19-102：rock = (rockArea.get(x, z) << 2) | findClosestType(region, point, point.index)
        // （低 TYPE_BITS=2 位是岩石类型，高位是层链 uniform 输出）。
        foreach (var point in TfgRegionHelpers.Points(region))
        {
            point.Rock = (rockArea.Get(point.X, point.Z) << RockType.TYPE_BITS)
                | FindClosestType(region, point, point.Index);
        }
    }

    // 偏移 findClosestType 0-158：dx/dz 各 -2..2，dist = |dx| + |dz|，dist < minDist 才考虑；
    // 命中条件只有两条——(island && dist < 4) || hotSpotAge > 0 → VOLCANIC，
    // (mountain || coastalMountain) && dist < 3 → UPLIFT。TFG 版**没有** 4.2 版 C# 里的
    // `|| point.Volcanic` 项（TFGChooseRocks 偏移 81-112 只有 island 与 hotSpotAge 两个分支）。
    private static int FindClosestType(Region region, Region.RegionPoint center, int index)
    {
        int type = center.Land ? RockType.LAND : RockType.OCEAN;
        int minDist = int.MaxValue;

        for (int dx = -2; dx <= 2; dx++)
        {
            for (int dz = -2; dz <= 2; dz++)
            {
                var point = TfgRegionHelpers.AtOffset(region, index, dx, dz);
                int dist = Math.Abs(dx) + Math.Abs(dz);
                if (point != null && dist < minDist)
                {
                    if ((point.Island && dist < 4) || point.HotSpotAge > 0)
                    {
                        type = RockType.VOLCANIC;
                        minDist = dist;
                    }
                    else if ((point.Mountain || point.CoastalMountain) && dist < 3)
                    {
                        type = RockType.UPLIFT;
                        minDist = dist;
                    }
                }
            }
        }
        return type;
    }
}

/// <summary>TfgKarstSurfaceRocks（TFG 版：按岩石名判定喀斯特，而非 RockSettings.karst Optional）</summary>
public sealed class TfgKarstSurfaceRocks : RegionTask
{
    public static readonly TfgKarstSurfaceRocks Instance = new();
    private TfgKarstSurfaceRocks() { }

    public void Apply(RegionGenerator.Context context)
    {
        // TFGKarstSurfaceRocks.apply 13-84：对每个点取 sampleAtLayer(point.rock, 0) 的 RockSettings，
        // 再走 RockSettingsHelpers.isKarst。viewer 的 Generator.GetSurfaceRock 就是
        // Settings.RockLayerSettings.SampleAtLayer(point.Rock, 0)，取值路径相同。
        foreach (var point in TfgRegionHelpers.Points(context.Region))
        {
            point.IsSurfaceRockKarst = IsKarst(context.Generator.GetSurfaceRock(point));
        }
    }

    // RockSettingsHelpers.isKarst（字节码 <clinit>）：Map<RockSettings,Boolean> 里仅
    // limestone / dolomite / chalk / marble 为 true，其余 getOrDefault(rock, false)。
    // viewer 的 RockSettings.Raw 形如 "tfc:limestone"，按冒号后的 id 比对。
    // 注：viewer 的 Settings.Defaults 里这四种岩石的 RockSettings.Karst 也正好为 true，
    // 与 TFC 4.1.2 的 `karst().orElse(false)` 一致；此处按 TFG 的名字集合实现。
    private static bool IsKarst(RockSettings rock)
    {
        string id = rock.Raw;
        int colon = id.LastIndexOf(':');
        string name = colon >= 0 ? id[(colon + 1)..] : id;
        return name is "limestone" or "dolomite" or "chalk" or "marble";
    }
}
