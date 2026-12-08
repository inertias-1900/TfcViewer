using System.Reflection;
using TfcViewer;
using TfcViewer.Climate;
using TfcViewer.Core;
using TfcViewer.Storage;
using TfcViewer.World;
using TfcViewer.World.Region;

// TFC 离线群系/气候查看器 CLI
// 用法: tfcviewer <种子> [大小] [块每像素] [图层] [输出.png]

if (args.Length == 1 && args[0] == "--lt3")
{
    LayerTest3Main.Run();
    return;
}

if (args.Length == 1 && args[0] == "--div")
{
    DivTestMain.Run();
    return;
}

if (args.Length == 1 && args[0] == "--debug")
{
    DebugMain.Run();
    return;
}

if (args.Length >= 1 && args[0] == "--selftest")
{
    // 自洽验证：ClimateProfile（按小时预计算的季节包络）与 ClimateModel.GetTemperature 逐时刻暴力扫描必须一致
    long seedT = args.Length > 1 ? ParseSeed(args[1]) : 12345L;
    int dims = args.Length > 2 ? int.Parse(args[2]) : 8;
    var m = new ClimateModel(seedT, Defaults.DefaultSettings().TemperatureScale, IsTfg(args) ? Worldgen.Tfg : Worldgen.Tfc);
    var pf = new ClimateProfile(m, dims);
    var points = new (int z, int y)[] { (0, 64), (40, 64), (-1234, 64), (999, 70), (500, 120), (0, 20), (-300, -20) };
    long yearTicks = (long)dims * TfcCalendar.MonthsInYear * TfcCalendar.TicksInDay;
    int bad = 0;
    foreach (var (z, pty) in points)
    {
        var fast = pf.Range(z, pty, 0f);
        float lo = float.MaxValue, hi = float.MinValue, sum = 0f;
        for (long t = 0; t < yearTicks; t += TfcCalendar.TicksInHour)
        {
            float v = m.GetTemperature(0f, pty, z, t, dims);
            if (v < lo) lo = v;
            if (v > hi) hi = v;
            sum += v;
        }
        float mean = sum / (yearTicks / TfcCalendar.TicksInHour);
        float dMin = Math.Abs(fast.Min - lo), dMax = Math.Abs(fast.Max - hi), dMean = Math.Abs(fast.Mean - mean);
        bool ok = dMin < 0.01f && dMax < 0.01f && dMean < 0.01f;
        if (!ok) bad++;
        Console.WriteLine($"z={z,6} y={pty,4}  包络=[{fast.Min,7:F2},{fast.Max,7:F2}] 均值={fast.Mean,7:F2}"
            + $"  暴力=[{lo,7:F2},{hi,7:F2}] 均值={mean,7:F2}  d=({dMin:F4},{dMax:F4},{dMean:F4}) {(ok ? "OK" : "FAIL")}");
    }
    Console.WriteLine(bad == 0 ? $"自洽验证通过（{points.Length} 个点）" : $"自洽验证失败：{bad} 个点不一致");
    return;
}

if (args.Length >= 4 && args[0] == "--dump-region")
{
    // 诊断：导出点 (gx,gz) 所属区域的**全部**点（与服务器整区域导出同格式）
    long rseed = ParseSeed(args[1]);
    var rrg = new RegionGenerator(Defaults.DefaultSettings(), Seed.Of(rseed), Worldgen.Tfg);
    var rpt = rrg.GetOrCreateRegionPoint(int.Parse(args[2]), int.Parse(args[3]));
    var reg = rrg.LastRegion!;
    Console.WriteLine("gx,gz,biome,temperature,rainfall,biomeAltitude,discAltitude,baseOceanDepth,baseLandHeight,distOcean,distEdge,rock,land,island,mountain,coastalMountain,lake,river,shore,hotspotAge,karst");
    for (int z = reg.MinZ; z <= reg.MaxZ; z++)
    {
        for (int x = reg.MinX; x <= reg.MaxX; x++)
        {
            var pt = reg.At(x, z);
            if (pt == null) continue;
            Console.WriteLine(string.Join(",", new object[] { x, z, pt.Biome,
                pt.Temperature.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                pt.Rainfall.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                pt.BiomeAltitude, pt.DiscreteBiomeAltitude, pt.DistanceToLand, pt.BaseLandHeight,
                pt.DistanceToOcean, pt.DistanceToEdge, pt.Rock, pt.Land, pt.Island, pt.Mountain,
                pt.CoastalMountain, pt.Lake, pt.River, pt.Shore, pt.HotSpotAge, pt.IsSurfaceRockKarst }));
        }
    }
    return;
}

