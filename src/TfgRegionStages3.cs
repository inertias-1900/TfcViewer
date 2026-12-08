using TfcViewer.Core;

namespace TfcViewer.World.Region;

// TFG（TerraFirmaGreg，TFC 3.2.28 fork + 移植回 4.1.x worldgen）region 阶段任务的第三批翻译。
// 权威来源：javap -p -c -cp .pi-tmp/tfgcore net.dries007.tfc.world.region.AddMountains
//   （= TFG 里 TFGRegionTask.ADD_MOUNTAINS 直接引用的那份 3.2.28 实现，289 行字节码，见 .pi-tmp/addmountains_3228.txt）。
// 底稿：RegionTasks.cs 的 4.2 版 AddMountainsAndBarrierIslands（约 646 行起），按字节码逐条修正差异。
// 本任务不写 biome / rock / 噪声，因此不引用 TfgLayers/TfgNoise；只依赖 Region/RegionPoint 与 RandomSource。

// 3.2.28 AddMountains 与 4.2 AddMountainsAndBarrierIslands 的差异（逐条来自字节码）：
//   1. 3.2.28 没有"碰撞山脉"预扫描（4.2 apply 开头遍历所有点，按 divergence < 0 且
//      distanceToEdge < 1.5 * continentNoise - 5.2 直接 setMountain）；3.2.28 完全不看 divergence/continentNoise。
//   2. 3.2.28 没有火山弧（placeVolcanicArc）与屏障岛链（placeBarrier）两条分支，也不消费对应的随机数；
//      因此也不会 setVolcanic / setBarrierIsland / 改 oceanDepth。
//   3. 原点取法不同：3.2.28 是 x = minX + nextInt(sizeX)、z = minZ + nextInt(sizeZ) 再 maybeAt(x, z)
//      （每次尝试消费 **2** 次 nextInt）；4.2 是 region.random(random) = data[nextInt(data.length)]
//      （每次尝试消费 **1** 次 nextInt）。随机数消费顺序直接决定后续任务的 rngSeed，务必照抄。
//   4. 循环条件：3.2.28 为 `attempt < 40 && mtnsPlaced < 3` 单循环（没有 islesPlaced/6 这一维）；
//      4.2 是 `attempt < 40 && !(mtnsPlaced >= 3 && islesPlaced >= 6)` 且分支内部再判 mtnsPlaced < 3。
//   5. 山脉落点的 flag：3.2.28 只 setMountain + （origin.baseLandHeight <= 2 时）setCoastalMountain；
//      4.2 额外在 `origin.divergence < 0 && origin.baseLandHeight < 8` 时 setVolcanic。
//   6. placeRange 本身（1 邻域、originHeight ±1、高度 <=2 时要求 distanceToOcean < 3、
//      FIFO/enqueueFirst 的高度比较、`range.size() > maxSize` 提前 break、maxSize = 70 + nextInt(40)）
//      两版一致，仅 Region.offset 的越界表示不同（3.2.28 返回 -1，viewer 的 AtOffset 返回 null）。
/// <summary>TfgAddMountains（TFG 的 AddMountains，对应 TFC 3.2.28 net.dries007.tfc.world.region.AddMountains）</summary>
public sealed class TfgAddMountains : RegionTask
{
    public static readonly TfgAddMountains Instance = new();
    private TfgAddMountains() { }

    public void Apply(RegionGenerator.Context context)
    {
        var region = context.Region;
        var random = context.Random;

        // 3.2.28 apply 偏移 10-167：单循环，attempt < 40 且 已放置山脉 < 3
        for (int attempt = 0, mtnsPlaced = 0; attempt < 40 && mtnsPlaced < 3; attempt++)
        {
            // 偏移 29-61：minX() + nextInt(sizeX())、minZ() + nextInt(sizeZ())
            // （不是 4.2 的 region.random → data[nextInt(data.length)]）
            int x = region.MinX + random.NextInt(region.SizeX);
            int z = region.MinZ + random.NextInt(region.SizeZ);

            // 偏移 63-71：region.maybeAt(x, z)
            var origin = region.At(x, z);
            if (origin == null) continue;

            // 偏移 73-83：point.land()
            if (!origin.Land) continue;

            // 偏移 86-94：region.index(x, z) = (x - minX) + sizeX * (z - minZ)
            int originIndex = region.IndexOf(x, z);

            // 偏移 96-121：baseLandHeight <= 1 或 4 <= baseLandHeight <= 11 才尝试
            if (origin.BaseLandHeight > 1 && (origin.BaseLandHeight < 4 || origin.BaseLandHeight > 11)) continue;

            // 偏移 124-132：placeRange
            var range = PlaceRange(region, random, originIndex);

            // 偏移 134-143：range.size() > 45 才算成功
            if (range.Count > 45)
            {
                // 偏移 146-156：lambda$apply$0 —— setMountain，且 origin.baseLandHeight <= 2 时 setCoastalMountain。
                // IntOpenHashSet.forEach 的顺序不影响结果（两个 flag 都是幂等写入），故直接用 HashSet 遍历。
                foreach (int index in range)
                {
                    var point = region.AtIndex(index);
                    point.SetMountain();
                    if (origin.BaseLandHeight <= 2)
                    {
                        point.SetCoastalMountain();
                    }
                }
                mtnsPlaced++;
            }
        }
    }

