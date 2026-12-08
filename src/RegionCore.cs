using System.Collections.Concurrent;
using TfcViewer.Core;
using TfcViewer.World;
using TfcViewer.Noise;
using TfcViewer.World.Layer;
using TfcViewer.World.Tfg;

namespace TfcViewer.World.Region;

/// <summary>世界生成版本：Tfc = TFC 4.2.x（1.20.1 原版层链）；Tfg = TerraFirmaGreg（TFC 3.2.28 fork + 移植的 4.1.x 层链）</summary>
public enum Worldgen
{
    Tfc,
    Tfg,
}

/// <summary>RegionPartition（等价 TFC record；河流边收集）</summary>
public sealed class RegionPartition
{
    public sealed class Point
    {
        public List<RiverEdge> Rivers { get; } = new();
    }

    public readonly int MinPartX;
    public readonly int MinPartZ;
    private readonly Point[] data;

    public RegionPartition(int cellX, int cellZ)
    {
        MinPartX = Units.CellToPart(cellX);
        MinPartZ = Units.CellToPart(cellZ);
        data = new Point[Units.CELL_WIDTH_IN_PARTITION * Units.CELL_WIDTH_IN_PARTITION];
        for (int i = 0; i < data.Length; i++)
            data[i] = new Point();
    }

    public Point GetFromPart(int partX, int partZ) => data[Index(partX, partZ)];
    public Point Get(int gridX, int gridZ) => data[Index(Units.GridToPart(gridX) - MinPartX, Units.GridToPart(gridZ) - MinPartZ)];

    public bool IsIn(int partX, int partZ)
    {
        int localX = partX - MinPartX;
        int localZ = partZ - MinPartZ;
        return localX >= 0 && localZ >= 0 && localX < Units.CELL_WIDTH_IN_PARTITION && localZ < Units.CELL_WIDTH_IN_PARTITION;
    }

    private int Index(int partX, int partZ)
        => (partX & Units.PARTITION_BIT_MASK) | ((partZ & Units.PARTITION_BIT_MASK) << Units.PARTITION_BITS);
}

/// <summary>简单并发缓存（等价 FastConcurrentCache 语义：key=ChunkPos.asLong）</summary>
public sealed class SimpleCache<T>
{
    private readonly ConcurrentDictionary<long, T> map = new();

    public T? GetIfPresent(int x, int z) => map.TryGetValue(AsLong(x, z), out var v) ? v : default;
    public void Set(int x, int z, T value) => map[AsLong(x, z)] = value;

    private static long AsLong(int x, int z) => (long)x & 0xFFFFFFFFL | ((long)z << 32);
}

/// <summary>BiomeNoise 静态工厂（RegionGenerator 使用的子集）</summary>
public static class BiomeNoise
{
    public static Cellular2D ContinentCellNoise(float scaleFactor, long seed)
        // fork 的 RegionGenerator: new Cellular2D(random.nextLong()).spread(0.010416666977107525)
        // —— 单参构造 => 采样邻域 sample=1（3x3）。用 2 会搜到 3x3 之外的更近中心，
        // 在 Voronoi 临界点上翻转 cell 归属（实测 (-20,-100) 会错判）。
        => new Cellular2D(seed, 1).Spread(scaleFactor / Units.CELL_WIDTH_IN_GRID);

    public static Noise2D ActiveHotSpots(long seed)
    {
        const double horizontalScale = 0.003;
        const double cutoff = 0.75;
        const double rescale = 7.2;
        return new OpenSimplex2D(seed).Map(y =>
        {
            y = y > cutoff ? y - cutoff : 0;
            return y * rescale;
        }).Octaves(3).Spread(horizontalScale);
    }

    public static Noise2D DormantHotSpots(long seed)
        => HotSpotWarp(ActiveHotSpots(seed), PlateRegions(seed), 1024, 0).Map(y => Math.Max(y - 0.1, 0) * 1.111);

    public static Noise2D ExtinctHotSpots(long seed)
        => HotSpotWarp(ActiveHotSpots(seed), PlateRegions(seed), 2048, 0.25).Map(y => Math.Max(y - 0.2, 0) * 1.25);

    public static Noise2D AncientHotSpots(long seed)
        => HotSpotWarp(ActiveHotSpots(seed), PlateRegions(seed), 3072, 0.5).Map(y => Math.Max(y - 0.3, 0) * 1.4286);