if (args.Length >= 4 && args[0] == "--trace-layers")
{
    // 诊断：打印 biome 层链在指定 quart 坐标上的逐层输出（定位是哪一层把值改错的）
    long tseed = ParseSeed(args[3]);
    int tqx = int.Parse(args[1]), tqz = int.Parse(args[2]);
    bool ttfg = IsTfg(args);
    var trg = new RegionGenerator(Defaults.DefaultSettings(), Seed.Of(tseed), ttfg ? Worldgen.Tfg : Worldgen.Tfc);
    string TName(int id) => ttfg
        ? $"{id,4} {TfcViewer.World.Layer.TfgLayers.GetName(id)}"
        : $"{id,4} {TfcViewer.World.Layer.TFCLayers.GetFromLayerId(id)}";
    Console.WriteLine($"quart ({tqx},{tqz}) 种子 {tseed} {(ttfg ? "TFG" : "TFC")}");
    if (!ttfg)
    {
        Console.WriteLine("--trace-layers 目前只实现了 TFG 层链（TFC 分支待补）");
        return;
    }
    // 用构造时存下的层链 worldSeed 新开一条流重建链：不消耗 rg 自己的 Seed 状态，
    // 也不会与 BiomeLayerArea 的实际实例互相干扰。
    if (trg.BiomeLayerWorldSeed == 0)
    {
        Console.WriteLine("--trace-layers 仅支持 TFG（TFC 分支未存层链 seed）");
        return;
    }
    var stages = TfcViewer.World.Layer.TfgLayers.TraceBiomeChain(trg, Seed.Of(trg.BiomeLayerWorldSeed), tqx, tqz);
    foreach (var (stage, value, shift) in stages)
        Console.WriteLine($"  {stage,-16} >>{shift} = {TName(value)}");
    Console.WriteLine($"  {"最终(含河流)",-16}     = {TName(ViewerQuery.GetBiomeId(trg, tqx, tqz))}");
    return;
}

if (args.Length >= 6 && args[0] == "--dump-region-quarts")
{
    // 判别实验：逐 quart 同时导出「纯 region 层 biome」（不过层链）与「最终预测」，
    // 用来分清差异发生在 ChooseBiomes（region 层）还是 zoom/shore/smooth（层链）。
    long rqseed = ParseSeed(args[1]);
    int rqx0 = int.Parse(args[2]), rqz0 = int.Parse(args[3]);
    int rqw = int.Parse(args[4]), rqh = int.Parse(args[5]);
    bool rtfg = IsTfg(args);
    var rqrg = new RegionGenerator(Defaults.DefaultSettings(), Seed.Of(rqseed), rtfg ? Worldgen.Tfg : Worldgen.Tfc);
    Console.WriteLine("qx,qz,regionBiome,finalId,name");
    for (int iz = 0; iz < rqh; iz++)
    {
        for (int ix = 0; ix < rqw; ix++)
        {
            int qx = rqx0 + ix, qz = rqz0 + iz;
            var pt = rqrg.GetOrCreateRegionPoint(Units.BlockToGrid(qx * 4), Units.BlockToGrid(qz * 4));
            int regionBiome = pt.Biome;
            int finalId = ViewerQuery.GetBiomeId(rqrg, qx, qz);
            // 层链会把 lake/river 等写回，这里名字统一用最终表
            string Name(int id) => rtfg
                ? TfcViewer.World.Layer.TfgLayers.GetName(id)
                : TfcViewer.World.Layer.TFCLayers.GetFromLayerId(id);
            Console.WriteLine(string.Join(",", new object[] { qx, qz, regionBiome, Name(regionBiome), finalId, Name(finalId) }));
        }
    }
    return;
}

if (args.Length >= 6 && args[0] == "--dump-quarts")
{
    // 诊断：逐 quart（4 方块）导出预测群系，与 .mca 的 paletted container 1:1 对拍。
    // quart 级比 chunk 级严格：一个 chunk = 4x4 quart，可以跨群系边界。
    long qseed = ParseSeed(args[1]);
    int qx0 = int.Parse(args[2]), qz0 = int.Parse(args[3]);
    int qw = int.Parse(args[4]), qh = int.Parse(args[5]);
    bool qtfg = IsTfg(args);
    var qrg = new RegionGenerator(Defaults.DefaultSettings(), Seed.Of(qseed), qtfg ? Worldgen.Tfg : Worldgen.Tfc);
    Console.WriteLine("qx,qz,rawId,biomeId,name");
    for (int iz = 0; iz < qh; iz++)
    {
        for (int ix = 0; ix < qw; ix++)
        {
            int qx = qx0 + ix, qz = qz0 + iz;
            int rawId = ViewerQuery.GetBiomeIdNoRiver(qrg, qx, qz);
            int biomeId = ViewerQuery.GetBiomeId(qrg, qx, qz);
            string name = qtfg
                ? TfcViewer.World.Layer.TfgLayers.GetName(biomeId)
                : TfcViewer.World.Layer.TFCLayers.GetFromLayerId(biomeId);
            Console.WriteLine(string.Join(",", new object[] { qx, qz, rawId, biomeId, name }));
        }
    }
    return;
}