    /// <summary>对应 3.2.28 AddMountains.placeRange(Region, RandomSource, int)</summary>
    private static HashSet<int> PlaceRange(Region region, RandomSource random, int originIndex)
    {
        // Java 用 BitSet(sizeX*sizeZ) + IntArrayFIFOQueue + IntOpenHashSet：
        // explored 只用于置位判断、range 只用 size() 与遍历，集合实现不影响语义，
        // 因此沿用 4.2 版 C# 的 HashSet<int>；队列用 LinkedList<int>，
        // enqueue → AddLast、enqueueFirst → AddFirst、dequeueInt → RemoveFirst。
        var explored = new HashSet<int>();
        var queue = new LinkedList<int>();
        var range = new HashSet<int>();

        // 偏移 36-56：enqueue(origin)、explored.set(origin)、range.add(origin)
        queue.AddLast(originIndex);
        explored.Add(originIndex);
        range.Add(originIndex);

        // 偏移 57-70：originBaseLandHeight = Math.max(1, data[origin].baseLandHeight)
        var origin = region.AtIndex(originIndex);
        int originBaseLandHeight = Math.Max(1, (int)origin.BaseLandHeight);

        // 偏移 72-83：maxSize = 70 + nextInt(40)
        int maxSize = 70 + random.NextInt(40);

        // 偏移 85-296：BFS
        while (queue.Count > 0)
        {
            int last = queue.First!.Value;
            queue.RemoveFirst();
            var lastPoint = region.AtIndex(last);

            // 偏移 109-121：range.size() > maxSize 则 break（在 dequeue 之后判断）
            if (range.Count > maxSize) break;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    // 偏移 142-160：region.offset(last, dx, dz)，越界（-1）直接跳过
                    int nextIndex = Offset(region, last, dx, dz);
                    if (nextIndex == -1) continue;

                    // 偏移 163-172：data[nextIndex]（可能为 null）
                    var point = region.AtIndex(nextIndex);

                    // 偏移 172-234：邻点判据
                    if (point != null &&
                        point.Land &&
                        point.BaseLandHeight >= originBaseLandHeight - 1 &&
                        point.BaseLandHeight <= originBaseLandHeight + 1 &&
                        (point.BaseLandHeight > 2 || point.DistanceToOcean < 3) &&
                        !explored.Contains(nextIndex))
                    {
                        // 偏移 237-257：高度变化用 enqueue（尾部），同高用 enqueueFirst（头部）
                        if (lastPoint.BaseLandHeight != point.BaseLandHeight)
                        {
                            queue.AddLast(nextIndex);
                        }
                        else
                        {
                            queue.AddFirst(nextIndex);
                        }
                        range.Add(nextIndex);
                    }

                    // 偏移 277-281：explored.set(nextIndex) 对每个未越界的邻点无条件执行
                    explored.Add(nextIndex);
                }
            }
        }
        return range;
    }

    /// <summary>
    /// 对应 3.2.28 Region.offset(int index, int dx, int dz)：localX = dx + index % sizeX，
    /// localZ = dz + index / sizeX，越界返回 -1（viewer 的 Region.AtOffset 越界返回 null，
    /// 语义少一档——分不清"越界"与"槽位为 null"，而 3.2.28 对前者跳过、对后者仍置 explored）。
    /// </summary>
    private static int Offset(Region region, int index, int dx, int dz)
    {
        int localX = dx + index % region.SizeX;
        int localZ = dz + index / region.SizeX;
        return localX >= 0 && localX < region.SizeX && localZ >= 0 && localZ < region.SizeZ
            ? localX + region.SizeX * localZ
            : -1;
    }
}