    public static Noise2D HotSpotIntensity(long seed)
        => ActiveHotSpots(seed).Max(DormantHotSpots(seed)).Max(ExtinctHotSpots(seed)).Max(AncientHotSpots(seed));

    public static Noise2D HotSpotWarp(Noise2D noiseToWarp, Cellular2D warpCells, int velocityScale, double accelScale)
        => Noise2D.Fn((x, z) =>
        {
            double ux = warpCells.Noise(x, z);
            double uz = (Math.Abs(ux * 16) % 1 > 0.5 ? 1 : -1) * (ux * 256) % 1;

            int sx = ux > 0 ? 1 : -1;
            int sz = uz > 0 ? 1 : -1;
            double vx = (ux + sx) * velocityScale;
            double vz = (uz + sz) * velocityScale;

            double ax = -(vz) * accelScale;
            double az = vx * accelScale;

            var cell = warpCells.GetCell(x, z);
            double scale = Mth.ClampedMap(cell.f2 - cell.f1, 0, 0.002, 0, 1);

            return noiseToWarp.Noise(x + vx + ax, z + vz + az) * scale;
        });

    public static Noise2D HotSpotAge(long seed)
        => MapAges(ActiveHotSpots(seed), DormantHotSpots(seed), ExtinctHotSpots(seed), AncientHotSpots(seed));

    public static Noise2D MapAges(Noise2D activeNoise, Noise2D youngNoise, Noise2D oldNoise, Noise2D oldestNoise)
        => Noise2D.Fn((x, z) =>
        {
            double active = activeNoise.Noise(x, z);
            double young = youngNoise.Noise(x, z);
            double old = oldNoise.Noise(x, z);
            double oldest = oldestNoise.Noise(x, z);

            if (Math.Max(Math.Max(active, young), Math.Max(old, oldest)) <= -0.8) return 0;
            else if (active > young && active > old && active > oldest) return 1;
            else if (young > active && young > old && young > oldest) return 2;
            else if (old > young && old > oldest && old > active) return 3;
            else if (oldest > young && oldest > old && oldest > active) return 4;
            else return 0;
        });

    public static Cellular2D PlateRegions(long seed)
        => new Cellular2D(seed).Spread(0.00590625f / Units.CELL_WIDTH_IN_GRID);
}