if (args.Length >= 6 && args[0] == "--dump-chunks")
{
    // 诊断：逐 chunk 导出预测群系。取数路径与出图**完全相同**（floorDiv(bx,16)*4+1 +
    // ViewerQuery.GetBiomeId 的河流覆写），因此可以直接与 .mca 真值做 id 级对拍，
    // 不经过「渲染成像素 → 颜色反查群系名」这一层有歧义的往返。
    long kseed = ParseSeed(args[1]);
    int cx0 = int.Parse(args[2]), cz0 = int.Parse(args[3]);
    int cw = int.Parse(args[4]), chh = int.Parse(args[5]);
    bool ktfg = IsTfg(args);
    var krg = new RegionGenerator(Defaults.DefaultSettings(), Seed.Of(kseed), ktfg ? Worldgen.Tfg : Worldgen.Tfc);
    Console.WriteLine("cx,cz,rawId,biomeId,name");
    for (int iz = 0; iz < chh; iz++)
    {
        for (int ix = 0; ix < cw; ix++)
        {
            int cx = cx0 + ix, cz = cz0 + iz;
            int quartX = Mth.FloorDiv(cx * 16, 16) * 4 + 1;
            int quartZ = Mth.FloorDiv(cz * 16, 16) * 4 + 1;
            int rawId = ViewerQuery.GetBiomeIdNoRiver(krg, quartX, quartZ);
            int biomeId = ViewerQuery.GetBiomeId(krg, quartX, quartZ);
            string name = ktfg
                ? TfcViewer.World.Layer.TfgLayers.GetName(biomeId)
                : TfcViewer.World.Layer.TFCLayers.GetFromLayerId(biomeId);
            Console.WriteLine(string.Join(",", new object[] { cx, cz, rawId, biomeId, name }));
        }
    }
    return;
}

if (args.Length >= 2 && args[0] == "--dump-cells")
{
    // 诊断：导出 sampleCell 结果，与服务器对拍 (gx,gz,cellX,cellY,noise)
    long cseed = args.Length >= 3 ? ParseSeed(args[2]) : 4829447027606615135L;
    var crg = new RegionGenerator(Defaults.DefaultSettings(), Seed.Of(cseed), Worldgen.Tfg);
    Console.WriteLine("gx,gz,cellX,cellY,noise");
    foreach (var spec in args[1].Split(';'))
    {
        var ab = spec.Split(':');
        int ax = int.Parse(ab[0]), az = int.Parse(ab[1]);
        var c = crg.SampleCell(ax, az);
        Console.WriteLine(FormattableString.Invariant($"{ax},{az},{c.x:R},{c.y:R},{c.noise:R}"));
    }
    return;
}

if (args.Length >= 3 && args[0] == "--solve-rng")
{
    // 反解 ChooseBiomes 用的 rngSeed：regionSeed 可在本地复现，故枚举 context.random 的 long 流，
    // 逐候选跑 TfgChooseBiomes 并与服务器导出的 biome 对拍。
    string csvPath = args[1];
    int maxK = args.Length >= 3 && int.TryParse(args[2], out var mk) ? mk : 20000;
    Environment.SetEnvironmentVariable("TFC_SNAPSHOT", "1");
    var srg = new RegionGenerator(Defaults.DefaultSettings(), Seed.Of(ParseSeed(args.Length >= 4 ? args[3] : "4829447027606615135")), Worldgen.Tfg);
    srg.GetOrCreateRegionPoint(-32, -32);
    if (TfgChooseBiomes.Snapshot == null || TfgChooseBiomes.SnapshotRegion == null) { Console.WriteLine("快照失败"); return; }
    var snap = TfgChooseBiomes.Snapshot;
    var sregion = TfgChooseBiomes.SnapshotRegion;
    var truth = new Dictionary<string, (int Biome, int AreaSeed)>();
    foreach (var line in File.ReadAllLines(csvPath))
    {
        var c = line.Split(',');
        if (c.Length < 4 || !int.TryParse(c[0], out _)) continue;
        truth[c[0] + "," + c[1]] = (int.Parse(c[2]), int.Parse(c[3]));
    }
    var scratch = new XoroshiroRandomSource(0L);
    int bestK = -1, bestHit = -1;
    long regionSeed = srg.LastRegionSeed;
    Console.WriteLine($"regionSeed={regionSeed} 真值点={truth.Count} 区域=[{sregion.MinX},{sregion.MinZ}]..[{sregion.MaxX},{sregion.MaxZ}] size={sregion.SizeX}x{sregion.SizeZ}");
    // --- 快速判据：先用一次 ApplyCore 记录每个点用到的数组，再用查表法扫候选种子
    int nPts = sregion.SizeX * sregion.SizeZ;
    TfgChooseBiomes.LastArray = new int[]?[nPts];
    TfgChooseBiomes.LastBaseBiome = new int[nPts];
    TfgChooseBiomes.ForceSeeds = true;
    TfgChooseBiomes.ForcedRngSeed = 1; TfgChooseBiomes.ForcedClimateSeed = 1;
    sregion.RestorePoints(snap);
    TfgChooseBiomes.Instance.ApplyCore(sregion, srg, new XoroshiroRandomSource(0L));
    var lastArr = TfgChooseBiomes.LastArray;
    for (int i = 0; i < nPts; i++) TfgChooseBiomes.LastBaseBiome![i] = sregion.At(i % sregion.SizeX + sregion.MinX, i / sregion.SizeX + sregion.MinZ)?.Biome ?? -1;
    // 预先把 256 个真值点整理成 (index, areaSeed, srvBiome, len, allowedIndexSet)
    var probes = new List<(int Index, int AreaSeed, int Srv, int Len, bool[] Allow)>();
    foreach (var kv in truth)
    {
        var parts = kv.Key.Split(',');
        int px = int.Parse(parts[0]), pz = int.Parse(parts[1]);
        var pt = sregion.At(px, pz);
        if (pt == null) continue;
        var arr = lastArr[pt.Index];
        int srv = kv.Value.Biome;
        if (arr == null)
        {
            // 与随机无关的分支：基准值即结果，命中与否固定
            if (TfgChooseBiomes.LastBaseBiome![pt.Index] == srv) probes.Add((pt.Index, kv.Value.AreaSeed, srv, 0, null!));
            continue;
        }
        var allow = new bool[arr.Length];
        for (int i = 0; i < arr.Length; i++) allow[i] = arr[i] == srv;
        probes.Add((pt.Index, kv.Value.AreaSeed, srv, arr.Length, allow));
    }
    int fixedHits = probes.Count(x => x.Len == 0);
    Console.WriteLine($"与随机无关的命中={fixedHits} 参与扫描的点={probes.Count(x => x.Len > 0)}");
    int fastBest = -1, fastBestHit = -1;
    var cands = new List<(int K, int Hit, long Rng)>();
    for (int k = 0; k < maxK; k++)
    {
        var rnd = new XoroshiroRandomSource(regionSeed);
        if (k > 0) rnd.SkipLongs(k);
        long cand = rnd.NextLong();
        int hit = fixedHits;
        foreach (var pr in probes)
        {
            if (pr.Len == 0) continue;
            int idx = (int)Mth.FloorMod(cand ^ pr.AreaSeed, (long)pr.Len);
            if (pr.Allow[idx]) hit++;
        }
        if (hit > fastBestHit) { fastBestHit = hit; fastBest = k; }
        if (hit >= probes.Count - 2) cands.Add((k, hit, cand));
    }
    Console.WriteLine($"快速扫描最优 k={fastBest} 近似命中={fastBestHit}/{truth.Count}；候选数={cands.Count}");
    foreach (var cd in cands.Take(10))
    {
        var rnd = new XoroshiroRandomSource(regionSeed);
        if (cd.K > 0) rnd.SkipLongs(cd.K);
        TfgChooseBiomes.ForcedRngSeed = rnd.NextLong();
        TfgChooseBiomes.ForcedClimateSeed = rnd.NextLong();
        sregion.RestorePoints(snap);
        TfgChooseBiomes.Instance.ApplyCore(sregion, srg, scratch);
        int hit = 0;
        foreach (var kv in truth) { var parts = kv.Key.Split(','); var pt = sregion.At(int.Parse(parts[0]), int.Parse(parts[1])); if (pt != null && pt.Biome == kv.Value.Biome) hit++; }
        Console.WriteLine($"  验证 k={cd.K} 精确命中={hit}/{truth.Count}");
        if (hit > bestHit) { bestHit = hit; bestK = cd.K; }
    }
    if (bestK < 0) { bestK = fastBest; bestHit = fastBestHit; }
    Console.WriteLine($"最优 k={bestK} hit={bestHit}/{truth.Count}");

    // 用最优 k 重跑一次，输出错点明细
    {
        var rnd = new XoroshiroRandomSource(regionSeed);
        if (bestK > 0) rnd.SkipLongs(bestK);
        TfgChooseBiomes.ForcedRngSeed = rnd.NextLong();
        TfgChooseBiomes.ForcedClimateSeed = rnd.NextLong();
        sregion.RestorePoints(snap);
        TfgChooseBiomes.Instance.ApplyCore(sregion, srg, scratch);
        Console.WriteLine("gx,gz,srv,cs,areaSeed,discAlt,rain,temp,karst,hotspot");
        foreach (var kv in truth)
        {
            var parts = kv.Key.Split(',');
            var pt = sregion.At(int.Parse(parts[0]), int.Parse(parts[1]));
            if (pt == null || pt.Biome == kv.Value.Biome) continue;
            Console.WriteLine($"{parts[0]},{parts[1]},{kv.Value.Biome},{pt.Biome},{kv.Value.AreaSeed},{pt.DiscreteBiomeAltitude},{pt.Rainfall:F1},{pt.Temperature:F2},{pt.IsSurfaceRockKarst},{pt.HotSpotAge}");
        }
    }
    TfgChooseBiomes.ForceSeeds = false;
    return;
}