/// <summary>RegionGenerator（等价 TFC；离线视图主入口）</summary>
	public sealed class RegionGenerator
	{
		public enum Task
		{
			Init,
			AnnotateDistanceToCellEdge,
			AnnotateBoundaryTypes,
			AddContinents,
			FloodFillSmallOceans,
			AddHotspots,
			AnnotateDistanceToOcean,
			AnnotateDistanceToDeepOcean,
			AnnotateBaseLandHeight,
			AnnotateDistanceToWestCoast,
			AddMountains,
			AddIslands,
			AnnotateBiomeAltitude,
			AnnotateClimate,
			ChooseRocks,
			AnnotateKarstSurface,
			AddRiversAndLakes,
			ChooseBiomes
		}

		public sealed class Context
		{
			public readonly Cellular2D.Cell RegionCell;

			public readonly RandomSource Random;

			public readonly Region Region;

			private readonly RegionGenerator generator;

			public RegionGenerator Generator => generator;

			public Settings Settings => generator.Settings;

			public Context(RegionGenerator generator, Cellular2D.Cell regionCell, Seed seed)
			{
				this.generator = generator;
				RegionCell = regionCell;
				Region = new Region(regionCell);
				long seed2 = generator.regionSeed ^ (BitConverter.SingleToInt32Bits((float)regionCell.noise) * 7189234123L);
				generator.LastRegionSeed = seed2; // 诊断用：反解 rngSeed 时需要复现该区域的随机流
				generator.LastRegion = Region;
				Random = new XoroshiroRandomSource(seed2);
			}

			public Context RunTasks()
			{
				RegionTask[] tasks = generator.tasks;
				foreach (RegionTask regionTask in tasks)
				{
					regionTask.Apply(this);
					if (Environment.GetEnvironmentVariable("TFC_TASK_LOG") != null || File.Exists("/tmp/cs_task_marker"))
					{
						RandomSource randomSource = RandomSourceDump.TryClone(Random);
						File.AppendAllText(Path.Combine(Path.GetTempPath(), "cs_tasks.log"), $"[TASK] {regionTask.GetType().Name} draws={(Random as XoroshiroRandomSource)?.DrawCount} probeNL={randomSource.NextLong()}\n");
					}
				}
				return this;
			}
		}

		private static readonly RegionTask[] TASKS = new RegionTask[18]
		{
			Init.Instance,
			AnnotateDistanceToCellEdge.Instance,
			AnnotateBoundaryTypes.Instance,
			AddContinentsAndSetOceanDepths.Instance,
			FloodFillSmallOceans.Instance,
			AddHotspots.Instance,
			AnnotateDistanceToOcean.Instance,
			AnnotateDistanceToDeepOcean.Instance,
			AnnotateBaseLandHeight.Instance,
			AnnotateDistanceToWestCoast.Instance,
			AddMountainsAndBarrierIslands.Instance,
			AddIslands.Instance,
			AnnotateBiomeAltitude.Instance,
			AnnotateClimate.Instance,
			ChooseRocks.Instance,
			KarstSurfaceRocks.Instance,
			AddRiversAndLakes.Instance,
			ChooseBiomes.Instance
		};

		private static readonly RegionTask[] TFG_TASKS = new RegionTask[16]
		{
			TfgInit.Instance,
			TfgAddContinents.Instance,
			AnnotateDistanceToCellEdge.Instance,
			FloodFillSmallOceans.Instance,
			TfgAddIslands.Instance,
			TfgAddHotspots.Instance,
			TfgAnnotateDistanceToOcean.Instance,
			AnnotateBaseLandHeight.Instance,
			TfgAnnotateDistanceToWestCoast.Instance,
			TfgAddMountains.Instance,
			AnnotateBiomeAltitude.Instance,
			TfgAnnotateClimate.Instance,
			TfgChooseRocks.Instance,
			TfgKarstSurfaceRocks.Instance,
			TfgChooseBiomes.Instance,
			TfgAddRiversAndLakes.Instance
		};

		/// <summary>诊断用：最近一次 Context 构造用的区域随机种子</summary>
		public long LastRegionSeed;

		/// <summary>诊断用：最近一次生成的区域</summary>
		public Region? LastRegion;

		public readonly Cellular2D CellNoise;

		public readonly Noise2D ContinentNoise;

		public readonly Noise2D TemperatureNoise;

		public readonly Noise2D OceanicInfluenceNoise;

		public readonly Noise2D RainfallNoise;

		public readonly Noise2D RainfallVarianceNoise;

		public readonly Settings Settings;

		public readonly Noise2D HotSpotAgeNoise;

		public readonly Noise2D HotSpotIntensityNoise;

		public readonly Cellular2D PlateRegionNoise;

		public readonly Area BiomeArea;

		public readonly Area RockArea;

		public readonly Worldgen Worldgen;

		public readonly TFGCellular2D? TfgPlateRegionNoise;

		private readonly RegionTask[] tasks;

		private readonly Seed seed;

		/// <summary>传给 Region.Context 的种子：TFC=levelSeed；TFG=fork 的 random.nextLong()（≠ levelSeed）</summary>
		private readonly long regionSeed;

		private readonly SimpleCache<Region> cellCache = new SimpleCache<Region>();

		private readonly SimpleCache<RegionPartition> partitionCache = new SimpleCache<RegionPartition>();

		private Area? biomeLayerArea;

		private static int _regionCreateCount;

		private static int _regionGetOrCreateCalls;

		public Seed Seed => seed;

		public Area BiomeLayerArea => biomeLayerArea ?? (biomeLayerArea = CreateBiomeLayer());

		/// <summary>biome 层链的 worldSeed（TFG：构造时从主随机流取，已新开一条流建链；TFC 分支为 0）</summary>
		public long BiomeLayerWorldSeed { get; private set; }

		/// <summary>
		/// 创建 biome 层链（仅 TFC 分支惰性调用；TFG 在构造末尾已建好）。
		/// <para>TFC 分支的 seed 取法尚未按 Java 顺序对齐（Java 同样是
		/// <c>createRegionBiomeLayer(generator, random.nextLong())</c>，即取一个 long 新开一条流）。
		/// 改这个会改变 TFC 基线 md5，留待 P1 拍板后一起改。</para>
		/// </summary>
		private Area CreateBiomeLayer()
			=> ((Worldgen == Worldgen.Tfg) ? TfgLayers.CreateRegionBiomeLayer(this, seed) : TFCLayers.CreateRegionBiomeLayer(this, seed))();

		private static double Triangle(double frequency, double value)
		{
			return Math.Abs(4.0 * frequency * value + 1.0 - (double)(4f * (float)Mth.Floor(frequency * value + 0.75))) - 1.0;
		}

		private static Noise2D BaseNoise(bool axisIsX, float scale, float constant)
		{
			float frequency = 128f / (2f * scale);
			if (scale != 0f)
			{
				if (!axisIsX)
				{
					return Noise2D.Fn((double x, double z) => Triangle(frequency, z));
				}
				return Noise2D.Fn((double x, double z) => Triangle(frequency, x));
			}
			return Noise2D.Fn((double x, double z) => constant);
		}

		public RegionGenerator(Settings settings, Seed seed, Worldgen worldgen = Worldgen.Tfc)
		{
			// TFG fork 的 rock_layer_settings 是 11 层（与 TFC 4.x 的 12 层不同），否则 rock id 解出的岩石全错位
			Settings = (worldgen == Worldgen.Tfg) ? settings with { RockLayerSettings = TfcViewer.World.Defaults.TfgRockLayerSettings() } : settings;
			this.seed = seed;
			// region 半径：TFG fork(3.2.x)=CELL+4=100（201x201），TFC 4.x=CELL+5=101（203x203）
			Units.RegionRadiusInGrid = (worldgen == Worldgen.Tfg) ? Units.CELL_WIDTH_IN_GRID + 4 : Units.CELL_WIDTH_IN_GRID + 5;
			Worldgen = worldgen;
			tasks = ((worldgen == Worldgen.Tfg) ? TFG_TASKS : TASKS);
			regionSeed = seed.SeedValue;
			if (worldgen == Worldgen.Tfg)
			{
				// fork 3.2.28 RegionGenerator.<init>：this.seed = nextLong → CellNoise(nextLong) → continent(nextLong) → temp(nextInt) → rain(nextInt)
				regionSeed = seed.Next();
				CellNoise = BiomeNoise.ContinentCellNoise(1f, seed.Next());
				float minTfg = settings.Continentalness * 10f - 2.5f;
				ContinentNoise = CellNoise.Then((Cellular2D.Cell c) => 1.0 - c.f1 / (0.3700000047683716 + c.f2)).LazyProduct(new OpenSimplex2D(seed.Next()).Spread(0.23999999463558197).Scaled(minTfg, 8.699999809265137).Octaves(4));
				TemperatureNoise = BaseNoise(axisIsX: false, settings.TemperatureScale, settings.TemperatureConstant).Scaled(-20.0, 30.0).Add(new OpenSimplex2D(seed.NextInt()).Octaves(2).Spread(0.15000000596046448).Scaled(-3.0, 3.0));
				RainfallNoise = BaseNoise(axisIsX: true, settings.RainfallScale, settings.RainfallConstant).Scaled(0.0, 500.0).Add(new OpenSimplex2D(seed.NextInt()).Octaves(2).Spread(0.15000000596046448).Scaled(-80.0, 40.0));
				OceanicInfluenceNoise = new OpenSimplex2D(seed.SeedValue).Spread(0.019999999552965164);
				RainfallVarianceNoise = Noise2D.Fn((double x, double z) => 0.0);
				HotSpotAgeNoise = TFGBiomeNoise.HotSpotAge(seed.SeedValue).Spread(128.0);
				HotSpotIntensityNoise = TFGBiomeNoise.HotSpotIntensity(seed.SeedValue).Spread(128.0);
				TfgPlateRegionNoise = TFGBiomeNoise.PlateRegions(seed.SeedValue).Spread(128.0);
				PlateRegionNoise = BiomeNoise.PlateRegions(seed.SeedValue).Spread(128.0);
				Area.Factory bioFac = TFCLayers.CreateUniformLayer(seed, 2);
				Area.Factory rockFac = TFCLayers.CreateUniformLayer(seed, 3);
				BiomeArea = bioFac();
				RockArea = rockFac();
				// Java TFCChunkGenerator.initRandomState 的后续顺序（流位置必须对齐！）：
				//   RegionChunkDataGenerator.create(random.nextLong(), ...)                     ← 吃掉 1 个 long
				//   TFGLayers.createRegionBiomeLayer(regionGenerator, random.nextLong())        ← 再取 1 个 long 作 worldSeed
				// 后者内部用 Seed.of(worldSeed) **新开一条流**再 next() 十次。
				// 之前直接用原流的后续 long 当层 seed，导致十层 seed 全错。
				seed.Next();
				BiomeLayerWorldSeed = seed.Next();
				biomeLayerArea = TfgLayers.CreateRegionBiomeLayer(this, Seed.Of(BiomeLayerWorldSeed))();
				return;
			}
			CellNoise = ContinentCellNoise(1f);
			float num2 = settings.Continentalness * 10f - 2.5f;
			ContinentNoise = CellNoise.Then((Cellular2D.Cell c) => 1.0 - c.f1 / (0.3700000047683716 + c.f2)).LazyProduct(new OpenSimplex2D(seed.Next()).Spread(0.23999999463558197).Scaled(num2, 8.699999809265137).Octaves(4));
			TemperatureNoise = BaseNoise(axisIsX: false, settings.TemperatureScale, settings.TemperatureConstant).Scaled(-20.0, 30.0).Add(new OpenSimplex2D(seed.Next()).Octaves(2).Spread(0.15000000596046448).Scaled(-3.0, 3.0));
			OceanicInfluenceNoise = new OpenSimplex2D(seed.Next()).Spread(0.019999999552965164);
			RainfallNoise = BaseNoise(axisIsX: true, settings.RainfallScale, settings.RainfallConstant).Scaled(0.0, 500.0).Add(new OpenSimplex2D(seed.Next()).Octaves(2).Spread(0.15000000596046448).Scaled(-80.0, 40.0));
			RainfallVarianceNoise = new OpenSimplex2D(seed.Next()).Octaves(2).Spread(0.10000000149011612).Scaled(0.0, 20.0);
			if (worldgen == Worldgen.Tfg)
			{
				HotSpotAgeNoise = TFGBiomeNoise.HotSpotAge(seed.SeedValue).Spread(128.0);
				HotSpotIntensityNoise = TFGBiomeNoise.HotSpotIntensity(seed.SeedValue).Spread(128.0);
				TfgPlateRegionNoise = TFGBiomeNoise.PlateRegions(seed.SeedValue).Spread(128.0);
				PlateRegionNoise = BiomeNoise.PlateRegions(seed.SeedValue).Spread(128.0);
			}
			else
			{
				HotSpotAgeNoise = BiomeNoise.HotSpotAge(seed.SeedValue).Spread(128.0);
				HotSpotIntensityNoise = BiomeNoise.HotSpotIntensity(seed.SeedValue).Spread(128.0);
				PlateRegionNoise = BiomeNoise.PlateRegions(seed.SeedValue).Spread(128.0);
			}
			Area.Factory factory3 = TFCLayers.CreateUniformLayer(seed, 2);
			Area.Factory factory4 = TFCLayers.CreateUniformLayer(seed, 3);
			BiomeArea = factory3();
			RockArea = factory4();
			seed.Next();
			seed.Next();
			seed.Next();
			seed.Next();
			seed.Next();
		}

		public Cellular2D ContinentCellNoise(float scaleFactor)
		{
			return BiomeNoise.ContinentCellNoise(scaleFactor, seed.SeedValue);
		}

		public double GetDivergence(Region.RegionPoint point)
		{
			Cellular2D.Cell cell = CellNoise.GetCell(point.X, point.Z);
			double x = cell.x;
			double y = cell.y;
			double nx = cell.nx;
			double ny = cell.ny;
			Cellular2D.Cell cell2 = CellNoise.GetCell(nx, ny);
			double vX = GetVX(cell.noise);
			double vY = GetVY(cell.noise);
			double vX2 = GetVX(cell2.noise);
			double vY2 = GetVY(cell2.noise);
			double divergence = GetDivergence(x, nx, vX, vX2);
			double divergence2 = GetDivergence(y, ny, vY, vY2);
			return divergence + divergence2;
		}

		public static double GetDivergence(double x0, double x1, double v0, double v1)
		{
			double num = v1 - v0;
			if (!(x0 < x1))
			{
				return 0.0 - num;
			}
			return num;
		}

		public double GetVX(double noise)
		{
			return Helpers.HashDouble(noise, 95274);
		}

		public double GetVY(double noise)
		{
			return Helpers.HashDouble(noise, 894824);
		}

		public float ContinentFactor(Region.RegionPoint point)
		{
			if (Settings.FiniteContinents)
			{
				int rainfallScale = Settings.RainfallScale;
				int temperatureScale = Settings.TemperatureScale;
				return Math.Min((rainfallScale == 0) ? 1f : Mth.ClampedMap(Math.Abs(Units.GridToBlock(point.X)), rainfallScale, 1.2f * (float)rainfallScale, 1f, 0f), (temperatureScale == 0) ? 1f : Mth.ClampedMap(Math.Abs((float)Units.GridToBlock(point.Z) - 0.5f * (float)temperatureScale), temperatureScale, 1.2f * (float)temperatureScale, 1f, 0f));
			}
			return 1f;
		}

		public RockSettings GetSurfaceRock(Region.RegionPoint point)
		{
			return Settings.RockLayerSettings.SampleAtLayer(point.Rock, 0);
		}

		public RegionPartition.Point GetOrCreatePartitionPoint(int gridX, int gridZ)
		{
			return GetOrCreatePartition(gridX, gridZ).Get(gridX, gridZ);
		}

		private RegionPartition GetOrCreatePartition(int gridX, int gridZ)
		{
			int num = Units.GridToCell(gridX);
			int num2 = Units.GridToCell(gridZ);
			RegionPartition regionPartition = partitionCache.GetIfPresent(num, num2);
			if (regionPartition == null)
			{
				regionPartition = CreatePartition(num, num2);
				partitionCache.Set(num, num2, regionPartition);
			}
			return regionPartition;
		}

		private RegionPartition CreatePartition(int cellX, int cellZ)
		{
			List<Region> allRegionsIn3x3CellArea = GetAllRegionsIn3x3CellArea(cellX, cellZ);
			RegionPartition regionPartition = new RegionPartition(cellX, cellZ);
			foreach (Region item in allRegionsIn3x3CellArea)
			{
				foreach (RiverEdge river in item.Rivers)
				{
					for (int i = river.MinPartX; i <= river.MaxPartX; i++)
					{
						for (int j = river.MinPartZ; j <= river.MaxPartZ; j++)
						{
							if (regionPartition.IsIn(i, j))
							{
								regionPartition.GetFromPart(i, j).Rivers.Add(river);
							}
						}
					}
				}
			}
			return regionPartition;
		}

		private List<Region> GetAllRegionsIn3x3CellArea(int cellX, int cellZ)
		{
			List<Region> list = new List<Region>(9);
			for (int i = -1; i <= 1; i++)
			{
				for (int j = -1; j <= 1; j++)
				{
					int gridX = Units.CellToGrid(cellX + i);
					int gridZ = Units.CellToGrid(cellZ + j);
					Cellular2D.Cell cell = SampleCell(gridX, gridZ);
					list.Add(GetOrCreateRegion(gridX, gridZ, cell));
				}
			}
			return list;
		}

		public Region.RegionPoint GetOrCreateRegionPoint(int gridX, int gridZ)
		{
			return GetOrCreateRegion(gridX, gridZ).AtOrThrow(gridX, gridZ);
		}

		internal int PeekDataLength(Region.RegionPoint p)
		{
			return GetOrCreateRegion(p.X, p.Z).DataLength;
		}

		public Region GetOrCreateRegion(int gridX, int gridZ)
		{
			if (Environment.GetEnvironmentVariable("TFC_DEBUG_RIVER") != null)
			{
				Interlocked.Increment(ref _regionGetOrCreateCalls);
			}
			return GetOrCreateRegion(gridX, gridZ, SampleCell(gridX, gridZ));
		}

		private Region GetOrCreateRegion(int gridX, int gridZ, Cellular2D.Cell cell)
		{
			int x = BitConverter.SingleToInt32Bits((float)cell.x);
			int z = BitConverter.SingleToInt32Bits((float)cell.y);
			Region region = cellCache.GetIfPresent(x, z);
			if (region == null)
			{
				if (Environment.GetEnvironmentVariable("TFC_DEBUG_RIVER") != null)
				{
					Interlocked.Increment(ref _regionCreateCount);
				}
				region = CreateRegion(cell);
				cellCache.Set(x, z, region);
			}
			return region;
		}

		private Region CreateRegion(Cellular2D.Cell regionCell)
		{
			if (Environment.GetEnvironmentVariable("TFC_DEBUG_RIVER") != null)
			{
				int value = BitConverter.SingleToInt32Bits((float)regionCell.x);
				int value2 = BitConverter.SingleToInt32Bits((float)regionCell.y);
				Console.Error.WriteLine($"[REGION-DBG] Creating region cell=({value},{value2})");
			}
			return new Context(this, regionCell, seed).RunTasks().Region;
		}

		public Cellular2D.Cell SampleCell(int gridX, int gridZ)
		{
			return CellNoise.GetCell(gridX, gridZ);
		}
	}

public interface RegionTask
{
    void Apply(RegionGenerator.Context context);
}