if (args.Length >= 6 && args[0] == "--dump-points")
{
    // 诊断：按 grid 逐点导出 region point 中间字段（与服务器端 KubeJS 导出的 CSV 同格式）
    long dseed = ParseSeed(args[1]);
    int gx0 = int.Parse(args[2]), gz0 = int.Parse(args[3]), gx1 = int.Parse(args[4]), gz1 = int.Parse(args[5]);
    var drg = new RegionGenerator(Defaults.DefaultSettings(), Seed.Of(dseed), IsTfg(args) ? Worldgen.Tfg : Worldgen.Tfc);
    Console.WriteLine("gx,gz,biome,temperature,rainfall,biomeAltitude,discAltitude,baseOceanDepth,baseLandHeight,distOcean,distEdge,rock,land,island,mountain,coastalMountain,lake,river,shore,hotspotAge,karst,rawRain,rawTemp,areaSeed,rngSeed");
    for (int gz = gz0; gz <= gz1; gz++)
    {
        for (int gx = gx0; gx <= gx1; gx++)
        {
            var pt = drg.GetOrCreateRegionPoint(gx, gz);
            // point.Biome 是 TFG 层 id（0..108），与服务器导出的 point.biome 同一空间，直接输出
            int tfgBiome = pt.Biome;
            Console.WriteLine(string.Join(",", new object[] {
                gx, gz, tfgBiome, pt.Temperature.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                pt.Rainfall.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                pt.BiomeAltitude, pt.DiscreteBiomeAltitude, pt.DistanceToLand, pt.BaseLandHeight,
                pt.DistanceToOcean, pt.DistanceToEdge, pt.Rock,
                pt.Land, pt.Island, pt.Mountain, pt.CoastalMountain, pt.Lake, pt.River, pt.Shore,
                pt.HotSpotAge, pt.IsSurfaceRockKarst,
                ((double)drg.RainfallNoise.Noise(gx, gz)).ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                ((double)drg.TemperatureNoise.Noise(gx, gz)).ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                drg.BiomeArea.Get(gx, gz), TfgChooseBiomes.LastRngSeed
            }));
        }
    }
    return;
}

if (args.Length >= 4 && args[0] == "--info")
{
    int ibx = int.Parse(args[2]);
    int ibz = int.Parse(args[3]);

    // --save=<存档目录>= 直接用存档里的种子与日历；否则用命令行种子 + --ticks / --day / --hour
    TfcSaveState? save = null;
    string? saveOpt = OptValue(args, "save");
    if (saveOpt != null)
    {
        try { save = TfcSave.Read(saveOpt); }
        catch (Exception ex) { Console.Error.WriteLine("读存档失败: " + ex.Message); return; }
    }

    long iseed = save?.Seed ?? ParseSeed(args[1]);
    int daysInMonth = OptInt(args, "days", save?.DaysInMonth ?? TfcSave.DefaultDaysInMonth);
    int iy = OptInt(args, "y", ClimateModel.SeaLevelY);

    var irg = new RegionGenerator(Defaults.DefaultSettings(), Seed.Of(iseed), IsTfg(args) ? Worldgen.Tfg : Worldgen.Tfc);
    var info = ViewerQuery.GetInfoAt(irg, ibx, ibz);

    var climate = new ClimateModel(iseed, irg.Settings.TemperatureScale, irg.Worldgen);
    var profile = new ClimateProfile(climate, daysInMonth);
    float avgTemp = ClimateQuery.AverageTempAt(irg, ibx, ibz);
    float avgRain = ClimateQuery.RainfallAt(irg, ibx, ibz);
    var range = profile.Range(ibz, iy, avgTemp);

    Console.WriteLine($"block=({info.BlockX},{info.BlockZ}) chunk=({info.ChunkX},{info.ChunkZ}) y={iy}（默认海平面 {ClimateModel.SeaLevelY}）");
    Console.WriteLine($"seed={iseed} temperatureScale={climate.TemperatureScale} climateSeed={climate.ClimateSeed} daysInMonth={daysInMonth}");
    Console.WriteLine($"气候模型: {(climate.Worldgen == Worldgen.Tfg ? "TFG 3.2.28（纬度项 triangle(-3,15,1/(2·scale),z)，日变化只看小时）" : "TFC 4.x（纬度项 triangle(-18,0,1/(4·scale),z-scale/2)，日变化用太阳天顶角）")}");
    Console.WriteLine($"biome={info.BiomeId}");
    Console.WriteLine($"temp={info.Temperature:F2}（格点，旧口径）  avgTemp={avgTemp:F2}（128格网格插值，游戏实际用值）");
    Console.WriteLine($"rain={info.Rainfall:F2}（格点）  avgRain={avgRain:F2}（插值）");
    Console.WriteLine($"预测群系类型={ViewerQuery.ClimateLocalized(info.Climate, false)}（世界生成阈值线）");
    Console.WriteLine($"气候分类(Köppen)={KoppenClimate.Name(KoppenClimate.Classify(avgTemp, avgRain), false)} 置信度={info.ConfidencePercent}%");
    Console.WriteLine($"年温度范围 = {range.Min:F1} ~ {range.Max:F1} ℃（年均 {range.Mean:F1}，年温差 {range.Span:F1}）");
    Console.WriteLine($"阈值: 雪 < {ClimateModel.SnowFreezeTemperature}℃ 落雪 / > {ClimateModel.SnowMeltTemperature}℃ 融雪；冰 < {ClimateModel.IceFreezeTemperature}℃ 冻结");

    // 可选：给了存档或 --ticks 时，额外给出「那一时刻」的实际温度（UI 不暴露，仅命令行需要时用）
    if (save != null || OptValue(args, "ticks") != null)
    {
        long calendarTicks = save != null ? save.CalendarTicks : ResolveCalendarTicks(args, daysInMonth);
        float actual = climate.GetTemperature(avgTemp, iy, ibz, calendarTicks, daysInMonth);
        Console.WriteLine($"指定时刻 {TfcCalendar.Describe(calendarTicks, daysInMonth, false)}（ticks={calendarTicks}）实际温度 = {actual:F2} ℃");
    }

    return;
}

if (args.Length >= 1 && args[0] == "--dump")
{
    DumpCompare.Run(args);
    return;
}

if (args.Length < 1)
{
    Console.WriteLine("用法: tfcviewer <种子> [大小] [块每像素] [图层] [输出.png]");
    Console.WriteLine("  种子: 数字，或字符串（按 MC 规则取 hashCode，如 testseed2）");
    Console.WriteLine("  大小: 512 = 512x512 chunk（默认，中心 0,0）");
    Console.WriteLine("  块每像素: 16 = 1px/chunk（默认），8 = 2px/chunk，4 = 4px/chunk 高清");
    Console.WriteLine("  图层: biome(默认) | temperature(=年均温) | temp_min(年最低) | temp_max(年最高) | rainfall");
    Console.WriteLine("  可选: --y=<海拔，默认 64>  --days=<每月天数，默认 8>");
    Console.WriteLine("  世界生成: --worldgen=tfc(默认) | --worldgen=tfg（群峦格雷），也可简写 --tfg");
    return;
}

string seedText = args[0];
int size = args.Length > 1 ? int.Parse(args[1]) : 512;
int bpp = args.Length > 2 ? int.Parse(args[2]) : 16;
string layer = args.Length > 3 ? args[3] : "biome";
string prefix = layer switch { "temp_min" => "tmin_", "temp_max" => "tmax_", "temperature" => "temp_", "rainfall" => "rain_", _ => "biome_" };
string outPath = args.Length > 4 ? args[4] : prefix + seedText + ".png";

long seed = ParseSeed(seedText);
if (!IsNumeric(seedText))
{
    Console.WriteLine($"字符串种子 -> hashCode = {seed}");
}

Console.WriteLine("初始化引擎 ...");
long t0 = Environment.TickCount64;
var settings = Defaults.DefaultSettings();
var s = Seed.Of(seed);
var rg = new RegionGenerator(settings, s, IsTfg(args) ? Worldgen.Tfg : Worldgen.Tfc);
bool tfgMode = IsTfg(args);
Console.WriteLine(tfgMode ? "世界生成: 群峦格雷 TFG (3.2.28 fork, 109 层)" : "世界生成: TFC 1.20.1 4.2.x (125 层)");
long t1 = Environment.TickCount64;
Console.WriteLine($"初始化完成: {t1 - t0} ms");

var colors = LoadBiomeColors();

// 季节包络：与坐标无关的部分预先算好（年最低/年最高/年均）。图层按行复用，每像素只做一次乘加。
var seasonProfile = new ClimateProfile(new ClimateModel(seed, settings.TemperatureScale, tfgMode ? Worldgen.Tfg : Worldgen.Tfc), TfcSave.DefaultDaysInMonth);
int layerY = OptInt(args, "y", ClimateModel.SeaLevelY);

int blocks = size * 16;
int minX = -blocks / 2;
int minZ = -blocks / 2;

Console.WriteLine($"采样 {size}x{size} 像素（1px={bpp}块, 图层={layer}, 海拔 y={layerY}）...");
int[] image = new int[size * size];
int rowZ = int.MinValue;
TemperatureRange rowRange = default;
for (int iz = 0; iz < size; iz++)
{
    for (int ix = 0; ix < size; ix++)
    {
        int bx = minX + ix * bpp;
        int bz = minZ + iz * bpp;
        int color;
        switch (layer)
        {
            case "temp_min":
            case "temp_max":
            case "temperature":
            {
                // 纬度项只与 Z 有关：同一行复用包络，避免每像素重算 2304 个时刻
                if (rowZ != bz)
                {
                    rowRange = seasonProfile.Range(bz, layerY, 0f);
                    rowZ = bz;
                }
                float baseTemp = ClimateQuery.AverageTempAt(rg, bx, bz);
                float value = layer switch
                {
                    "temp_min" => baseTemp + rowRange.Min,
                    "temp_max" => baseTemp + rowRange.Max,
                    _ => baseTemp + rowRange.Mean,
                };
                color = TemperatureColor(value);
                break;
            }
            case "rainfall":
            {
                color = RainfallColor(ClimateQuery.RainfallAt(rg, bx, bz));
                break;
            }
            default:
            {
                // 与 Java Main 同款取数：floorDiv(bx,16)*4+1 = chunk 中心 quart；含河流检测（等价 BiomeSourceExtension.getBiomeExtension）
                int quartX = Mth.FloorDiv(bx, 16) * 4 + 1;
                int quartZ = Mth.FloorDiv(bz, 16) * 4 + 1;
                int biomeId = ViewerQuery.GetBiomeId(rg, quartX, quartZ);
                // TFG 模式下 biomeId 是 TFG 层 id（0..108），名字表用 TfgLayers；TFC 模式仍走 125 层表（保证回归一致）
                var biomeName = tfgMode
                    ? TfcViewer.World.Layer.TfgLayers.GetName(biomeId)
                    : TfcViewer.World.Layer.TFCLayers.GetFromLayerId(biomeId);
                color = BiomeColor(biomeName, colors);
                break;
            }
        }
        image[iz * size + ix] = color; // 行序：iz=0 → bz=minZ（北），顶部=北，与 Java PPM 一致
    }
}

long t2 = Environment.TickCount64;
Console.WriteLine($"采样完成: {t2 - t1} ms");

// image[iz] 行：iz=0 → bz=minZ（北），直接输出即为 顶部=北（与 Java PPM 一致）
PngWriter.Write(outPath, size, size, (x, y) => image[y * size + x]);
Console.WriteLine($"输出: {Path.GetFullPath(outPath)}");

static long ParseSeed(string text)
    {
        if (long.TryParse(text, out var v)) return v;
        return JavaHashCode(text);
    }

    /// <summary>取 --key=value 形式的选项值</summary>
    static string? OptValue(string[] args, string key)
    {
        string prefix = "--" + key + "=";
        foreach (var a in args)
            if (a.StartsWith(prefix, StringComparison.Ordinal)) return a[prefix.Length..];
        return null;
    }

    static int OptInt(string[] args, string key, int fallback)
        => int.TryParse(OptValue(args, key), out var v) ? v : fallback;

    static bool IsTfg(string[] args)
        => (OptValue(args, "worldgen") ?? "").ToLowerInvariant() is "tfg" or "terrafirmagreg"
           || Array.IndexOf(args, "--tfg") >= 0;

    static long OptLong(string[] args, string key, long fallback)
        => long.TryParse(OptValue(args, key), out var v) ? v : fallback;

    /// <summary>未给存档时的日历 tick：--ticks 优先，其次 --day/--hour（按 1 月 = daysInMonth 天铺开），默认 0</summary>
    static long ResolveCalendarTicks(string[] args, int daysInMonth)
    {
        if (OptValue(args, "ticks") is { } ticksText && long.TryParse(ticksText, out var ticks)) return ticks;
        long day = OptLong(args, "day", -1);
        int hour = OptInt(args, "hour", 12);
        if (day < 0) return 0;
        return day * TfcCalendar.TicksInDay + hour * TfcCalendar.TicksInHour;
    }

    /// <summary>Java String.hashCode() 语义（与游戏 WorldOptions.parseSeed 一致）</summary>
    static int JavaHashCode(string s)
    {
        int h = 0;
        foreach (char c in s) h = unchecked(31 * h + c);
        return h;
    }

static bool IsNumeric(string s) => long.TryParse(s, out _);

static Dictionary<string, int[]> LoadBiomeColors()
{
    var map = new Dictionary<string, int[]>();
    var asm = Assembly.GetExecutingAssembly();
    using var stream = asm.GetManifestResourceStream("TfcViewer.biome_colors.json");
    if (stream == null) return map;
    using var reader = new StreamReader(stream);
    string txt = reader.ReadToEnd();
    var m = System.Text.RegularExpressions.Regex.Match(txt, "\"([\\w:]+)\":\\s*\\[\\s*(\\d+)\\s*,\\s*(\\d+)\\s*,\\s*(\\d+)\\s*]");
    while (m.Success)
    {
        map[m.Groups[1].Value] = new[] { int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value) };
        m = m.NextMatch();
    }
    return map;
}

static int BiomeColor(string biomeId, Dictionary<string, int[]> colors)
{
    if (colors.TryGetValue(biomeId, out var c))
        return (c[0] << 16) | (c[1] << 8) | c[2];
    int hash = Math.Abs(biomeId.GetHashCode());
    return HslToRgb((hash % 1000) / 1000.0f, 0.6f, 0.6f);
}

static int TemperatureColor(float temp)
{
    // 年最低/年最高口径下实际跨度约 -30 ~ +35 ℃
    float t = Math.Clamp(temp, -30f, 35f);
    float f = (t + 30f) / 65f;
    return Gradient(f, new[] { new[] { 0.15f, 0.3f, 0.75f }, new[] { 0.25f, 0.6f, 0.45f }, new[] { 0.85f, 0.85f, 0.3f }, new[] { 0.95f, 0.75f, 0.2f } });
}

static int RainfallColor(float rain)
{
    float f = Math.Clamp(rain, 0f, 500f) / 500f;
    return Gradient(f, new[] { new[] { 0.9f, 0.75f, 0.3f }, new[] { 0.6f, 0.8f, 0.4f }, new[] { 0.3f, 0.55f, 0.6f }, new[] { 0.15f, 0.3f, 0.6f } });
}

static int Gradient(float f, float[][] stops)
{
    f = Math.Clamp(f, 0, 1) * (stops.Length - 1);
    int i = Math.Min((int)f, stops.Length - 2);
    float d = f - i;
    var a = stops[i];
    var b = stops[i + 1];
    return ((int)(255 * (a[0] + (b[0] - a[0]) * d)) << 16)
        | ((int)(255 * (a[1] + (b[1] - a[1]) * d)) << 8)
        | (int)(255 * (a[2] + (b[2] - a[2]) * d));
}

static int HslToRgb(float h, float s, float l)
{
    float r, g, b;
    if (s == 0) { r = g = b = l; }
    else
    {
        float q = l < 0.5f ? l * (1 + s) : l + s - l * s;
        float p = 2 * l - q;
        r = Hue2Rgb(p, q, h + 1f / 3f);
        g = Hue2Rgb(p, q, h);
        b = Hue2Rgb(p, q, h - 1f / 3f);
    }
    return ((int)(r * 255) << 16) | ((int)(g * 255) << 8) | (int)(b * 255);
}

static float Hue2Rgb(float p, float q, float t)
{
    if (t < 0) t += 1;
    if (t > 1) t -= 1;
    if (t < 1f / 6f) return p + (q - p) * 6 * t;
    if (t < 1f / 2f) return q;
    if (t < 2f / 3f) return p + (q - p) * (2f / 3f - t) * 6;
    return p;
}