// TFG 噪声移植（TerraFirmaGreg su.terrafirmagreg.core.world.new_ow_wg.noise 包）。
// 来源：javap -p -c 反编译字节码（noise 包，共 19 个文件）。
// 全部常量逐字照抄字节码 ldc/ldc2_w；float 按 float 转（0.05f → 0.05000000074505806d 这类是 float→double 拓宽后的十进制写法）。
// Java 方法名一律改为 C# PascalCase（Noise→Noise、cell→Cell、spread→Spread 等），类名与 Java 完全一致。
// 未翻译/存疑项见文件尾《翻译报告》注释；运行时验证见任务报告。
using TfcViewer.Core;
using TfcViewer.Noise;

namespace TfcViewer.World.Tfg;

/// <summary>
/// 对应 Java：su.terrafirmagreg.core.world.new_ow_wg.noise.TFGNoiseHelpers。
/// 依据：javap_tfg/noise/TFGNoiseHelpers.txt（clampedScaled/max/min/slopedCliffMap/stretchZ/stretchX/addConstant/cliffMap/triangle/diamondAngle/adjustAverageTemperatureByElevation + lambda$* 共 8 个）。
/// Max/Min/StretchX/StretchZ/AddConstant 与 viewer Noise2D 同名方法语义逐字节一致（对照 tfgcore Noise2D 的 lambda$add$8/lambda$min$2/lambda$max$1/lambda$stretchX$5/lambda$stretchZ$4），直接委托。
/// 注意：TFG 的 clampedScaled 带钳制（lambda$clampedScaled$0 以 Mth.m_14008_ 收尾），与 viewer Noise2D.ClampedScaled（只做 affine、无钳制）不同，此处按字节码实现为 Affine+Clamped。
/// </summary>
public static class TFGNoiseHelpers
{
    /// <summary>对应 Java TFGNoiseHelpers.clampedScaled(Noise2D, double, double, double, double)。scale=(max-min)/(oldMax-oldMin)，shift=min-oldMin*scale，然后按 lambda$clampedScaled$0 做 clamp。</summary>
    public static Noise2D ClampedScaled(Noise2D noise, double oldMin, double oldMax, double min, double max)
    {
        double scale = (max - min) / (oldMax - oldMin);
        double shift = min - oldMin * scale;
        return noise.Affine(scale, shift).Clamped(min, max);
    }

    /// <summary>对应 Java TFGNoiseHelpers.max。依据 lambda$max$1：Math.max(a, b)。</summary>
    public static Noise2D Max(Noise2D a, Noise2D b) => a.Max(b);

    /// <summary>对应 Java TFGNoiseHelpers.min。依据 lambda$min$2：Math.min(a, b)。</summary>
    public static Noise2D Min(Noise2D a, Noise2D b) => a.Min(b);

    /// <summary>对应 Java TFGNoiseHelpers.slopedCliffMap(a, b, c, d)。依据 lambda$slopedCliffMap$3：a&gt;b+c 返回 a+c；a&gt;b 返回 a+min((a-b)*d, c)；否则返回 a。</summary>
    public static Noise2D SlopedCliffMap(Noise2D a, Noise2D b, Noise2D c, Noise2D d)
        => Noise2D.Fn((x, z) =>
        {
            double va = a.Noise(x, z);
            double vb = b.Noise(x, z);
            double vc = c.Noise(x, z);
            double vd = d.Noise(x, z);
            if (va > vb + vc) return va + vc;
            if (va > vb) return va + Math.Min((va - vb) * vd, vc);
            return va;
        });

    /// <summary>对应 Java TFGNoiseHelpers.stretchZ。依据 lambda$stretchZ$4：noise(x, z/stretch)。</summary>
    public static Noise2D StretchZ(Noise2D noise, double stretch) => noise.StretchZ(stretch);

    /// <summary>对应 Java TFGNoiseHelpers.stretchX。依据 lambda$stretchX$5：noise(x/stretch, z)。</summary>
    public static Noise2D StretchX(Noise2D noise, double stretch) => noise.StretchX(stretch);

    /// <summary>对应 Java TFGNoiseHelpers.addConstant。依据 lambda$addConstant$6：noise(x,z)+c。</summary>
    public static Noise2D AddConstant(Noise2D noise, double constant) => noise.AddConstant(constant);

    /// <summary>对应 Java TFGNoiseHelpers.cliffMap(a, b, c)。依据 lambda$cliffMap$7：v=a.noise；v&gt;b.noise 返回 v+c.noise，否则返回 v。</summary>
    public static Noise2D CliffMap(Noise2D a, Noise2D b, Noise2D c)
        => Noise2D.Fn((x, z) =>
        {
            double v = a.Noise(x, z);
            if (v > b.Noise(x, z)) return v + c.Noise(x, z);
            return v;
        });

    /// <summary>
    /// 对应 Java TFGNoiseHelpers.triangle(double, double, double, double)。
    /// 逐字转写字节码栈操作：a=(4*p2*p3+1)；b=(int)floor(4*p2*p3+0.75)；返回 p1+p1*(|p0-a*b|-1)（即 p1*|p0-a*b|）。
    /// 其中 m_14107_ 为 Mth.floor(double):int（取整语义用 (int)Math.Floor 还原，负数不能截断）。
    /// </summary>
    public static double Triangle(double p0, double p1, double p2, double p3)
    {
        double a = 4.0d * p2 * p3 + 1.0d;
        double b = (double)(int)Math.Floor(4.0d * p2 * p3 + 0.75d);
        return p1 + p1 * (Math.Abs(p0 - a * b) - 1.0d);
    }

    /// <summary>对应 Java TFGNoiseHelpers.diamondAngle。与 viewer Helpers.DiamondAngle 逐分支一致，此处按 TFG 类名保留。</summary>
    public static double DiamondAngle(double x, double y)
    {
        if (y >= 0)
            return x >= 0 ? y / (x + y) : 1 - x / (-x + y);
        else
            return x < 0 ? 2 - y / (-x - y) : 3 + x / (x - y);
    }

    /// <summary>对应 Java TFGNoiseHelpers.adjustAverageTemperatureByElevation(int, float, float)：temp-clamp((elev-base)*0.16225f, 0, 17.822f)。</summary>
    public static float AdjustAverageTemperatureByElevation(int elevation, float temp, float baseHeight)
        => temp - Mth.Clamp((elevation - baseHeight) * 0.16225f, 0f, 17.822f);
}

/// <summary>
/// 对应 Java：su.terrafirmagreg.core.world.new_ow_wg.noise.TFGCellular2D（implements Noise2D）。
/// 依据：javap_tfg/noise/TFGCellular2D.txt（构造器×3、noise、spread×2、then、cell、lambda$then$0）。
/// 注意与 viewer Cellular2D 的差异（均按字节码保留）：循环初值 xPrimed=(xr-1)*prime（与 sample 无关，sample=2 时与步进错一位，照抄）；
/// f2 只记 max(min(f2,new),f1)，不跟踪邻居中心；noise 用 float 语义 hash*4.656613E-10f 再转 double；记录 8 字段无 nx/ny。
/// </summary>
public sealed class TFGCellular2D : Noise2D
{
    /// <summary>对应 Java：su.terrafirmagreg.core.world.new_ow_wg.noise.TFGCellular2D$TFGCell（record，8 字段）。依据 TFGCellular2D$TFGCell.txt。</summary>
    public sealed record TFGCell(double X, double Y, int Cx, int Cy, double F1, double F2, double Noise, double Angle);

    private const int PrimeX = 501125321;
    private const int PrimeY = 1136930381;

    private readonly int seed;
    private readonly double jitter;
    private readonly int sample;
    private double frequency;

    /// <summary>对应 Java TFGCellular2D(long)：jitter=0.43701595f，sample=1。</summary>
    public TFGCellular2D(long seed) : this(seed, 0.43701595f, 1) { }

    /// <summary>对应 Java TFGCellular2D(long, int)：jitter=0.43701595f。</summary>
    public TFGCellular2D(long seed, int sample) : this(seed, 0.43701595f, sample) { }

    /// <summary>对应 Java TFGCellular2D(long, float, int)：seed 经 HashCommon.long2int 折叠（即 (int)(seed ^ (seed &gt;&gt;&gt; 32))），frequency=1。</summary>
    public TFGCellular2D(long seed, float jitter, int sample)
    {
        this.seed = (int)(seed ^ (seed >> 32));
        this.jitter = jitter;
        this.sample = sample;
        this.frequency = 1;
    }

    /// <summary>对应 Java TFGCellular2D.noise(double, double)：cell(x,z).noise()。</summary>
    public override double Noise(double x, double z) => Cell(x, z).Noise;

    /// <summary>对应 Java TFGCellular2D.spread(double)：frequency*=s，返回 this（可变）。另有桥接重载 spread(D)LNoise2D，C# 中对 Noise2D 类型引用会自动走基类 Spread。</summary>
    public new TFGCellular2D Spread(double scaleFactor)
    {
        frequency *= scaleFactor;
        return this;
    }

    /// <summary>对应 Java TFGCellular2D.then(ToDoubleFunction)：依据 lambda$then$0，f(cell(x,z))。</summary>
    public Noise2D Then(Func<TFGCell, double> f) => Noise2D.Fn((x, z) => f(Cell(x, z)));

    /// <summary>对应 Java TFGCellular2D.cell(double, double)。常量 501125321/1136930381、初值 (xr-1)*prime、(yr-1)*prime 均照抄。</summary>
    public TFGCell Cell(double x, double z)
    {
        x *= frequency;
        z *= frequency;

        int xr = FNLite.FastFloor(x);
        int yr = FNLite.FastFloor(z);

        double distance0 = double.MaxValue;
        double distance1 = double.MaxValue;
        double angle = -1.0d;
        double thisCenterX = 0;
        double thisCenterY = 0;
        int closestHash = 0;
        int cx = 0;
        int cy = 0;

        int xPrimed = (xr - 1) * PrimeX;
        int yPrimedBase = (yr - 1) * PrimeY;

        for (int xi = xr - sample; xi <= xr + sample; xi++)
        {
            int yPrimed = yPrimedBase;
            for (int yi = yr - sample; yi <= yr + sample; yi++)
            {
                int hash = FNLite.Hash(seed, xPrimed, yPrimed);
                int idx = hash & (255 << 1);

                double vecX = xi + FNLite.RandVecs2D[idx] * jitter;
                double vecY = yi + FNLite.RandVecs2D[idx | 1] * jitter;

                double dx = vecX - x;
                double dy = vecY - z;
                double newAngle = TFGNoiseHelpers.DiamondAngle(dx, dy);
                double newDistance = dx * dx + dy * dy;

                distance1 = FNLite.FastMax(FNLite.FastMin(distance1, newDistance), distance0);
                if (newDistance < distance0)
                {
                    distance0 = newDistance;
                    angle = newAngle;
                    closestHash = hash;
                    thisCenterX = vecX;
                    thisCenterY = vecY;
                    cx = xi;
                    cy = yi;
                }
                yPrimed += PrimeY;
            }
            xPrimed += PrimeX;
        }

        // float 语义：(float)hash * 4.656613E-10f（= (float)(1/2^31)），再 f2d。照抄字节码 i2f/ldc/fmul/f2d。
        float noiseF = unchecked((float)closestHash * 4.656613E-10f);
        return new TFGCell(
            thisCenterX / frequency, thisCenterY / frequency,
            cx, cy,
            distance0, distance1,
            (double)noiseF, angle);
    }
}

/// <summary>
/// 对应 Java：su.terrafirmagreg.core.world.new_ow_wg.noise.TFGBiomeNoise（全静态工厂）。
/// 依据：javap_tfg/noise/TFGBiomeNoise.txt（含文末 lambda$* 共 56 个私有静态方法体，全部逐字转写）。
/// Mth 映射：m_144914_→Mth.Map，m_144851_→Mth.ClampedMap，m_14008_→Mth.Clamp，m_14139_→Mth.Lerp，
/// m_14036_→Mth.Clamp(float)，m_184637_→Mth.ClampedMap(float)，m_14107_→(int)Math.Floor。
/// TFC BiomeNoise.hills(JII)（lowerTerrace/upperTerrace/iceSheet* 用到）按 tfgcore 字节码内联为私有 Hills 方法。
/// OpenSimplex2D.warped（火山系用到）依赖 FastNoiseLite.DomainWarp，viewer 的 FNLite 无此实现：
/// 私有 Warped 扩展保持调用形状、运行时抛 NotSupportedException（见方法注释）。
/// Noise3D（cliffNoise 及 ShoreNoise 采样器用到）viewer 无实现：本文件底部提供最小抽象 + 抛异常的 OpenSimplex3D 存根。
/// </summary>
public static class TFGBiomeNoise
{
    /// <summary>对应 Java BiomeNoise.hills(long,int,int)（tfgcore 实测）：octaves(4).spread(0.05000000074505806).scaled(63+a,63+b)。TFGBiomeNoise.lowerTerraceNoise/upperTerraceNoise/iceSheetSurfaceHeight 等直接调用它。</summary>
    private static Noise2D Hills(long seed, int a, int b)
        => new OpenSimplex2D(seed).Octaves(4).Spread(0.05000000074505806d).Scaled(63.0d + a, 63.0d + b);

    /// <summary>对应 Java Noise2D.terraces(int) 默认方法（tfgcore 实测 lambda$terraces$3）：d=0.5*n+0.5；i=(int)(d*count)（Java d2i 截断，C# (int) 同义）；返回 i*2.0/count-1。badlands 用到，viewer Noise2D 无此方法，故私有扩展。</summary>
    private static Noise2D Terraces(this Noise2D self, int count)
        => Noise2D.Fn((x, z) =>
        {
            double d = 0.5d * self.Noise(x, z) + 0.5d;
            int i = (int)(d * count);
            return i * 2.0d / count - 1.0d;
        });

    /// <summary>
    /// 对应 Java Noise2D.warped(OpenSimplex2D) 默认方法形状（tfgcore 实测：设置 warp 侧 fnl 的域扭曲类型/分形/振幅后，用扭曲坐标采样 this）。
    /// viewer 的 FNLite 无 DomainWarp 实现，无法逐字还原，故保留调用形状、运行时抛 NotSupportedException。影响：火山系 6 个方法（active/dormant/extinct/glaciated/sunken/ancientShieldVolcano）。
    /// </summary>
    private static Noise2D Warped(this Noise2D self, OpenSimplex2D warp)
        => throw new NotSupportedException("TFGBiomeNoise.Warped 需要 FastNoiseLite.DomainWarp，viewer 的 FNLite 无此实现（未验证，不瞎造）。");

    /// <summary>对应 Java TFGBiomeNoise.connectedValleyBaseNoise(long)：spread(0.0025)。</summary>
    public static Noise2D ConnectedValleyBaseNoise(long seed)
        => new OpenSimplex2D(seed).Spread(0.0025d);

    /// <summary>对应 Java TFGBiomeNoise.connectedValleyNoise(long)：base.abs()。</summary>
    public static Noise2D ConnectedValleyNoise(long seed) => ConnectedValleyBaseNoise(seed).Abs();

    /// <summary>对应 Java TFGBiomeNoise.flats(long)：octaves(4).spread(0.029999999329447746).scaled(51,71).clamped(63,65)。</summary>
    public static Noise2D Flats(long seed)
        => new OpenSimplex2D(seed).Octaves(4).Spread(0.029999999329447746d).Scaled(51.0d, 71.0d).Clamped(63.0d, 65.0d);

    /// <summary>对应 Java TFGBiomeNoise.saltFlats(long)：octaves(4).spread(0.05000000074505806).scaled(47,73).clamped(61,63)。</summary>
    public static Noise2D SaltFlats(long seed)
        => new OpenSimplex2D(seed).Octaves(4).Spread(0.05000000074505806d).Scaled(47.0d, 73.0d).Clamped(61.0d, 63.0d);

    /// <summary>
    /// 对应 Java TFGBiomeNoise.dunes(long,int,int)。
    /// n1=simplex.spread(0.02).scaled(-3,3)；+静态 lambda$0(x,z)=x/6+20*sin(z/240)；map lambda$1(v)=1.3*|v%5-1|*(2*((v%5-v%1)&lt;=0?0.5:2)-1)；clamped(-1,1)；
    /// lazyProduct(simplex.octaves(4).spread(0.1).scaled(-1,2).clamped(0.4,1))；scaled(63+min,63+max)。
    /// </summary>
    public static Noise2D Dunes(long seed, int min, int max)
    {
        var n1 = new OpenSimplex2D(seed).Spread(0.02d).Scaled(-3.0d, 3.0d)
            .Add(Noise2D.Fn((x, z) => x / 6.0d + 20.0d * Math.Sin(z / 240.0d)))
            .Map(v =>
            {
                double m5 = v % 5.0d;
                double f = m5 - v % 1.0d <= 0 ? 0.5d : 2.0d;
                return 1.3d * Math.Abs(m5 - 1.0d) * (2.0d * f - 1.0d);
            })
            .Clamped(-1.0d, 1.0d);
        var mask = new OpenSimplex2D(seed).Octaves(4).Spread(0.1d).Scaled(-1.0d, 2.0d).Clamped(0.4d, 1.0d);
        return n1.LazyProduct(mask).Scaled(63 + min, 63 + max);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.activeShieldVolcano(long,Noise2D)。
    /// 局部常量 64/178/153/123（dstore 死存照抄为注释，不参与计算；实际映射走 lambda$2）。
    /// base.map(lambda$2: v&lt;0.75→map(v,0,0.75,64,178)；v&lt;0.78→map(v,0.75,0.78,178,153)；否则 map(v,0.78,1,153,123))
    /// + lavaFlow.map(lambda$4: v&gt;0.4→v-0.800000011920929 否则 -v)
    /// + warped 部分：simplex.octaves(4).spread(0.029999999329447746).scaled(-100,100) 被 simplex(seed+1).octaves(4).spread(0.05999999865889549).warped 后 .map(lambda$3: v&lt;0.45?0:1).scaled(-0.4000000059604645,0.800000011920929,-8,8)。
    /// </summary>
    public static Noise2D ActiveShieldVolcano(long seed, Noise2D baseNoise)
    {
        // Java 局部：64.0d/178.0d/153.0d/123.0d（dstore_3/5/7/9，映射用 lambda 常量，此处仅记录）。
        var mapped = baseNoise.Map(v =>
        {
            if (v < 0.75d) return Mth.Map(v, 0.0d, 0.75d, 64.0d, 178.0d);
            if (v < 0.78d) return Mth.Map(v, 0.75d, 0.78d, 178.0d, 153.0d);
            return Mth.Map(v, 0.78d, 1.0d, 153.0d, 123.0d);
        });
        var lava = LavaFlow(seed).Map(v => v > 0.4d ? v - 0.800000011920929d : -v);
        var w1 = new OpenSimplex2D(seed).Octaves(4).Spread(0.029999999329447746d).Scaled(-100.0d, 100.0d);
        var w2 = new OpenSimplex2D(seed + 1).Octaves(4).Spread(0.05999999865889549d);
        var warped = w2.Warped((OpenSimplex2D)w1).Map(v => v < 0.45d ? 0.0d : 1.0d)
            .Scaled(-0.4000000059604645d, 0.800000011920929d, -8.0d, 8.0d);
        return mapped.Add(lava).Add(warped);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.dormantShieldVolcano(long,Noise2D)。
    /// base.map(lambda$5: v&lt;0.45→map(v,0,0.45,72,103)；v&lt;0.7→map(v,0.45,0.7,103,133)；v&lt;0.73→map(v,0.7,0.73,133,113)；v&lt;0.85→map(v,0.73,0.85,113,78)；否则 78)
    /// + warped 部分（seed+43/spread 0.0299…/-100..100；seed+44/spread 0.0599….warped）.map(lambda$6 同 lambda$4 形).scaled(-0.4000000059604645,0.800000011920929,-12,12)。
    /// </summary>
    public static Noise2D DormantShieldVolcano(long seed, Noise2D baseNoise)
    {
        // Java 局部：72.0d/103.0d/133.0d/113.0d/78.0d（死存，仅记录）。
        var mapped = baseNoise.Map(v =>
        {
            if (v < 0.45d) return Mth.Map(v, 0.0d, 0.45d, 72.0d, 103.0d);
            if (v < 0.7d) return Mth.Map(v, 0.45d, 0.7d, 103.0d, 133.0d);
            if (v < 0.73d) return Mth.Map(v, 0.7d, 0.73d, 133.0d, 113.0d);
            if (v < 0.85d) return Mth.Map(v, 0.73d, 0.85d, 113.0d, 78.0d);
            return 78.0d;
        });
        var w1 = new OpenSimplex2D(seed + 43).Octaves(4).Spread(0.029999999329447746d).Scaled(-100.0d, 100.0d);
        var w2 = new OpenSimplex2D(seed + 44).Octaves(4).Spread(0.05999999865889549d);
        var warped = w2.Warped((OpenSimplex2D)w1).Map(v => v > 0.4d ? v - 0.800000011920929d : -v)
            .Scaled(-0.4000000059604645d, 0.800000011920929d, -12.0d, 12.0d);
        return mapped.Add(warped);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.extinctShieldVolcano(long,Noise2D)。
    /// base.map(lambda$7: v&lt;0.4→map(v,0,0.4,69,88)；v&lt;0.6→map(v,0.4,0.6,88,118)；v&lt;0.62→map(v,0.6,0.62,118,88)；v&lt;0.75→map(v,0.62,0.75,88,53)；否则 53)
    /// + warped 部分（seed+43/+44 同 dormant）.map(lambda$8 同 lambda$4 形).scaled(-0.4000000059604645,0.800000011920929,-9,9)。
    /// </summary>
    public static Noise2D ExtinctShieldVolcano(long seed, Noise2D baseNoise)
    {
        // Java 局部：69.0d/88.0d/118.0d/88.0d/53.0d（死存，仅记录）。
        var mapped = baseNoise.Map(v =>
        {
            if (v < 0.4d) return Mth.Map(v, 0.0d, 0.4d, 69.0d, 88.0d);
            if (v < 0.6d) return Mth.Map(v, 0.4d, 0.6d, 88.0d, 118.0d);
            if (v < 0.62d) return Mth.Map(v, 0.6d, 0.62d, 118.0d, 88.0d);
            if (v < 0.75d) return Mth.Map(v, 0.62d, 0.75d, 88.0d, 53.0d);
            return 53.0d;
        });
        var w1 = new OpenSimplex2D(seed + 43).Octaves(4).Spread(0.029999999329447746d).Scaled(-100.0d, 100.0d);
        var w2 = new OpenSimplex2D(seed + 44).Octaves(4).Spread(0.05999999865889549d);
        var warped = w2.Warped((OpenSimplex2D)w1).Map(v => v > 0.4d ? v - 0.800000011920929d : -v)
            .Scaled(-0.4000000059604645d, 0.800000011920929d, -9.0d, 9.0d);
        return mapped.Add(warped);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.glaciatedShieldVolcano(long,Noise2D)。
    /// base.map(lambda$9: v&lt;0.45→map(v,0,0.45,78,133)；v&lt;0.72→map(v,0.45,0.72,133,163)；v&lt;0.74→map(v,0.72,0.74,163,123)；v&lt;0.85→map(v,0.74,0.85,123,113)；否则 113)
    /// + warped 部分（seed+43/spread 0.0299…；seed+44/spread 0.019999999552965164.warped）.map(lambda$10 同 lambda$4 形).scaled(-0.4000000059604645,0.800000011920929,-48,32)。
    /// </summary>
    public static Noise2D GlaciatedShieldVolcano(long seed, Noise2D baseNoise)
    {
        // Java 局部：78.0d/133.0d/163.0d/123.0d/113.0d（死存，仅记录）。
        var mapped = baseNoise.Map(v =>
        {
            if (v < 0.45d) return Mth.Map(v, 0.0d, 0.45d, 78.0d, 133.0d);
            if (v < 0.72d) return Mth.Map(v, 0.45d, 0.72d, 133.0d, 163.0d);
            if (v < 0.74d) return Mth.Map(v, 0.72d, 0.74d, 163.0d, 123.0d);
            if (v < 0.85d) return Mth.Map(v, 0.74d, 0.85d, 123.0d, 113.0d);
            return 113.0d;
        });
        var w1 = new OpenSimplex2D(seed + 43).Octaves(4).Spread(0.029999999329447746d).Scaled(-100.0d, 100.0d);
        var w2 = new OpenSimplex2D(seed + 44).Octaves(4).Spread(0.019999999552965164d);
        var warped = w2.Warped((OpenSimplex2D)w1).Map(v => v > 0.4d ? v - 0.800000011920929d : -v)
            .Scaled(-0.4000000059604645d, 0.800000011920929d, -48.0d, 32.0d);
        return mapped.Add(warped);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.shieldVolcanoIceSheetSurface(long,Noise2D)。
    /// base.map(lambda$11: v&lt;0.9→map(v,0,0.9,0,51) 否则 51) + iceSheetSurfaceHeight(seed)。
    /// </summary>
    public static Noise2D ShieldVolcanoIceSheetSurface(long seed, Noise2D baseNoise)
    {
        // Java 局部：0.0d/51.0d（死存，仅记录）。
        return baseNoise.Map(v => v < 0.9d ? Mth.Map(v, 0.0d, 0.9d, 0.0d, 51.0d) : 51.0d)
            .Add(IceSheetSurfaceHeight(seed));
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.shieldVolcanoGlacierSurface(long,Noise2D)。
    /// simplex.octaves(3).spread(0.05000000074505806).scaled(-5,5) + base.map(lambda$12: v&lt;0.4→3；v&lt;0.58→map(v,0.4,0.58,3,138)；v&lt;0.72→map(v,0.58,0.72,138,155)；v&lt;0.9→map(v,0.72,0.9,155,161)；否则 161)。
    /// </summary>
    public static Noise2D ShieldVolcanoGlacierSurface(long seed, Noise2D baseNoise)
    {
        // Java 局部：3.0d/138.0d/155.0d/161.0d（死存，仅记录）。
        var rough = new OpenSimplex2D(seed).Octaves(3).Spread(0.05000000074505806d).Scaled(-5.0d, 5.0d);
        var mapped = baseNoise.Map(v =>
        {
            if (v < 0.4d) return 3.0d;
            if (v < 0.58d) return Mth.Map(v, 0.4d, 0.58d, 3.0d, 138.0d);
            if (v < 0.72d) return Mth.Map(v, 0.58d, 0.72d, 138.0d, 155.0d);
            if (v < 0.9d) return Mth.Map(v, 0.72d, 0.9d, 155.0d, 161.0d);
            return 161.0d;
        });
        return mapped.Add(rough);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.sunkenShieldVolcano(long,Noise2D)。
    /// base.map(lambda$13: v&lt;0.25→50；v&lt;0.45→map(v,0.25,0.45,50,63)；v&lt;0.6→map(v,0.45,0.6,63,95)；v&lt;0.62→map(v,0.6,0.62,94,80)；v&lt;0.75→map(v,0.62,0.75,80,52)；否则 52)
    /// .lazyProduct(simplex(seed+789913).octaves(2).spread(0.00800000037997961).scaled(0.45,1))
    /// + warped 部分（seed+43/+44）.map(lambda$14 同 lambda$4 形).scaled(-0.4000000059604645,0.800000011920929,-6,6)。
    /// </summary>
    public static Noise2D SunkenShieldVolcano(long seed, Noise2D baseNoise)
    {
        var mapped = baseNoise.Map(v =>
        {
            if (v < 0.25d) return 50.0d;
            if (v < 0.45d) return Mth.Map(v, 0.25d, 0.45d, 50.0d, 63.0d);
            if (v < 0.6d) return Mth.Map(v, 0.45d, 0.6d, 63.0d, 95.0d);
            if (v < 0.62d) return Mth.Map(v, 0.6d, 0.62d, 94.0d, 80.0d);
            if (v < 0.75d) return Mth.Map(v, 0.62d, 0.75d, 80.0d, 52.0d);
            return 52.0d;
        });
        var w1 = new OpenSimplex2D(seed + 43).Octaves(4).Spread(0.029999999329447746d).Scaled(-100.0d, 100.0d);
        var w2 = new OpenSimplex2D(seed + 44).Octaves(4).Spread(0.05999999865889549d);
        var warped = w2.Warped((OpenSimplex2D)w1).Map(v => v > 0.4d ? v - 0.800000011920929d : -v)
            .Scaled(-0.4000000059604645d, 0.800000011920929d, -6.0d, 6.0d);
        var mask = new OpenSimplex2D(seed + 789913).Octaves(2).Spread(0.00800000037997961d).Scaled(0.45d, 1.0d);
        return mapped.LazyProduct(mask).Add(warped);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.ancientShieldVolcano(long,double,double,Noise2D)。
    /// base.map(lambda$15: v&lt;0.15→90；v&lt;0.6→map(v,0.15,0.6,90,130)；v&lt;0.63→map(v,0.6,0.63,129,108)；v&lt;0.7→map(v,0.63,0.7,108,90)；否则 90)
    /// .lazyProduct(simplex(seed+789913).octaves(2).spread(0.00800000037997961).scaled(0.6,1))
    /// .min(simplex(seed+90183).spread(0.01).ridged().octaves(3).scaled(arg3*2.2, arg2))
    /// + warped 部分（seed+43/+44）.map(lambda$16 同 lambda$4 形).scaled(-0.4000000059604645,0.800000011920929,-20,0)。
    /// </summary>
    public static Noise2D AncientShieldVolcano(long seed, double arg2, double arg3, Noise2D baseNoise)
    {
        var mapped = baseNoise.Map(v =>
        {
            if (v < 0.15d) return 90.0d;
            if (v < 0.6d) return Mth.Map(v, 0.15d, 0.6d, 90.0d, 130.0d);
            if (v < 0.63d) return Mth.Map(v, 0.6d, 0.63d, 129.0d, 108.0d);
            if (v < 0.7d) return Mth.Map(v, 0.63d, 0.7d, 108.0d, 90.0d);
            return 90.0d;
        });
        var w1 = new OpenSimplex2D(seed + 43).Octaves(4).Spread(0.029999999329447746d).Scaled(-100.0d, 100.0d);
        var w2 = new OpenSimplex2D(seed + 44).Octaves(4).Spread(0.05999999865889549d);
        var warped = w2.Warped((OpenSimplex2D)w1).Map(v => v > 0.4d ? v - 0.800000011920929d : -v)
            .Scaled(-0.4000000059604645d, 0.800000011920929d, -20.0d, 0.0d);
        var ridged = new OpenSimplex2D(seed + 90183).Spread(0.01d).Ridged().Octaves(3).Scaled(arg3 * 2.2d, arg2);
        var mask = new OpenSimplex2D(seed + 789913).Octaves(2).Spread(0.00800000037997961d).Scaled(0.6d, 1.0d);
        return TFGNoiseHelpers.Min(mapped.LazyProduct(mask), ridged).Add(warped);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.cliffNoise(Seed)：OpenSimplex3D(seed).octaves(2).spread(0.10000000149011612)。
    /// viewer 无 Noise3D/OpenSimplex3D 实现，返回存根（调用即抛 NotSupportedException），编译通过、行为诚实报告。
    /// </summary>
    public static Noise3D CliffNoise(Seed seed)
        => new OpenSimplex3D(seed.SeedValue).Octaves(2).Spread(0.10000000149011612d);

    /// <summary>对应 Java TFGBiomeNoise.lowerTerraceNoise(Seed)：BiomeNoise.hills(seed,7,15)。</summary>
    public static Noise2D LowerTerraceNoise(Seed seed) => Hills(seed.SeedValue, 7, 15);

    /// <summary>对应 Java TFGBiomeNoise.upperTerraceNoise(Seed)：BiomeNoise.hills(seed,18,30)。</summary>
    public static Noise2D UpperTerraceNoise(Seed seed) => Hills(seed.SeedValue, 18, 30);

    /// <summary>
    /// 对应 Java TFGBiomeNoise.shoreTideLevelNoise(Seed)：
    /// simplex.octaves(3).spread(0.004999999888241291).scaled(57,69).clamped(63,67) + simplex(seed).spread(0.03)。
    /// </summary>
    public static Noise2D ShoreTideLevelNoise(Seed seed)
        => new OpenSimplex2D(seed.SeedValue).Octaves(3).Spread(0.004999999888241291d).Scaled(57.0d, 69.0d).Clamped(63.0d, 67.0d)
            .Add(new OpenSimplex2D(seed.SeedValue).Spread(0.03d));

    /// <summary>
    /// 对应 Java TFGBiomeNoise.seaIceNoise(long)：cellular=TFGCellular2D(seed,0.21f,1).spread(0.03)；
    /// warp=simplex.scaled(-0.04,0.04).spread(0.12)；组合 lambda$seaIceNoise$17：cell.f2-cell.f1+warp.noise。
    /// </summary>
    public static Noise2D SeaIceNoise(long seed)
    {
        var cellular = new TFGCellular2D(seed, 0.21f, 1).Spread(0.03d);
        var warp = new OpenSimplex2D(seed).Scaled(-0.04d, 0.04d).Spread(0.12d);
        return Noise2D.Fn((x, z) =>
        {
            var c = cellular.Cell(x, z);
            return c.F2 - c.F1 + warp.Noise(x, z);
        });
    }

    /// <summary>对应 Java TFGBiomeNoise.lavaFlow(long)：simplex(seed+23891).ridged().spread(0.01)。</summary>
    public static Noise2D LavaFlow(long seed)
        => new OpenSimplex2D(seed + 23891).Ridged().Spread(0.01d);

    /// <summary>对应 Java TFGBiomeNoise.lavaFlowMaterial(long)：simplex.octaves(2).spread(0.25)。</summary>
    public static Noise2D LavaFlowMaterial(long seed)
        => new OpenSimplex2D(seed).Octaves(2).Spread(0.25d);

    /// <summary>
    /// 对应 Java TFGBiomeNoise.sharpHillsMap(double)：五段 Mth.m_144914_（→Mth.Map）分段映射，
    /// 阈值 0.6700000166893005/0.15000000596046448/-0.15000000596046448/-0.6700000166893005，
    /// 输出段 (1→0.699999988079071)/(0.5→0.699999988079071)/(-0.5→0.5)/(-0.699999988079071→-0.5)/(-1→-0.699999988079071)。
    /// </summary>
    public static double SharpHillsMap(double v)
    {
        // Java 死存局部（1 / 0.67… / 0.15… / -0.15… / -0.67… / -1 / 1 / 0.699… / 0.5 / -0.5 / -0.699… / -1），仅记录。
        if (v > 0.6700000166893005d) return Mth.Map(v, 0.6700000166893005d, 1.0d, 0.699999988079071d, 1.0d);
        if (v > 0.15000000596046448d) return Mth.Map(v, 0.15000000596046448d, 0.6700000166893005d, 0.5d, 0.699999988079071d);
        if (v > -0.15000000596046448d) return Mth.Map(v, -0.15000000596046448d, 0.15000000596046448d, -0.5d, 0.5d);
        if (v > -0.6700000166893005d) return Mth.Map(v, -0.6700000166893005d, -0.15000000596046448d, -0.699999988079071d, -0.5d);
        return Mth.Map(v, -1.0d, -0.6700000166893005d, -1.0d, -0.699999988079071d);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.sharpHills(long,float,float)：
    /// n1=simplex.octaves(4).spread(0.07999999821186066)；n2=simplex(seed+7198234123).spread(0.013000000268220901).scaled(-0.30000001192092896,1.600000023841858).clamped(0,1)；
    /// 组合 lambda$sharpHills$18：lerp(n2.noise, n1.noise, sharpHillsMap(n1.noise))；
    /// +simplex(seed+67981832123).octaves(3).spread(0.05999999865889549).scaled(-0.20000000298023224,0.20000000298023224)；
    /// .scaled(-0.75, 0.699999988079071, 63-min, 63+max)（float 减加后 f2d，照抄）。
    /// </summary>
    public static Noise2D SharpHills(long seed, float min, float max)
    {
        var n1 = new OpenSimplex2D(seed).Octaves(4).Spread(0.07999999821186066d);
        var n2 = new OpenSimplex2D(seed + 7198234123).Spread(0.013000000268220901d)
            .Scaled(-0.30000001192092896d, 1.600000023841858d).Clamped(0.0d, 1.0d);
        Noise2D combined = Noise2D.Fn((x, z) =>
        {
            double a = n1.Noise(x, z);
            double b = n2.Noise(x, z);
            return Mth.Lerp(b, a, SharpHillsMap(a));
        });
        var n3 = new OpenSimplex2D(seed + 67981832123).Octaves(3).Spread(0.05999999865889549d)
            .Scaled(-0.20000000298023224d, 0.20000000298023224d);
        return combined.Add(n3).Scaled(-0.75d, 0.699999988079071d, (double)(63.0f - min), (double)(63.0f + max));
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.badlands(long,int,float)：
    /// n1=simplex.octaves(4).spread(0.02500000037252903).scaled(63+depth,63+depth+10)；
    /// n2=simplex(seed+1).octaves(4).spread(0.03999999910593033).ridged().map(lambda$19: 1.2999999523162842*(v&gt;0?v*v*v:-0.5*v)).scaled(-1,0.30000001192092896,-1,1).terraces(15).scaled(-depth,0)；
    /// n1.add(n2).map(lambda$20: v&lt;63 ? 63-0.30000001192092896*(63-v) : v)。
    /// </summary>
    public static Noise2D Badlands(long seed, int depth, float unused)
    {
        var n1 = new OpenSimplex2D(seed).Octaves(4).Spread(0.02500000037252903d).Scaled(63 + depth, 63 + depth + 10);
        var ridged = new OpenSimplex2D(seed + 1).Octaves(4).Spread(0.03999999910593033d).Ridged()
            .Map(v => 1.2999999523162842d * (v > 0 ? v * v * v : -0.5d * v))
            .Scaled(-1.0d, 0.30000001192092896d, -1.0d, 1.0d);
        var terraced = Terraces(ridged, 15).Scaled(-(double)unused, 0.0d);
        return n1.Add(terraced).Map(v => v < 63.0d ? 63.0d - 0.30000001192092896d * (63.0d - v) : v);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.rockyIslands(long)：
    /// n1=simplex.octaves(4).spread(0.14000000059604645).map(lambda$21: 48+50*(0.125*(v+1)^3))；
    /// n2=simplex(seed+2).octaves(2).spread(0.009999999776482582).scaled(-10,18).map(lambda$22: v&gt;0?v:0)；
    /// n3=simplex(seed+3).octaves(2).spread(0.009999999776482582).scaled(58,68)；
    /// 组合 lambda$rockyIslands$23：t=n1.noise；t&gt;53 且 (n2.noise-t)&lt;0 时 t+=clampedMap(n2.noise-t,-1,0,0,1)*n3.noise。
    /// </summary>
    public static Noise2D RockyIslands(long seed)
    {
        var n1 = new OpenSimplex2D(seed).Octaves(4).Spread(0.14000000059604645d)
            .Map(v => 48.0d + 50.0d * (0.125d * (v + 1.0d) * (v + 1.0d) * (v + 1.0d)));
        var n2 = new OpenSimplex2D(seed + 2).Octaves(2).Spread(0.009999999776482582d).Scaled(-10.0d, 18.0d)
            .Map(v => v > 0 ? v : 0.0d);
        var n3 = new OpenSimplex2D(seed + 3).Octaves(2).Spread(0.009999999776482582d).Scaled(58.0d, 68.0d);
        return Noise2D.Fn((x, z) =>
        {
            double t = n1.Noise(x, z);
            if (t > 53.0d)
            {
                double d = n2.Noise(x, z) - t;
                if (d < 0)
                {
                    double f = Mth.ClampedMap(d, -1.0d, 0.0d, 0.0d, 1.0d);
                    t += f * n3.Noise(x, z);
                }
            }
            return t;
        });
    }

    /// <summary>对应 Java TFGBiomeNoise.activeHotSpots(long)：octaves(3).spread(0.003) 前先 map lambda$24（v&gt;0.75?v-0.75:0 再 *7.2）。注意与 RegionCore.BiomeNoise.ActiveHotSpots 同构（cutoff 0.75/rescale 7.2）。</summary>
    public static Noise2D ActiveHotSpots(long seed)
    {
        // Java 死存局部：0.003d/0.75d/7.2d，仅记录。
        return new OpenSimplex2D(seed)
            .Map(v => (v > 0.75d ? v - 0.75d : 0.0d) * 7.2d)
            .Octaves(3).Spread(0.003d);
    }

    /// <summary>对应 Java TFGBiomeNoise.dormantHotSpots(long)：hotSpotWarp(active, plateRegions, 1024, 0).map(v→max(v-0.1,0)*1.111)。</summary>
    public static Noise2D DormantHotSpots(long seed)
        => HotSpotWarp(ActiveHotSpots(seed), PlateRegions(seed), 1024, 0.0d)
            .Map(v => Math.Max(v - 0.1d, 0.0d) * 1.111d);

    /// <summary>对应 Java TFGBiomeNoise.extinctHotSpots(long)：hotSpotWarp(active, plateRegions, 2048, 0.25).map(v→max(v-0.2,0)*1.25)。</summary>
    public static Noise2D ExtinctHotSpots(long seed)
        => HotSpotWarp(ActiveHotSpots(seed), PlateRegions(seed), 2048, 0.25d)
            .Map(v => Math.Max(v - 0.2d, 0.0d) * 1.25d);

    /// <summary>对应 Java TFGBiomeNoise.ancientHotSpots(long)：hotSpotWarp(active, plateRegions, 3072, 0.5).map(v→max(v-0.3,0)*1.4286)。</summary>
    public static Noise2D AncientHotSpots(long seed)
        => HotSpotWarp(ActiveHotSpots(seed), PlateRegions(seed), 3072, 0.5d)
            .Map(v => Math.Max(v - 0.3d, 0.0d) * 1.4286d);

    /// <summary>对应 Java TFGBiomeNoise.hotSpotIntensity(long)：四者嵌套 max（TFGNoiseHelpers.max）。</summary>
    public static Noise2D HotSpotIntensity(long seed)
        => TFGNoiseHelpers.Max(TFGNoiseHelpers.Max(TFGNoiseHelpers.Max(ActiveHotSpots(seed), DormantHotSpots(seed)), ExtinctHotSpots(seed)), AncientHotSpots(seed));

    /// <summary>对应 Java TFGBiomeNoise.hotSpotAge(long)：mapAges(active, dormant, extinct, ancient)。</summary>
    public static Noise2D HotSpotAge(long seed)
        => MapAges(ActiveHotSpots(seed), DormantHotSpots(seed), ExtinctHotSpots(seed), AncientHotSpots(seed));

    /// <summary>
    /// 对应 Java TFGBiomeNoise.hotSpotWarp(Noise2D,Noise2D,int,double)。
    /// 依据 lambda$hotSpotWarp$28：ux=warp.noise；uz=(|ux*16|%1&gt;0.5?1:-1)*((ux*256)%1)；sx=ux&gt;0?1:-1；sz=uz&gt;0?1:-1；
    /// vx=(ux+sx)*scale；vz=(uz+sz)*scale；ax=-vz*accel；az=vx*accel；返回 noise(x+vx+ax, z+vz+az)。
    /// 注意：与 RegionCore.BiomeNoise.HotSpotWarp 不同（TFC 4.2 版末尾多乘 clampedMap(f2-f1,0,0.002,0,1)，TFG 无此缩放，照抄）。
    /// </summary>
    public static Noise2D HotSpotWarp(Noise2D noiseToWarp, Noise2D warpCells, int velocityScale, double accelScale)
        => Noise2D.Fn((x, z) =>
        {
            double ux = warpCells.Noise(x, z);
            double uz = (Math.Abs(ux * 16.0d) % 1.0d > 0.5d ? 1.0d : -1.0d) * ((ux * 256.0d) % 1.0d);
            int sx = ux > 0 ? 1 : -1;
            int sz = uz > 0 ? 1 : -1;
            double vx = (ux + sx) * velocityScale;
            double vz = (uz + sz) * velocityScale;
            double ax = -vz * accelScale;
            double az = vx * accelScale;
            return noiseToWarp.Noise(x + vx + ax, z + vz + az);
        });

    /// <summary>
    /// 对应 Java TFGBiomeNoise.mapAges(×4)。依据 lambda$mapAges$29：
    /// max&lt;=-0.8 返回 0；active 独大返回 1；dormant 独大返回 2；extinct 独大返回 3；ancient 独大返回 4；否则 0。
    /// </summary>
    public static Noise2D MapAges(Noise2D active, Noise2D dormant, Noise2D extinct, Noise2D ancient)
        => Noise2D.Fn((x, z) =>
        {
            double a = active.Noise(x, z);
            double b = dormant.Noise(x, z);
            double c = extinct.Noise(x, z);
            double d = ancient.Noise(x, z);
            double m = Math.Max(Math.Max(a, b), Math.Max(c, d));
            if (m <= -0.8d) return 0.0d;
            if (a > b && a > c && a > d) return 1.0d;
            if (b > a && b > c && b > d) return 2.0d;
            if (c > b && c > a && c > d) return 3.0d;
            if (d > b && d > c && d > a) return 4.0d;
            return 0.0d;
        });

    /// <summary>对应 Java TFGBiomeNoise.plateRegions(long)：TFGCellular2D(seed).spread(6.152343848953024E-05)。</summary>
    public static TFGCellular2D PlateRegions(long seed)
        => new TFGCellular2D(seed).Spread(6.152343848953024E-05d);

    /// <summary>对应 Java TFGBiomeNoise.constant(int)：依据 lambda$constant$30，恒定 63+v。</summary>
    public static Noise2D Constant(int v) => Noise2D.Fn((x, z) => 63 + v);

    /// <summary>对应 Java TFGBiomeNoise.stairCanyons(long)：canyonBaseNoise(seed,67,85,0.05)→stairStepCliffs + simplex.octaves(3).spread(0.08).scaled(-5,5)。局部 67/85 死存，仅记录。</summary>
    public static Noise2D StairCanyons(long seed)
        => StairStepCliffs(seed, CanyonBaseNoise(seed, 67, 85, 0.05d))
            .Add(new OpenSimplex2D(seed).Octaves(3).Spread(0.08d).Scaled(-5.0d, 5.0d));

    /// <summary>对应 Java TFGBiomeNoise.mesas(long)：canyonBaseNoise(seed,67,85,0.12)→stairStepCliffs + simplex.octaves(3).spread(0.08).scaled(-5,5)。</summary>
    public static Noise2D Mesas(long seed)
        => StairStepCliffs(seed, CanyonBaseNoise(seed, 67, 85, 0.12d))
            .Add(new OpenSimplex2D(seed).Octaves(3).Spread(0.08d).Scaled(-5.0d, 5.0d));

    /// <summary>对应 Java TFGBiomeNoise.buttes(long)：canyonBaseNoise(seed,67,85,0.18)→stairStepCliffs + simplex.octaves(3).spread(0.08).scaled(-5,5)。</summary>
    public static Noise2D Buttes(long seed)
        => StairStepCliffs(seed, CanyonBaseNoise(seed, 67, 85, 0.18d))
            .Add(new OpenSimplex2D(seed).Octaves(3).Spread(0.08d).Scaled(-5.0d, 5.0d));

    /// <summary>
    /// 对应 Java TFGBiomeNoise.hoodoos(long)：
    /// base1=canyonBaseNoise(seed,67,85,0.03)；base2=canyonBaseNoise(seed,67,85,0.2)；
    /// cap=simplex(seed+1).octaves(3).spread(0.11999999731779099).abs() 经 TFGNoiseHelpers.clampedScaled(·,0.2,0.6,67,85)；
    /// min(base1,cap)→max(·,base2)→stairStepCliffs(seed,·,5,8,7) + simplex.octaves(3).spread(0.08).scaled(-3,3)。
    /// </summary>
    public static Noise2D Hoodoos(long seed)
    {
        var base1 = CanyonBaseNoise(seed, 67, 85, 0.03d);
        var base2 = CanyonBaseNoise(seed, 67, 85, 0.2d);
        var cap = TFGNoiseHelpers.ClampedScaled(
            new OpenSimplex2D(seed + 1).Octaves(3).Spread(0.11999999731779099d).Abs(),
            0.2d, 0.6d, 67.0d, 85.0d);
        var combined = TFGNoiseHelpers.Max(TFGNoiseHelpers.Min(base1, cap), base2);
        return StairStepCliffs(seed, combined, 5, 8, 7)
            .Add(new OpenSimplex2D(seed).Octaves(3).Spread(0.08d).Scaled(-3.0d, 3.0d));
    }

    /// <summary>对应 Java TFGBiomeNoise.canyonBaseNoise(long,int,int,double)：spread 参数 +0.28；simplex(seed+1).octaves(4).spread(0.029999999329447746).abs() 经 clampedScaled(spread,spread+0.28,min,max)。</summary>
    public static Noise2D CanyonBaseNoise(long seed, int min, int max, double spread)
    {
        double s = spread + 0.28d;
        return TFGNoiseHelpers.ClampedScaled(
            new OpenSimplex2D(seed + 1).Octaves(4).Spread(0.029999999329447746d).Abs(),
            spread, s, min, max);
    }

    /// <summary>对应 Java TFGBiomeNoise.stairStepCliffs(long,Noise2D)：stairStepCliffs(seed, base, 5, 12, 7)。</summary>
    public static Noise2D StairStepCliffs(long seed, Noise2D baseNoise)
        => StairStepCliffs(seed, baseNoise, 5, 12, 7);

    /// <summary>
    /// 对应 Java TFGBiomeNoise.stairStepCliffs(long,Noise2D,int,int,int)：
    /// n1=simplex(seed+3).octaves(2).spread(0.00800000037997961).scaled(63+min,63+max)；
    /// n2=simplex(seed+7).spread(0.003000000026077032).scaled(-s,2s).clamped(0,s)；n2d=n2.add(n2)；
    /// n3=simplex(seed+19).spread(0.003000000026077032).scaled(-s,2s).clamped(0,s)；
    /// n4=simplex(seed+25).spread(0.003000000026077032).scaled(-s,2s).clamped(0,s)；
    /// n5=simplex(seed+33).spread(0.008).scaled(-2,2)；
    /// base 经三轮 slopedCliffMap（阈值 scaled(0,7,3,6)+n5），分别叠 n1+n2d、n1+n2d+n3、n1+n2d+n3+n4。
    /// </summary>
    public static Noise2D StairStepCliffs(long seed, Noise2D baseNoise, int min, int max, int s)
    {
        var n1 = new OpenSimplex2D(seed + 3).Octaves(2).Spread(0.00800000037997961d).Scaled(63 + min, 63 + max);
        var n2 = new OpenSimplex2D(seed + 7).Spread(0.003000000026077032d).Scaled(-s, 2 * s).Clamped(0, s);
        var n2d = n2.Add(n2);
        var n3 = new OpenSimplex2D(seed + 19).Spread(0.003000000026077032d).Scaled(-s, 2 * s).Clamped(0, s);
        var n4 = new OpenSimplex2D(seed + 25).Spread(0.003000000026077032d).Scaled(-s, 2 * s).Clamped(0, s);
        var n5 = new OpenSimplex2D(seed + 33).Spread(0.008d).Scaled(-2.0d, 2.0d);
        var step1 = n1.Add(n2d);
        var step2 = step1.Add(n3);
        Noise2D thresh(Noise2D acc) => acc.Add(n5).Scaled(0.0d, 7.0d, 3.0d, 6.0d);
        var r1 = TFGNoiseHelpers.SlopedCliffMap(baseNoise, n1, n2, thresh(n2).Add(n5));
        var r2 = TFGNoiseHelpers.SlopedCliffMap(r1, step1, n3, thresh(n2).Add(n5));
        var r3 = TFGNoiseHelpers.SlopedCliffMap(r2, step2, n4, thresh(n2).Add(n5));
        return r3;
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.bowlDolines(long,Noise2D,double)：
    /// simplex.octaves(3).spread(0.72/radius).map(lambda$31: w=max(-0.5*cos(π*v)+0.5,0.1)-0.1；返回 -radius*w) 再与 base 相加。
    /// </summary>
    public static Noise2D BowlDolines(long seed, Noise2D baseNoise, double radius)
    {
        var m = new OpenSimplex2D(seed).Octaves(3).Spread(0.72d / radius)
            .Map(v =>
            {
                double w = Math.Max(-0.5d * Math.Cos(Math.PI * v) + 0.5d, 0.1d) - 0.1d;
                return -radius * w;
            });
        return baseNoise.Add(m);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.fengcong(long,Noise2D)：
    /// simplex.octaves(3).spread(0.06).map(lambda$32: t=-0.5*cos(|v|*π)+0.5；t=max(t,0.25)-0.25；t/=0.75；返回 37*t) 再与 base 相加。
    /// </summary>
    public static Noise2D Fengcong(long seed, Noise2D baseNoise)
    {
        var m = new OpenSimplex2D(seed).Octaves(3).Spread(0.06d)
            .Map(v =>
            {
                double t = -0.5d * Math.Cos(Math.Abs(v) * Math.PI) + 0.5d;
                t = Math.Max(t, 0.25d) - 0.25d;
                t /= 0.75d;
                return 37.0d * t;
            });
        return baseNoise.Add(m);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.fenglin(long,Noise2D,double)：
    /// a=simplex(seed+78535267).spread(0.06).scaled(0,0.25)；b=simplex(seed+390798).spread(0.06).scaled(0,0.7)；
    /// c=simplex.octaves(2).spread(0.05).map(lambda$33: |v|-0.45&gt;0 ? sqrt((|v|-0.45)/0.55) : 0)；
    /// fenglinCliffMap(c,b,a).map(lambda$34: v*depth) 再与 base 相加。
    /// </summary>
    public static Noise2D Fenglin(long seed, Noise2D baseNoise, double depth)
    {
        var a = new OpenSimplex2D(seed + 78535267).Spread(0.06d).Scaled(0.0d, 0.25d);
        var b = new OpenSimplex2D(seed + 390798).Spread(0.06d).Scaled(0.0d, 0.7d);
        var c = new OpenSimplex2D(seed).Octaves(2).Spread(0.05d)
            .Map(v =>
            {
                double t = Math.Abs(v) - 0.45d;
                if (t <= 0) return 0.0d;
                return Math.Sqrt(t / 0.55d);
            });
        var m = FenglinCliffMap(c, b, a).Map(v => v * depth);
        return baseNoise.Add(m);
    }

    /// <summary>对应 Java TFGBiomeNoise.fenglinCliffMap(×3)。依据 lambda$35：t=a.noise；t&gt;b.noise 返回 t*(1-c.noise)+c.noise，否则返回 t。</summary>
    public static Noise2D FenglinCliffMap(Noise2D a, Noise2D b, Noise2D c)
        => Noise2D.Fn((x, z) =>
        {
            double t = a.Noise(x, z);
            if (t > b.Noise(x, z))
            {
                double c3 = c.Noise(x, z);
                return t * (1.0d - c3) + c3;
            }
            return t;
        });

    /// <summary>
    /// 对应 Java TFGBiomeNoise.burren(long,Noise2D,double)：
    /// burrenCrevices(seed).map(lambda$36: v&lt;0.15→-depth；v&lt;0.4→(v-0.4)*depth；否则 0) + base，再 map(lambda$37: max(v,65))。
    /// Java 有 bipush 65 死存局部，仅记录。
    /// </summary>
    public static Noise2D Burren(long seed, Noise2D baseNoise, double depth)
    {
        // Java 死存：bipush 65 / istore_5，未使用，仅记录。
        var m = BurrenCrevices(seed)
            .Map(v =>
            {
                if (v < 0.15d) return -depth;
                if (v < 0.4d) return (v - 0.4d) * depth;
                return 0.0d;
            });
        return baseNoise.Add(m).Map(v => Math.Max(v, 65.0d));
    }

    /// <summary>对应 Java TFGBiomeNoise.burrenCrevices(long)：simplex(seed+398767567).octaves(2).spread(0.07999999821186066).abs()。</summary>
    public static Noise2D BurrenCrevices(long seed)
        => new OpenSimplex2D(seed + 398767567).Octaves(2).Spread(0.07999999821186066d).Abs();

    /// <summary>对应 Java TFGBiomeNoise.drumlins(long)：simplex.octaves(3).spread(0.03999999910593033).scaled(47,95) 经 TFGNoiseHelpers.stretchZ(2.5)。</summary>
    public static Noise2D Drumlins(long seed)
        => TFGNoiseHelpers.StretchZ(
            new OpenSimplex2D(seed).Octaves(3).Spread(0.03999999910593033d).Scaled(47.0d, 95.0d),
            2.5d);

    /// <summary>
    /// 对应 Java TFGBiomeNoise.shilin(long,Noise2D,double)：
    /// ridges=shilinRidges(seed)；warp=simplex(seed+83436545633).spread(0.16).scaled(0.6,1)；
    /// ridges.lazyProduct(warp).scaled(63,63+depth)→max(base,·)→map(lambda$38: max(v,65))。
    /// </summary>
    public static Noise2D Shilin(long seed, Noise2D baseNoise, double depth)
    {
        var ridges = ShilinRidges(seed);
        var warp = new OpenSimplex2D(seed + 83436545633).Spread(0.16d).Scaled(0.6d, 1.0d);
        return TFGNoiseHelpers.Max(ridges.LazyProduct(warp).Scaled(63.0d, 63.0d + depth), baseNoise)
            .Map(v => Math.Max(v, 65.0d));
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.shilinRidges(long)：
    /// n1=simplex(seed+398767567).octaves(2).spread(0.05999999865889549).map(lambda$39: a=|v|；a&lt;0.1→1；a&lt;0.2→1+0.67*(a-0.1)/(-0.1)；否则 0)；
    /// n2=simplex(seed+45764379).octaves(2).spread(0.029999999329447746).map(lambda$40: a=|v|；a&lt;0.065→1；a&lt;0.24→1+(a-0.065)/(-0.175)；否则 0；返回 1-a)；
    /// n1.lazyProduct(n2)。局部 0.1/0.2 死存，仅记录。
    /// </summary>
    public static Noise2D ShilinRidges(long seed)
    {
        // Java 死存局部：0.1d/0.2d，仅记录。
        var n1 = new OpenSimplex2D(seed + 398767567).Octaves(2).Spread(0.05999999865889549d)
            .Map(v =>
            {
                double a = Math.Abs(v);
                if (a < 0.1d) return 1.0d;
                if (a < 0.2d) return 1.0d + 0.67d * (a - 0.1d) / -0.1d;
                return 0.0d;
            });
        var n2 = new OpenSimplex2D(seed + 45764379).Octaves(2).Spread(0.029999999329447746d)
            .Map(v =>
            {
                double a = Math.Abs(v);
                double r;
                if (a < 0.065d) r = 1.0d;
                else if (a < 0.24d) r = 1.0d + (a - 0.065d) / -0.175d;
                else r = 0.0d;
                return 1.0d - r;
            });
        return n1.LazyProduct(n2);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.cenotes(long,Noise2D,double,double)：
    /// a=simplex(seed+78535267).spread(0.72/d5).scaled(0,0.4)；b=simplex(seed+390798).spread(0.72/d5).scaled(0,0.7)；
    /// c=simplex.octaves(2).spread(0.6/d5).map(lambda$41: |v|-0.45&gt;0 ? sqrt((|v|-0.45)/0.55) : 0)；
    /// fenglinCliffMap(c,b,a).map(lambda$42: -d3*v) 再与 base 相加。
    /// </summary>
    public static Noise2D Cenotes(long seed, Noise2D baseNoise, double d3, double d5)
    {
        var a = new OpenSimplex2D(seed + 78535267).Spread(0.72d / d5).Scaled(0.0d, 0.4d);
        var b = new OpenSimplex2D(seed + 390798).Spread(0.72d / d5).Scaled(0.0d, 0.7d);
        var c = new OpenSimplex2D(seed).Octaves(2).Spread(0.6d / d5)
            .Map(v =>
            {
                double t = Math.Abs(v) - 0.45d;
                if (t <= 0) return 0.0d;
                return Math.Sqrt(t / 0.55d);
            });
        var m = FenglinCliffMap(c, b, a).Map(v => -d3 * v);
        return baseNoise.Add(m);
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.tiankeng(long,Noise2D)：
    /// a=simplex(seed+78535267).spread(0.04).scaled(0,0.04)；b=simplex(seed+390798).spread(0.04).scaled(0,0.7)；
    /// c=simplex.octaves(2).spread(0.02).map(lambda$43: |v|-0.3&gt;0 ? sqrt((|v|-0.3)/0.7) : 0)；
    /// d=simplex.octaves(2).spread(0.02).map(lambda$44: |v|-0.65&gt;0 ? sqrt((|v|-0.65)/0.35) : 0)；
    /// 组合 lambda$45：va..vd 为 a..d 的采样，e=base；r1=va&gt;vc ? vc*(1-vb)+vb : vc；r2=va&gt;vd ? vd*(1-vb)+vb : vd；返回 -22+e*r1-24*r2。
    /// </summary>
    public static Noise2D Tiankeng(long seed, Noise2D baseNoise)
    {
        var a = new OpenSimplex2D(seed + 78535267).Spread(0.04d).Scaled(0.0d, 0.04d);
        var b = new OpenSimplex2D(seed + 390798).Spread(0.04d).Scaled(0.0d, 0.7d);
        var c = new OpenSimplex2D(seed).Octaves(2).Spread(0.02d)
            .Map(v =>
            {
                double t = Math.Abs(v) - 0.3d;
                return t > 0 ? Math.Sqrt(t / 0.7d) : 0.0d;
            });
        var d = new OpenSimplex2D(seed).Octaves(2).Spread(0.02d)
            .Map(v =>
            {
                double t = Math.Abs(v) - 0.65d;
                return t > 0 ? Math.Sqrt(t / 0.35d) : 0.0d;
            });
        return Noise2D.Fn((x, z) =>
        {
            double va = a.Noise(x, z);
            double vb = b.Noise(x, z);
            double vc = c.Noise(x, z);
            double vd = d.Noise(x, z);
            double ve = baseNoise.Noise(x, z);
            double r1 = va > vc ? vc * (1.0d - vb) + vb : vc;
            double r2 = va > vd ? vd * (1.0d - vb) + vb : vd;
            return -22.0d + ve * r1 + -24.0d * r2;
        });
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.glacialSurfaceTexture(long)：
    /// simplex(seed+413).spread(0.02).scaled(-12,12) 经 invokedynamic#46 组合 lambda$46：
    /// t1=min(triangle(25,18,0.035,x+n.noise(x,z)),0)；t2=min(triangle(40,30,0.025,z+n.noise(z,x)),0)；返回 min(t1,t2)。
    /// 注意：triangle 返回恒非负，min(·,0) 后恒为 0（按字节码逐字翻译，不改语义）。
    /// </summary>
    public static Noise2D GlacialSurfaceTexture(long seed)
    {
        var n = new OpenSimplex2D(seed + 413).Spread(0.02d).Scaled(-12.0d, 12.0d);
        return Noise2D.Fn((x, z) =>
        {
            double t1 = Math.Min(TFGNoiseHelpers.Triangle(25.0d, 18.0d, 0.035d, x + n.Noise(x, z)), 0.0d);
            double t2 = Math.Min(TFGNoiseHelpers.Triangle(40.0d, 30.0d, 0.025d, z + n.Noise(z, x)), 0.0d);
            return Math.Min(t1, t2);
        });
    }

    /// <summary>对应 Java TFGBiomeNoise.glacialBase(long)：knobAndKettle(seed) + 1.5（addConstant）。</summary>
    public static Noise2D GlacialBase(long seed)
        => TFGNoiseHelpers.AddConstant(KnobAndKettle(seed), 1.5d);

    /// <summary>对应 Java TFGBiomeNoise.glacialOceanicBase(long)：无参 invokedynamic#47，lambda$47 恒返回 59.0（Java 方法本身无 seed 参数，照抄）。</summary>
    public static Noise2D GlacialOceanicBase() => Noise2D.Fn((x, z) => 59.0d);

    /// <summary>对应 Java TFGBiomeNoise.iceSheetSurfaceHeight(long)：BiomeNoise.hills(seed,23,38)。</summary>
    public static Noise2D IceSheetSurfaceHeight(long seed) => Hills(seed, 23, 38);

    /// <summary>对应 Java TFGBiomeNoise.montaneIceSheetSurfaceHeight(long)：BiomeNoise.hills(seed,40,48)。</summary>
    public static Noise2D MontaneIceSheetSurfaceHeight(long seed) => Hills(seed, 40, 48);

    /// <summary>对应 Java TFGBiomeNoise.oceanicIceSheetSurfaceHeight(long)：BiomeNoise.hills(seed,18,26)。</summary>
    public static Noise2D OceanicIceSheetSurfaceHeight(long seed) => Hills(seed, 18, 26);

    /// <summary>
    /// 对应 Java TFGBiomeNoise.glacialCirquesIceSurfaceHeight(long)：
    /// connectedValleyNoise.map(lambda$48: v&lt;0.38→-100；v&lt;0.43→map(v,0.38,0.43,-50,0)；否则 map(v,0.43,1,0,32))
    /// + hills(15,23) + glacialCirquesCliffsScale。
    /// </summary>
    public static Noise2D GlacialCirquesIceSurfaceHeight(long seed)
        => ConnectedValleyNoise(seed).Map(v =>
            {
                if (v < 0.38d) return -100.0d;
                if (v < 0.43d) return Mth.Map(v, 0.38d, 0.43d, -50.0d, 0.0d);
                return Mth.Map(v, 0.43d, 1.0d, 0.0d, 32.0d);
            })
            .Add(Hills(seed, 15, 23)).Add(GlacialCirquesCliffsScale(seed));

    /// <summary>
    /// 对应 Java TFGBiomeNoise.glacialCirquesCliffsStartHeight(long)：
    /// connectedValleyNoise.map(lambda$49: v&lt;0.43→map(v,0,0.43,32,0)；否则 map(v,0.43,1,0,32)) + hills(18,26)。
    /// </summary>
    public static Noise2D GlacialCirquesCliffsStartHeight(long seed)
        => ConnectedValleyNoise(seed).Map(v => v < 0.43d ? Mth.Map(v, 0.0d, 0.43d, 32.0d, 0.0d) : Mth.Map(v, 0.43d, 1.0d, 0.0d, 32.0d))
            .Add(Hills(seed, 18, 26));

    /// <summary>
    /// 对应 Java TFGBiomeNoise.glacialCirquesCliffsScale(long)：
    /// (simplex(seed+78267).spread(0.015) + glacialValleyShapeNoise).scaled(-10,8).clamped(0,7)。
    /// </summary>
    public static Noise2D GlacialCirquesCliffsScale(long seed)
        => new OpenSimplex2D(seed + 78267).Spread(0.015d).Add(GlacialValleyShapeNoise(seed))
            .Scaled(-10.0d, 8.0d).Clamped(0.0d, 7.0d);

    /// <summary>
    /// 对应 Java TFGBiomeNoise.glacialValleyShapeNoise(long)：
    /// connectedValleyBaseNoise.map(lambda$50: min(0.75, 0.25+0.25*v)；注意字节码先算了 6*v*v 但弃用，照抄为死码注释)
    /// + simplex(seed+5287).octaves(4).spread(0.06).scaled(-0.2,0.2)。
    /// </summary>
    public static Noise2D GlacialValleyShapeNoise(long seed)
        => ConnectedValleyBaseNoise(seed).Map(v =>
            {
                // Java 字节码：6*v*v 先算后弃（栈顶 min 覆盖），此处照抄有效语义。
                double dead = 6.0d * v * v;
                _ = dead;
                return Math.Min(0.75d, 0.25d + 0.25d * v);
            })
            .Add(new OpenSimplex2D(seed + 5287).Octaves(4).Spread(0.06d).Scaled(-0.2d, 0.2d));

    /// <summary>
    /// 对应 Java TFGBiomeNoise.glacialCirques(long)：
    /// valley=glacialValleyShapeNoise；conn=connectedValleyNoise；cell=TFGCellular2D(seed,2).spread(0.01)；
    /// shaped=(simplex.spread(0.02)+conn).scaled(-1,2,-0.25,0.2)；amp=simplex.octaves(3).spread(0.08).scaled(0.6,1.6)；
    /// clampN=simplex(seed+785267).spread(0.01).scaled(-12,15).clamped(0,10)；
    /// carve=cell/conn/shaped/amp 四元组合 lambda$51（用 cell.cx/cy 除以 0.01 回采样 conn；分支见方法体注释）；
    /// carve.scaled(0,1,12,64).lazyProduct(valley)+48（addConstant）→cliffMap(·, oceanic-8, clampN)→cliffMap(·, cliffsStart, cliffsScale)。
    /// </summary>
    public static Noise2D GlacialCirques(long seed)
    {
        var valley = GlacialValleyShapeNoise(seed);
        var conn = ConnectedValleyNoise(seed);
        var cell = new TFGCellular2D(seed, 2).Spread(0.01d);
        var shaped = new OpenSimplex2D(seed).Spread(0.02d).Add(conn).Scaled(-1.0d, 2.0d, -0.25d, 0.2d);
        var amp = new OpenSimplex2D(seed).Octaves(3).Spread(0.08d).Scaled(0.6d, 1.6d);
        var clampN = new OpenSimplex2D(seed + 785267).Spread(0.01d).Scaled(-12.0d, 15.0d).Clamped(0.0d, 10.0d);
        Noise2D carve = Noise2D.Fn((x, z) =>
        {
            var c = cell.Cell(x, z);
            double f1 = c.F1;
            double f2 = c.F2;
            double edge = f1 > 0 ? f2 - f1 : 1.0d;
            double probe = conn.Noise(c.Cx / 0.01d, c.Cy / 0.01d);
            if (probe > 0.6d)
            {
                // d17=edge+shaped；d21=min(lerp(2*d17,1-v19,v19),v19)；返回 1+d21*d17。
                double m = edge + shaped.Noise(x, z);
                double v19 = amp.Noise(x, z);
                double d21 = Math.Min(Mth.Lerp(2.0d * m, 1.0d - v19, v19), v19);
                return 1.0d + d21 * m;
            }
            else
            {
                // d17=1-(edge-shaped)；d17=0.5*(1+d17^2)；v19=conn；v21=min(v19-probe,0)；返回 d17+clampedMap(v21,0,0.1,0,edge)。
                double m = 1.0d - (edge - shaped.Noise(x, z));
                m = 0.5d * (1.0d + m * m);
                double v19 = conn.Noise(x, z);
                double v21 = Math.Min(v19 - probe, 0.0d);
                return m + Mth.ClampedMap(v21, 0.0d, 0.1d, 0.0d, edge);
            }
        });
        var oceanic = TFGNoiseHelpers.AddConstant(OceanicIceSheetSurfaceHeight(seed), -8.0d);
        return TFGNoiseHelpers.CliffMap(
            TFGNoiseHelpers.CliffMap(
                TFGNoiseHelpers.AddConstant(carve.Scaled(0.0d, 1.0d, 12.0d, 64.0d).LazyProduct(valley), 48.0d),
                oceanic, clampN),
            GlacialCirquesCliffsStartHeight(seed),
            GlacialCirquesCliffsScale(seed));
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.patternedGround(long)：cellular=TFGCellular2D(seed,0.25f,1).spread(0.05)；
    /// 组合 lambda$52：f2-f1&lt;0.12 返回 -1，否则 0。
    /// </summary>
    public static Noise2D PatternedGround(long seed)
    {
        var cellular = new TFGCellular2D(seed, 0.25f, 1).Spread(0.05d);
        return Noise2D.Fn((x, z) =>
        {
            var c = cellular.Cell(x, z);
            return c.F2 - c.F1 < 0.12d ? -1.0d : 0.0d;
        });
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.invertedPatternedGround(long)：
    /// hills(seed,-4,3) 与 TFGCellular2D(seed,0.25f,1).spread(0.05) 组合 lambda$53：
    /// gap=f2-f1；h&gt;=63 时 gap&lt;0.12 返回 h+1 否则 h；h&lt;63 时 gap&lt;0.12 返回 62，gap&lt;0.22 返回 61，否则 60。
    /// </summary>
    public static Noise2D InvertedPatternedGround(long seed)
    {
        var hills = Hills(seed, -4, 3);
        var cellular = new TFGCellular2D(seed, 0.25f, 1).Spread(0.05d);
        return Noise2D.Fn((x, z) =>
        {
            double h = hills.Noise(x, z);
            var c = cellular.Cell(x, z);
            double gap = c.F2 - c.F1;
            if (h >= 63.0d) return gap < 0.12d ? h + 1.0d : h;
            if (gap < 0.12d) return 62.0d;
            if (gap < 0.22d) return 61.0d;
            return 60.0d;
        });
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.stoneCircles(long)：cellular=TFGCellular2D(seed,0.26f,1).spread(0.09)；
    /// 组合 lambda$54：0.06&lt;f1&lt;0.13 返回 1，否则 0。
    /// </summary>
    public static Noise2D StoneCircles(long seed)
    {
        var cellular = new TFGCellular2D(seed, 0.26f, 1).Spread(0.09d);
        return Noise2D.Fn((x, z) =>
        {
            double f1 = cellular.Cell(x, z).F1;
            return f1 > 0.06d && f1 < 0.13d ? 1.0d : 0.0d;
        });
    }

    /// <summary>
    /// 对应 Java TFGBiomeNoise.knobAndKettle(long)：
    /// simplex.octaves(2).spread(0.029999999329447746).map(lambda$55: v&gt;0.3→v-0.3；v&lt;-0.3→v+0.3；否则 0).scaled(-12,10) + hills(seed,-3,3)。
    /// </summary>
    public static Noise2D KnobAndKettle(long seed)
        => new OpenSimplex2D(seed).Octaves(2).Spread(0.029999999329447746d)
            .Map(v =>
            {
                if (v > 0.3d) return v - 0.3d;
                if (v < -0.3d) return v + 0.3d;
                return 0.0d;
            })
            .Scaled(-12.0d, 10.0d).Add(Hills(seed, -3, 3));
}

/// <summary>
/// 对应 TFC 的 Noise3D（viewer 无 3D 噪声实现，此为最小占位，保证 TFGBiomeNoise.CliffNoise 与 ShoreNoise 采样器编译通过）。
/// OpenSimplex3D 为存根：构造/octaves/spread 只记录参数，真正采样即抛 NotSupportedException（未验证，不瞎造）。
/// </summary>
public abstract class Noise3D
{
    /// <summary>对应 Java Noise3D.noise(double, double, double)。</summary>
    public abstract double Noise(double x, double y, double z);

    /// <summary>对应 Java Noise3D.scaled(double, double)（ShoreNoise$4 embayments 用到 scaled(0, 0.12)）。</summary>
    public virtual Noise3D Scaled(double min, double max) => new ScaledNoise3D(this, min, max);

    private sealed class ScaledNoise3D : Noise3D
    {
        private readonly Noise3D inner;
        private readonly double min, max;
        public ScaledNoise3D(Noise3D inner, double min, double max) { this.inner = inner; this.min = min; this.max = max; }
        public override double Noise(double x, double y, double z) => throw new NotSupportedException("Noise3D 存根：viewer 无 3D 噪声实现。");
    }
}

/// <summary>对应 Java OpenSimplex3D 的构造/octaves/spread 形状（采样存根，见 Noise3D 注释）。依据 TFGBiomeNoise.cliffNoise 字节码。</summary>
public sealed class OpenSimplex3D : Noise3D
{
    /// <summary>Java OpenSimplex3D.seed（经构造器折叠前的 long）。</summary>
    public long Seed { get; }
    /// <summary>Java OpenSimplex3D.octaves 记录值。</summary>
    public int OctavesCount { get; private set; } = 1;
    /// <summary>Java OpenSimplex3D.frequency 累乘值。</summary>
    public double Frequency { get; private set; } = 1;

    /// <summary>对应 Java OpenSimplex3D(long)。</summary>
    public OpenSimplex3D(long seed) { Seed = seed; }

    /// <summary>对应 Java OpenSimplex3D.octaves(int)。</summary>
    public OpenSimplex3D Octaves(int octaves) { OctavesCount = octaves; return this; }

    /// <summary>对应 Java OpenSimplex3D.spread(double)。</summary>
    public OpenSimplex3D Spread(double scaleFactor) { Frequency *= scaleFactor; return this; }

    /// <summary>存根：抛 NotSupportedException。</summary>
    public override double Noise(double x, double y, double z)
        => throw new NotSupportedException("OpenSimplex3D 存根：viewer 无 3D 噪声实现（TFG cliffNoise 未验证）。");
}

/// <summary>
/// 对应 Java：su.terrafirmagreg.core.world.new_ow_wg.noise.CenteredFeatureNoise。
/// 依据：javap_tfg/noise/CenteredFeatureNoise.txt（cinder/tuffRing/tuya + 私有 getGapVerticalEasing）。
/// $1/$2/$3 为嵌套私有实现类（C# 不允许 $ 命名），工厂返回 CenteredFeatureNoiseSampler 接口。
/// 依赖 IBiomeExtension/BiomeSourceExtension/BlockPos/QuartPos 的成员（setColumnAndSampleHeight/getCenterBiome/isValidBiome/calculateCenter）
/// 在 viewer 无对应类型，按任务要求不瞎造：此处仅翻译纯噪声部分（构造链 + easing/shape/modify 高度数学），涉 MC 部分见各实现类注释，未翻译。
/// </summary>
public static class CenteredFeatureNoise
{
    /// <summary>对应 Java CenteredFeatureNoise.cinder(Seed)：new CenteredFeatureNoise$1(seed)。</summary>
    public static CenteredFeatureNoiseSampler Cinder(Seed seed) => new CinderSampler(seed);

    /// <summary>对应 Java CenteredFeatureNoise.tuffRing(Seed)：new CenteredFeatureNoise$2(seed)。</summary>
    public static CenteredFeatureNoiseSampler TuffRing(Seed seed) => new TuffRingSampler(seed);

    /// <summary>对应 Java CenteredFeatureNoise.tuya(Seed)：new CenteredFeatureNoise$3(seed)。</summary>
    public static CenteredFeatureNoiseSampler Tuya(Seed seed) => new TuyaSampler(seed);

    /// <summary>
    /// 对应 Java CenteredFeatureNoise.getGapVerticalEasing(TFGCell)（私有）：
    /// g=(1+noise)*100%1；g&lt;=0 返回 1；否则 w=4*|noise*10000|%1；d=|angle-w|；d&gt;=g 返回 1；
    /// 否则 m=min(|(d+g)-(d-g)|, …)（字节码：min(d+g, d-g) 取绝对值）→ clampedMap(m, 0, max(0.3, 0.6*g), 1, 0)。TuffRing.modifyHeight 用到。
    /// </summary>
    internal static double GetGapVerticalEasing(TFGCellular2D.TFGCell cell)
    {
        double g = (1.0d + cell.Noise) * 100.0d % 1.0d;
        double e = 1.0d;
        if (g > 0)
        {
            double w = 4.0d * Math.Abs(cell.Noise * 10000.0d) % 1.0d;
            double a = cell.Angle;
            double d = Math.Abs(a - w);
            if (d < g)
            {
                double m = Math.Abs(Math.Min(d + g, d - g));
                e = Mth.ClampedMap(m, 0.0d, Math.Max(0.3d, 0.6d * g), 1.0d, 0.0d);
            }
        }
        return e;
    }

    /// <summary>
    /// 对应 Java CenteredFeatureNoise$1（cinder 采样器）。
    /// 构造链（照抄）：cellNoise=TFGCellular2D(seed).spread(0.008999999612569809)；
    /// jitterNoise=OpenSimplex2D(seed+8179234123).octaves(2).scaled(-0.0015999999595806003,0.0015999999595806003).spread(0.12800000607967377)。
    /// MC 相关成员（setColumnAndSampleHeight/getCenterBiome/isValidBiome/calculateCenter，依赖 BiomeSourceExtension/IBiomeExtension/BlockPos/QuartPos/TFGBiomes）未翻译。
    /// modifyHeightShieldVolcano 分支依赖 TFGBiomes.ACTIVE_SHIELD_VOLCANO 注册表，未翻译。
    /// </summary>
    private sealed class CinderSampler : CenteredFeatureNoiseSampler
    {
        private readonly TFGCellular2D cellNoise;
        private readonly Noise2D jitterNoise;

        /// <summary>对应 Java CenteredFeatureNoise$1(Seed) 构造器体。</summary>
        public CinderSampler(Seed seed)
        {
            cellNoise = new TFGCellular2D(seed.SeedValue).Spread(0.008999999612569809d);
            jitterNoise = new OpenSimplex2D(seed.SeedValue + 8179234123).Octaves(2)
                .Scaled(-0.0015999999595806003d, 0.0015999999595806003d).Spread(0.12800000607967377d);
        }

        /// <summary>对应 Java CenteredFeatureNoise$1.calculateEasing(int,int,int)：cell.f1 经 calculateEasing→calculateClampedEasing；rarity 不通过返回 0。</summary>
        public float CalculateEasing(int x, int z, int rarity)
        {
            var c = cellNoise.Cell(x, z);
            if (!((CenteredFeatureNoiseSampler)this).CheckCellRarity(c, rarity)) return 0f;
            return CalculateClampedEasing((float)c.F1);
        }

        /// <summary>对应 Java CenteredFeatureNoise$1.modifyHeight(cell,int,int,BiomeExtension,double)：此处 BiomeExtension 拆为 scaleHeight/baseHeight 两个 int（Java 经 IBiomeExtension.tfg$getCenteredFeatureScaleHeight/BaseHeight 取得，其余逻辑逐字翻译）。</summary>
        public double ModifyHeight(TFGCellular2D.TFGCell cell, int x, int z, int scaleHeight, int baseHeight, double height)
        {
            double f1 = cell.F1;
            double t = Mth.Clamp(CalculateEasing((float)f1) + jitterNoise.Noise(x, z), 0.0d, 1.0d);
            double s = CalculateShape(1.0d - t);
            double peak = s * scaleHeight;
            double b = 63 + baseHeight + peak;
            double gap = 10.0d * Mth.Clamp((float)cell.F2 - f1, 0.0d, 0.10000000149011612d);
            return Mth.Lerp(t * gap, height, 0.2d * b + 0.8d * Math.Max(b, height + 0.6000000238418579d * peak));
        }

        /// <summary>对应 Java CenteredFeatureNoise$1.calculateEasing(float)：Mth.m_184637_ → Mth.ClampedMap(f, 0, 0.23f, 1, 0)。</summary>
        private static float CalculateEasing(float f) => Mth.ClampedMap(f, 0f, 0.23f, 1f, 0f);

        /// <summary>对应 Java CenteredFeatureNoise$1.calculateClampedEasing(float)：clamp(calculateEasing, 0, 1)。</summary>
        private static float CalculateClampedEasing(float f) => Mth.Clamp(CalculateEasing(f), 0f, 1f);

        /// <summary>对应 Java CenteredFeatureNoise$1.calculateShape(double)：v&gt;0.025 返回 (5/(9v+1)-0.5)*0.279173646008，否则 (8*d*d+2.97663265306)*0.279173646008（d=9v+0.05）。</summary>
        private static double CalculateShape(double v)
        {
            if (v > 0.025d) return (5.0d / (9.0d * v + 1.0d) - 0.5d) * 0.279173646008d;
            double d = v * 9.0d + 0.05d;
            return (8.0d * d * d + 2.97663265306d) * 0.279173646008d;
        }
    }

    /// <summary>
    /// 对应 Java CenteredFeatureNoise$2（tuffRing 采样器）。
    /// 构造链（照抄）：cellNoise=TFGCellular2D(seed,0.2f,1).spread(0.003000000026077032)；
    /// jitterNoise=OpenSimplex2D(seed+1234123).octaves(2).scaled(-0.03200000151991844,0.03200000151991844).spread(0.06400000303983688)；
    /// addedCliffNoise=OpenSimplex2D(seed).octaves(2).spread(0.1).scaled(-2,10)；
    /// everywhereNoise=OpenSimplex2D(seed.next()).octaves(3).spread(0.03).scaled(-10,10)（注意消耗一次 Seed.next()，顺序照抄）。
    /// MC 相关成员未翻译（同 Cinder）。
    /// </summary>
    private sealed class TuffRingSampler : CenteredFeatureNoiseSampler
    {
        private readonly TFGCellular2D cellNoise;
        private readonly Noise2D jitterNoise;
        private readonly Noise2D addedCliffNoise;
        private readonly Noise2D everywhereNoise;

        /// <summary>对应 Java CenteredFeatureNoise$2(Seed) 构造器体。</summary>
        public TuffRingSampler(Seed seed)
        {
            cellNoise = new TFGCellular2D(seed.SeedValue, 0.2f, 1).Spread(0.003000000026077032d);
            jitterNoise = new OpenSimplex2D(seed.SeedValue + 1234123).Octaves(2)
                .Scaled(-0.03200000151991844d, 0.03200000151991844d).Spread(0.06400000303983688d);
            addedCliffNoise = new OpenSimplex2D(seed.SeedValue).Octaves(2).Spread(0.1d).Scaled(-2.0d, 10.0d);
            everywhereNoise = new OpenSimplex2D(seed.Next()).Octaves(3).Spread(0.03d).Scaled(-10.0d, 10.0d);
        }

        /// <summary>对应 Java CenteredFeatureNoise$2.calculateEasing(int,int,int)。</summary>
        public float CalculateEasing(int x, int z, int rarity)
        {
            var c = cellNoise.Cell(x, z);
            if (!((CenteredFeatureNoiseSampler)this).CheckCellRarity(c, rarity)) return 0f;
            return CalculateClampedEasing((float)c.F1);
        }

        /// <summary>对应 Java CenteredFeatureNoise$2.modifyHeight：BiomeExtension 拆为 scaleHeight/baseHeight（同 Cinder）； cliff 仅当 shape&gt;0.5 时叠加；gap=GetGapVerticalEasing；尾部 lerp(d20, height, max(d18, height))，d20=25*clamp(f2-f1,0,0.04)。</summary>
        public double ModifyHeight(TFGCellular2D.TFGCell cell, int x, int z, int scaleHeight, int baseHeight, double height)
        {
            double f1 = cell.F1;
            double t = Mth.Clamp(CalculateEasing((float)f1) + jitterNoise.Noise(x, z), 0.0d, 1.0d);
            double s = CalculateShape(1.0d - t);
            double peak = s * scaleHeight + (s > 0.5d ? addedCliffNoise.Noise(x, z) : 0.0d);
            double g = GetGapVerticalEasing(cell);
            double m = Math.Min(peak * g, peak);
            double b = 63 + baseHeight + m + everywhereNoise.Noise(x, z);
            double d20 = 25.0d * Mth.Clamp(cell.F2 - f1, 0.0d, 0.04d);
            return Mth.Lerp(d20, height, Math.Max(b, height));
        }

        /// <summary>对应 Java CenteredFeatureNoise$2.calculateEasing(float)：ClampedMap(f,0,0.23,1,0)。</summary>
        private static float CalculateEasing(float f) => Mth.ClampedMap(f, 0f, 0.23f, 1f, 0f);

        /// <summary>对应 Java CenteredFeatureNoise$2.calculateClampedEasing(float)。</summary>
        private static float CalculateClampedEasing(float f) => Mth.Clamp(CalculateEasing(f), 0f, 1f);

        /// <summary>对应 Java CenteredFeatureNoise$2.calculateShape(double)：分段 0.029999999329447746/0.10000000149011612/0.15000000596046448/0.20000000298023224，见方法体。</summary>
        private static double CalculateShape(double v)
        {
            if (v < 0.029999999329447746d) return 0.0d;
            if (v < 0.10000000149011612d) return v * 7.0d - 0.20999999344348907d;
            if (v < 0.15000000596046448d) return v * 6.6666998863220215d;
            if (v < 0.20000000298023224d) return 1.0d - (v - 0.15000000596046448d) * 6.6666998863220215d;
            return 1.5d - 5.0d * v;
        }
    }

    /// <summary>
    /// 对应 Java CenteredFeatureNoise$3（tuya 采样器）。
    /// 构造链（照抄）：cellNoise=TFGCellular2D(seed,0.21f,1).spread(0.0032999999821186066)；
    /// jitterNoise=OpenSimplex2D(seed+1234123).octaves(2).scaled(-0.01600000075995922,0.01600000075995922).spread(0.12800000607967377)；
    /// addedNoise=OpenSimplex2D(seed).octaves(2).spread(0.1).scaled(-2,3)。
    /// MC 相关成员未翻译（同 Cinder）。
    /// </summary>
    private sealed class TuyaSampler : CenteredFeatureNoiseSampler
    {
        private readonly TFGCellular2D cellNoise;
        private readonly Noise2D jitterNoise;
        private readonly Noise2D addedNoise;

        /// <summary>对应 Java CenteredFeatureNoise$3(Seed) 构造器体。</summary>
        public TuyaSampler(Seed seed)
        {
            cellNoise = new TFGCellular2D(seed.SeedValue, 0.21f, 1).Spread(0.0032999999821186066d);
            jitterNoise = new OpenSimplex2D(seed.SeedValue + 1234123).Octaves(2)
                .Scaled(-0.01600000075995922d, 0.01600000075995922d).Spread(0.12800000607967377d);
            addedNoise = new OpenSimplex2D(seed.SeedValue).Octaves(2).Spread(0.1d).Scaled(-2.0d, 3.0d);
        }

        /// <summary>对应 Java CenteredFeatureNoise$3.calculateEasing(int,int,int)。</summary>
        public float CalculateEasing(int x, int z, int rarity)
        {
            var c = cellNoise.Cell(x, z);
            if (!((CenteredFeatureNoiseSampler)this).CheckCellRarity(c, rarity)) return 0f;
            return CalculateClampedEasing((float)c.F1);
        }

        /// <summary>对应 Java CenteredFeatureNoise$3.modifyHeight(cell,double,double,BiomeExtension,double)：BiomeExtension 拆为 scaleHeight/baseHeight/icy（tfg$getCenteredFeatureIce）；icy 时用 calculateIcyShape；尾部 lerp(t, height, 0.5*(b+max(b, height+0.4000000059604645*r)))。</summary>
        public double ModifyHeight(TFGCellular2D.TFGCell cell, double x, double z, int scaleHeight, int baseHeight, bool icy, double height)
        {
            double f1 = cell.F1;
            double t = Mth.Clamp(CalculateEasing((float)f1) + jitterNoise.Noise(x, z), 0.0d, 1.0d);
            double s = icy ? CalculateIcyShape(1.0d - t) : CalculateShape(1.0d - t);
            double r = s * scaleHeight + addedNoise.Noise(x, z);
            double b = 63 + baseHeight + r;
            return Mth.Lerp(t, height, 0.5d * (b + Math.Max(b, height + 0.4000000059604645d * r)));
        }

        /// <summary>对应 Java CenteredFeatureNoise$3.calculateShape(double)：三段 Mth.m_144914_/m_144851_（→Map/ClampedMap），阈值 0.014999999664723873/0.02500000037252903/0.125/0.1599999964237213。</summary>
        private static double CalculateShape(double v)
        {
            if (v < 0.014999999664723873d) return Mth.Map(v, 0.0d, 0.014999999664723873d, 0.800000011920929d, 1.0d);
            if (v < 0.125d) return Mth.Map(v, 0.02500000037252903d, 0.125d, 1.0d, 0.75d);
            return Mth.ClampedMap(v, 0.125d, 0.1599999964237213d, 0.75d, 0.0d);
        }

        /// <summary>对应 Java CenteredFeatureNoise$3.calculateIcyShape(double)：四段，阈值 0.014999999664723873/0.125/0.16/0.1599999964237213/0.1899999976158142。</summary>
        private static double CalculateIcyShape(double v)
        {
            if (v < 0.014999999664723873d) return Mth.Map(v, 0.0d, 0.014999999664723873d, 0.800000011920929d, 1.0d);
            if (v < 0.125d) return Mth.Map(v, 0.02500000037252903d, 0.125d, 1.0d, 0.75d);
            if (v < 0.16d) return Mth.Map(v, 0.125d, 0.1599999964237213d, 0.75d, 0.0d);
            return Mth.ClampedMap(v, 0.1599999964237213d, 0.1899999976158142d, 0.0d, 0.5d);
        }

        /// <summary>对应 Java CenteredFeatureNoise$3.calculateEasing(float)：ClampedMap(f,0,0.23,1,0)。</summary>
        private static float CalculateEasing(float f) => Mth.ClampedMap(f, 0f, 0.23f, 1f, 0f);

        /// <summary>对应 Java CenteredFeatureNoise$3.calculateClampedEasing(float)。</summary>
        private static float CalculateClampedEasing(float f) => Mth.Clamp(CalculateEasing(f), 0f, 1f);
    }
}

/// <summary>
/// 对应 Java：su.terrafirmagreg.core.world.new_ow_wg.noise.CenteredFeatureNoiseSampler（接口）。
/// 依据：javap_tfg/noise/CenteredFeatureNoiseSampler.txt。
/// 仅翻译无 MC 依赖的默认方法 checkCellRarity（|noise|&lt;=1/rarity，rarity==0 返回 false）；
/// 其余成员（setColumnAndSampleHeight/getCenterBiome/isValidBiome/getRarity/calculateEasing/calculateCenter，依赖 BiomeSourceExtension/BiomeExtension/BlockPos/IBiomeExtension）在 viewer 无对应类型，未翻译。
/// </summary>
public interface CenteredFeatureNoiseSampler
{
    /// <summary>对应 Java CenteredFeatureNoiseSampler.checkCellRarity(TFGCell, int) 默认方法。</summary>
    bool CheckCellRarity(TFGCellular2D.TFGCell cell, int rarity)
    {
        if (rarity == 0) return false;
        return Math.Abs(cell.Noise) <= 1.0d / rarity;
    }
}

/// <summary>
/// 对应 Java：su.terrafirmagreg.core.world.new_ow_wg.noise.CenteredFeatureBlendType（枚举）。
/// 依据：javap_tfg/noise/CenteredFeatureBlendType.txt。顺序 CINDER_CONE/TUYA/TUFF_RING（$values 照抄）；工厂分别指向 CenteredFeatureNoise.cinder/tuya/tuffRing。
/// </summary>
public enum CenteredFeatureBlendType
{
    /// <summary>对应 Java CINDER_CONE（factory=CenteredFeatureNoise::cinder）。</summary>
    CinderCone,
    /// <summary>对应 Java TUYA（factory=CenteredFeatureNoise::tuya）。</summary>
    Tuya,
    /// <summary>对应 Java TUFF_RING（factory=CenteredFeatureNoise::tuffRing）。</summary>
    TuffRing,
}

/// <summary>对应 Java CenteredFeatureBlendType 的 ALL/SIZE/createNoiseSampler（枚举无法挂方法，以扩展补齐）。</summary>
public static class CenteredFeatureBlendTypeExtensions
{
    /// <summary>对应 Java CenteredFeatureBlendType.ALL（values() 快照）与 SIZE（=ALL.length）。</summary>
    public static readonly CenteredFeatureBlendType[] All = new[] { CenteredFeatureBlendType.CinderCone, CenteredFeatureBlendType.Tuya, CenteredFeatureBlendType.TuffRing };

    /// <summary>对应 Java CenteredFeatureBlendType.SIZE。</summary>
    public static int Size => All.Length;

    /// <summary>对应 Java CenteredFeatureBlendType.createNoiseSampler(Seed)。</summary>
    public static CenteredFeatureNoiseSampler CreateNoiseSampler(this CenteredFeatureBlendType self, Seed seed)
        => self switch
        {
            CenteredFeatureBlendType.CinderCone => CenteredFeatureNoise.Cinder(seed),
            CenteredFeatureBlendType.Tuya => CenteredFeatureNoise.Tuya(seed),
            CenteredFeatureBlendType.TuffRing => CenteredFeatureNoise.TuffRing(seed),
            _ => throw new ArgumentOutOfRangeException(nameof(self)),
        };
}

/// <summary>
/// 对应 Java：su.terrafirmagreg.core.world.new_ow_wg.shores.ShoreNoiseSampler（接口）。
/// 依据：tfgcore 的 javap -c（NONE 常量/setColumnAndSampleHeight 默认返回 height/noise 默认返回第二参数）。
/// C# 签名去掉 BiomeExtension 形参（9 个 $ 实现类中仅 $6 classic 使用它取 shoreBaseHeight，改为 Classic 方法的显式 int 参数，见注释）；
/// 默认实现与 Java 一致（setColumn 返回 height；noise 返回第二参数），$6 沿用默认 noise。
/// </summary>
public interface ShoreNoiseSampler
{
    /// <summary>对应 Java ShoreNoiseSampler.setColumnAndSampleHeight(double,int,int,double,double,double,double,BiomeExtension,double,double)，默认返回 height；此处去掉 BiomeExtension（见接口注释）。各实现类的 d5/d7/d9/d11/d14/d16 与 Java 槽位一致。</summary>
    double SetColumnAndSampleHeight(double height, int x, int z, double d5, double d7, double d9, double d11, double d14, double d16) => height;

    /// <summary>对应 Java ShoreNoiseSampler.noise(int,double)，默认返回第二参数。</summary>
    double Noise(int y, double v) => v;
}

/// <summary>
/// 对应 Java：su.terrafirmagreg.core.world.new_ow_wg.noise.ShoreNoise（final 类，全静态工厂 + 3 个私有静态函数）。
/// 依据：javap_tfg/noise/ShoreNoise.txt 与 ShoreNoise$1..$9.txt。
/// widthFunction/simpleBeach/simpleBeachNoLandBlend 为纯函数，逐字翻译；
/// 9 个工厂返回嵌套采样器实现类（对应 $1..$9，C# 嵌套命名见各节）。
/// </summary>
public static class ShoreNoise
{
    /// <summary>对应 Java ShoreNoise.sandyBeach(Seed)：new ShoreNoise$1(seed)。</summary>
    public static ShoreNoiseSampler SandyBeach(Seed seed) => new SandyBeachSampler(seed);

    /// <summary>对应 Java ShoreNoise.setbackCliffs(Seed)：new ShoreNoise$2(seed)。</summary>
    public static ShoreNoiseSampler SetbackCliffs(Seed seed) => new SetbackCliffsSampler(seed);

    /// <summary>对应 Java ShoreNoise.dunes(Seed)：new ShoreNoise$3(seed)。</summary>
    public static ShoreNoiseSampler Dunes(Seed seed) => new DunesSampler(seed);

    /// <summary>对应 Java ShoreNoise.embayments(Seed)：new ShoreNoise$4(seed)。</summary>
    public static ShoreNoiseSampler Embayments(Seed seed) => new EmbaymentsSampler(seed);

    /// <summary>对应 Java ShoreNoise.rockyShores(Seed)：new ShoreNoise$5(seed)。</summary>
    public static ShoreNoiseSampler RockyShores(Seed seed) => new RockyShoresSampler(seed);

    /// <summary>对应 Java ShoreNoise.classic(Seed)：new ShoreNoise$6(seed)。</summary>
    public static ShoreNoiseSampler Classic(Seed seed) => new ClassicSampler(seed);

    /// <summary>对应 Java ShoreNoise.seaStacks(Seed)：new ShoreNoise$7(seed)。</summary>
    public static ShoreNoiseSampler SeaStacks(Seed seed) => new SeaStacksSampler(seed);

    /// <summary>对应 Java ShoreNoise.upperTerrace(Seed)：new ShoreNoise$8(seed)。</summary>
    public static ShoreNoiseSampler UpperTerrace(Seed seed) => new UpperTerraceSampler(seed);

    /// <summary>对应 Java ShoreNoise.lowerTerrace(Seed)：new ShoreNoise$9(seed)。</summary>
    public static ShoreNoiseSampler LowerTerrace(Seed seed) => new LowerTerraceSampler(seed);

    /// <summary>
    /// 对应 Java ShoreNoise.widthFunction(boolean,double,double,double,double)（私有）：
    /// v=d5+(d1*d1)/(d3*d3)*(d7-d5)；ocean 时返回 max(v,d7)，否则 min(v,d7)。$4/$5/$7/$8/$9 用到。
    /// </summary>
    internal static double WidthFunction(bool ocean, double d1, double d3, double d5, double d7)
    {
        double v = d5 + (d1 * d1) / (d3 * d3) * (d7 - d5);
        return ocean ? Math.Max(v, d7) : Math.Min(v, d7);
    }

    /// <summary>
    /// 对应 Java ShoreNoise.simpleBeach(double,double,double,double)（私有）：
    /// b8=d0+2；b10=d0-2；b12=d0-4；d6&gt;0.1 返回 clampedMap(d6,0.1,0.25,b10,b12)；
    /// d4&lt;0.3 返回 map(d4,0.3,0,min(d2,b8),b10)；否则 t=map(d4,0.3,0.5,min(d2,b8),d2) 再返回 clampedMap(d6,0,0.1,t,b10)。
    /// 调用形如 simpleBeach(tideLevel, height, landW?, oceanW?)，槽位原样保留。
    /// </summary>
    internal static double SimpleBeach(double d0, double d2, double d4, double d6)
    {
        double b8 = d0 + 2.0d;
        double b10 = d0 - 2.0d;
        double b12 = d0 - 4.0d;
        if (d6 > 0.1d) return Mth.ClampedMap(d6, 0.1d, 0.25d, b10, b12);
        if (d4 < 0.3d) return Mth.Map(d4, 0.3d, 0.0d, Math.Min(d2, b8), b10);
        double t = Mth.Map(d4, 0.3d, 0.5d, Math.Min(d2, b8), d2);
        return Mth.ClampedMap(d6, 0.0d, 0.1d, t, b10);
    }

    /// <summary>
    /// 对应 Java ShoreNoise.simpleBeachNoLandBlend(double,double,double,double)（私有）：
    /// b8=d0-1；b10=d0-4；返回 clampedMap(d6,0,0.5,b8,b10)。$2 用到。
    /// </summary>
    internal static double SimpleBeachNoLandBlend(double d0, double d2, double d4, double d6)
    {
        double b8 = d0 - 1.0d;
        double b10 = d0 - 4.0d;
        return Mth.ClampedMap(d6, 0.0d, 0.5d, b8, b10);
    }

    /// <summary>
    /// 对应 Java ShoreNoise$1（sandyBeach 采样器）。
    /// 构造：tideLevelNoise=TFGBiomeNoise.shoreTideLevelNoise(seed)。
    /// setColumn：sandHeight=simpleBeach(tide, height, d7, d5)；weight=d11；返回 sandHeight。noise：y&lt;=sand 或 weight&gt;0.5 返回 0，否则 clamp((y-sand)/8,0,1)*clampedMap(weight,0,0.5,0.7,0)。
    /// </summary>
    public sealed class SandyBeachSampler : ShoreNoiseSampler
    {
        private readonly Noise2D tideLevelNoise;
        private double sandHeight;
        private double weight;

        /// <summary>对应 Java ShoreNoise$1(Seed) 构造器体。</summary>
        public SandyBeachSampler(Seed seed) { tideLevelNoise = TFGBiomeNoise.ShoreTideLevelNoise(seed); }

        /// <summary>对应 Java ShoreNoise$1.setColumnAndSampleHeight（BiomeExtension 未使用，已去掉，见 ShoreNoiseSampler 注释）。</summary>
        public double SetColumnAndSampleHeight(double height, int x, int z, double d5, double d7, double d9, double d11, double d14, double d16)
        {
            sandHeight = SimpleBeach(tideLevelNoise.Noise(x, z), height, d7, d5);
            weight = d11;
            return sandHeight;
        }

        /// <summary>对应 Java ShoreNoise$1.noise(int,double)。</summary>
        public double Noise(int y, double v)
        {
            if (y <= sandHeight || weight > 0.5d) return 0.0d;
            double t = Mth.Clamp((y - sandHeight) / 8.0d, 0.0d, 1.0d);
            return t * Mth.Map(weight, 0.0d, 0.5d, 0.7d, 0.0d);
        }
    }

    /// <summary>
    /// 对应 Java ShoreNoise$2（setbackCliffs 采样器）。
    /// 构造：bankNoise=OpenSimplex2D(seed).spread(0.03).abs().scaled(-1,8)；cliffNoise=TFGBiomeNoise.cliffNoise(seed)；
    /// tideLevelNoise=shoreTideLevelNoise(seed)；cliffBaseWeight=0.25；cliffTopWeight=0.45。
    /// setColumn/noise/edgeFunction 逐字翻译（cliffNoise 为 Noise3D 存根，调用即抛，见 Noise3D 注释）。
    /// </summary>
    public sealed class SetbackCliffsSampler : ShoreNoiseSampler
    {
        private readonly Noise2D bankNoise;
        private readonly Noise3D cliffNoise;
        private readonly Noise2D tideLevelNoise;
        private readonly double cliffBaseWeight = 0.25d;
        private readonly double cliffTopWeight = 0.45d;
        private double bankHeight;
        private double landWeight;
        private int x;
        private int z;
        private double yTop;
        private double sandHeight;

        /// <summary>对应 Java ShoreNoise$2(Seed) 构造器体。</summary>
        public SetbackCliffsSampler(Seed seed)
        {
            bankNoise = new OpenSimplex2D(seed.SeedValue).Spread(0.03d).Abs().Scaled(-1.0d, 8.0d);
            cliffNoise = TFGBiomeNoise.CliffNoise(seed);
            tideLevelNoise = TFGBiomeNoise.ShoreTideLevelNoise(seed);
        }

        /// <summary>对应 Java ShoreNoise$2.setColumnAndSampleHeight（BiomeExtension 未使用，已去掉）。d7=landWeight；d5>0.25…注意：land>=0.25 时 bankHeight=raw 但返回 height（字节码 98-105，照抄）。</summary>
        public double SetColumnAndSampleHeight(double height, int x, int z, double d5, double d7, double d9, double d11, double d14, double d16)
        {
            this.x = x;
            this.z = z;
            landWeight = d7;
            sandHeight = SimpleBeachNoLandBlend(tideLevelNoise.Noise(x, z), height, d7, d5);
            yTop = height;
            double tide4 = tideLevelNoise.Noise(x, z) - 4.0d;
            double raw = bankNoise.Noise(x, z) + sandHeight;
            if (d7 >= 0.25d)
            {
                bankHeight = raw;
                return height;
            }
            else if (d5 > 0)
            {
                bankHeight = Mth.ClampedMap(d5, 0.0d, 0.25d, raw, tide4);
            }
            else
            {
                bankHeight = raw;
            }
            bankHeight = Mth.ClampedMap(d11 + d7 / 2.0d, 0.5d, 1.0d, sandHeight, bankHeight);
            return bankHeight;
        }

        /// <summary>对应 Java ShoreNoise$2.noise(int,double)：y&lt;=bank 返回 0；land&lt;0.25 返回 0.7；t1=clampedMap(y,bank,yTop,0.3,1)，t2=clampedMap(land,0.25,0.45,0,1)；返回 (t1-cliff*e1*e2-t2)*3。</summary>
        public double Noise(int y, double v)
        {
            if (y <= bankHeight) return 0.0d;
            if (landWeight < 0.25d) return 0.7d;
            double t1 = Mth.ClampedMap(y, bankHeight, yTop, 0.3d, 1.0d);
            double t2 = Mth.ClampedMap(landWeight, 0.25d, 0.45d, 0.0d, 1.0d);
            double c = cliffNoise.Noise(x, y, z);
            return (t1 - c * EdgeFunction(t1) * EdgeFunction(t2) - t2) * 3.0d;
        }

        /// <summary>对应 Java ShoreNoise$2.edgeFunction(double)：min(3-6*|v-0.5|, 1)。</summary>
        public double EdgeFunction(double v) => Math.Min(3.0d - 6.0d * Math.Abs(v - 0.5d), 1.0d);
    }

    /// <summary>
    /// 对应 Java ShoreNoise$3（dunes 采样器；C# 嵌套名 DunesSampler，避免与工厂方法 Dunes 同名；工厂名仍为 Dunes）。
    /// 构造：warpNoise=OpenSimplex2D(seed).scaled(-10,10).spread(0.05)；
    /// duneNoise=OpenSimplex2D(seed).spread(0.03).abs().scaled(-2,6.5).warped(warpNoise) —— 注意 Java 此处是 Noise2D.warped(OpenSimplex2D) 默认方法（域扭曲），viewer 无实现，此处按等价形状转写为“warp 偏移采样”（未验证，见注释）。
    /// tideLevelNoise=shoreTideLevelNoise(seed)。
    /// </summary>
    public sealed class DunesSampler : ShoreNoiseSampler
    {
        private readonly OpenSimplex2D warpNoise;
        private readonly Noise2D duneNoise;
        private readonly Noise2D tideLevelNoise;
        private double duneHeight;
        private double sandHeight;

        /// <summary>对应 Java ShoreNoise$3(Seed) 构造器体。warped شكل：this 在 warp 扭曲后坐标采样；viewer 无 FNL 域扭曲，以 warp.noise 偏移近似（未验证）。</summary>
        public DunesSampler(Seed seed)
        {
            warpNoise = new OpenSimplex2D(seed.SeedValue).Scaled(-10.0d, 10.0d).Spread(0.05d);
            var raw = new OpenSimplex2D(seed.SeedValue).Spread(0.03d).Abs().Scaled(-2.0d, 6.5d);
            var warp = warpNoise;
            duneNoise = Noise2D.Fn((x, z) => raw.Noise(x + warp.Noise(x, z), z + warp.Noise(z, x)));
            tideLevelNoise = TFGBiomeNoise.ShoreTideLevelNoise(seed);
        }

        /// <summary>对应 Java ShoreNoise$3.setColumnAndSampleHeight（BiomeExtension 未使用，已去掉）。d5=ocean。</summary>
        public double SetColumnAndSampleHeight(double height, int x, int z, double d5, double d7, double d9, double d11, double d14, double d16)
        {
            sandHeight = SimpleBeach(tideLevelNoise.Noise(x, z), height, d7, d5);
            double tide4 = tideLevelNoise.Noise(x, z) - 4.0d;
            double raw = duneNoise.Noise(x, z) + sandHeight;
            duneHeight = d5 > 0 ? Mth.ClampedMap(d5, 0.0d, 0.25d, raw, tide4) : raw;
            duneHeight = Mth.ClampedMap(d11, 0.5d, 1.0d, sandHeight, duneHeight);
            return duneHeight;
        }

        /// <summary>对应 Java ShoreNoise$3.noise(int,double)：y&lt;=dune 返回 clampedMap(y,sand,dune,-0.5,0)，否则 1.3。</summary>
        public double Noise(int y, double v)
        {
            if (y <= duneHeight) return Mth.ClampedMap(y, sandHeight, duneHeight, -0.5d, 0.0d);
            return 1.3d;
        }
    }

    /// <summary>
    /// 对应 Java ShoreNoise$4（embayments 采样器）。
    /// 构造：rockShelfIntensity=simplex(seed+5252).octaves(3).spread(0.03).scaled(-0.8,1)；
    /// steepnessNoise=simplex(seed+224).octaves(2).spread(0.11) 经 clampedScaled(-0.7,0.7,0,0.3)；
    /// roughnessNoise=simplex(seed).octaves(3).spread(0.09).scaled(-3,3)；
    /// tidepoolNoise=simplex(seed+492).octaves(3).spread(0.09) 经 clampedScaled(-1,0,-5,0)；
    /// caveNoise=cliffNoise(seed).scaled(0,0.12)（Noise3D 存根）；tideLevelNoise=shoreTideLevelNoise(seed)；topShelfEdge=0.7；midShelfEdge=0.35。
    /// </summary>
    public sealed class EmbaymentsSampler : ShoreNoiseSampler
    {
        private readonly Noise2D rockShelfIntensity;
        private readonly Noise2D steepnessNoise;
        private readonly Noise2D roughnessNoise;
        private readonly Noise2D tidepoolNoise;
        private readonly Noise3D caveNoise;
        private readonly Noise2D tideLevelNoise;
        private readonly double topShelfEdge = 0.7d;
        private readonly double midShelfEdge = 0.35d;
        private int x;
        private int z;
        private double tideLevel;
        private double oceanWeight; // Java 有此字段（d5 存入），noise 中未使用，照抄形状
        private double sandHeight;
        private double shelfProgress;
        private double height;
        private double topShelfHeight;
        private double midShelfHeight;

        /// <summary>对应 Java ShoreNoise$4(Seed) 构造器体。</summary>
        public EmbaymentsSampler(Seed seed)
        {
            rockShelfIntensity = new OpenSimplex2D(seed.SeedValue + 5252).Octaves(3).Spread(0.03d).Scaled(-0.8d, 1.0d);
            steepnessNoise = TFGNoiseHelpers.ClampedScaled(
                new OpenSimplex2D(seed.SeedValue + 224).Octaves(2).Spread(0.11d), -0.7d, 0.7d, 0.0d, 0.3d);
            roughnessNoise = new OpenSimplex2D(seed.SeedValue).Octaves(3).Spread(0.09d).Scaled(-3.0d, 3.0d);
            tidepoolNoise = TFGNoiseHelpers.ClampedScaled(
                new OpenSimplex2D(seed.SeedValue + 492).Octaves(3).Spread(0.09d), -1.0d, 0.0d, -5.0d, 0.0d);
            caveNoise = TFGBiomeNoise.CliffNoise(seed).Scaled(0.0d, 0.12d);
            tideLevelNoise = TFGBiomeNoise.ShoreTideLevelNoise(seed);
        }

        /// <summary>对应 Java ShoreNoise$4.setColumnAndSampleHeight（BiomeExtension 未使用，已去掉）。d5=ocean，d7=land。</summary>
        public double SetColumnAndSampleHeight(double height, int x, int z, double d5, double d7, double d9, double d11, double d14, double d16)
        {
            tideLevel = tideLevelNoise.Noise(x, z);
            sandHeight = SimpleBeach(tideLevel, height, d7, d5);
            this.x = x;
            this.z = z;
            double oceanWeight = d5;
            double rough = roughnessNoise.Noise(x, z) + tidepoolNoise.Noise(x, z);
            topShelfHeight = 63.0d + rough + 15.0d;
            midShelfHeight = 63.0d + rough + 9.0d;
            double intensity = rockShelfIntensity.Noise(x, z);
            if (d5 > 0.1d)
            {
                // 字节码：ClampedMap(d5, 0.1, 0.3, intensity, intensity - d5*3)。
                shelfProgress = Mth.ClampedMap(d5, 0.1d, 0.3d, intensity, intensity - d5 * 3.0d);
            }
            else
            {
                // 字节码：t=ClampedMap(d7, 0.4, 0, intensity, intensity+d7*2)；shelf=ClampedMap(d5, 0, 0.1, intensity+t, intensity)。
                double t = Mth.ClampedMap(d7, 0.4d, 0.0d, intensity, intensity + d7 * 2.0d);
                shelfProgress = Mth.ClampedMap(d5, 0.0d, 0.1d, intensity + t, intensity);
            }
            double steep = steepnessNoise.Noise(x, z);
            if (shelfProgress > topShelfEdge + steep) height = topShelfHeight;
            else if (shelfProgress > topShelfEdge) height = Mth.Map(shelfProgress, topShelfEdge, topShelfEdge + steep, midShelfHeight, topShelfHeight);
            else if (shelfProgress > midShelfEdge + steep) height = midShelfHeight;
            else if (shelfProgress > midShelfEdge) height = Mth.Map(shelfProgress, midShelfEdge, midShelfEdge + steep, sandHeight, midShelfHeight);
            else height = sandHeight;
            this.height = height;
            return height;
        }

        /// <summary>
        /// 对应 Java ShoreNoise$4.noise(int,double)：y&lt;=sand 返回 -0.6；height&lt;=mid 时走洞穴分支（0.4+3*(w-progress)，w=widthFunction(true, y-tide, mid-tide, 0.35, 0.35+cave)）；y&lt;=height 返回 0，否则 0.7。
        /// caveNoise 为存根（调用即抛）。
        /// </summary>
        public double Noise(int y, double v)
        {
            if (y <= sandHeight) return -0.6d;
            if (height <= midShelfHeight)
            {
                double c = caveNoise.Noise(x, y, z);
                double w = WidthFunction(true, y - tideLevel, midShelfHeight - tideLevel, 0.35d, 0.35d + c);
                return 0.4d + 3.0d * (w - shelfProgress);
            }
            if (y <= height) return 0.0d;
            return 0.7d;
        }
    }

    /// <summary>
    /// 对应 Java ShoreNoise$5（rockyShores 采样器）。
    /// 构造：rockShelfIntensity/steepnessNoise/roughnessNoise/tidepoolNoise/tideLevelNoise 同 $4；
    /// cellularNoise=TFGCellular2D(seed+323).spread(0.022)；
    /// punchbowlCarvingNoise=lambda$$0（cell：noise&gt;0.25 且 f2&lt;0.5 返回 1，否则 f1）；
    /// punchbowlSizeNoise=simplex.octaves(3).spread(0.06) 经 clampedScaled(-0.7,0.7,-0.05,0.15)；
    /// topShelfEdge=0.7；midShelfEdge=0.35；lowShelfEdge=0.1。
    /// </summary>
    public sealed class RockyShoresSampler : ShoreNoiseSampler
    {
        private readonly Noise2D rockShelfIntensity;
        private readonly Noise2D steepnessNoise;
        private readonly Noise2D roughnessNoise;
        private readonly Noise2D tidepoolNoise;
        private readonly Noise2D tideLevelNoise;
        private readonly TFGCellular2D cellularNoise;
        private readonly Noise2D punchbowlCarvingNoise;
        private readonly Noise2D punchbowlSizeNoise;
        private readonly double topShelfEdge = 0.7d;
        private readonly double midShelfEdge = 0.35d;
        private readonly double lowShelfEdge = 0.1d;
        private int x;
        private int z;
        private double oceanWeight;
        private double oceanEdgeHeight;
        private double shelfProgress;
        private double height;
        private double topShelfHeight;
        private double midShelfHeight;
        private double lowShelfHeight;

        /// <summary>对应 Java ShoreNoise$5(Seed) 构造器体。</summary>
        public RockyShoresSampler(Seed seed)
        {
            rockShelfIntensity = new OpenSimplex2D(seed.SeedValue + 5252).Octaves(3).Spread(0.03d).Scaled(-0.8d, 1.0d);
            steepnessNoise = TFGNoiseHelpers.ClampedScaled(
                new OpenSimplex2D(seed.SeedValue + 224).Octaves(2).Spread(0.11d), -0.7d, 0.7d, 0.0d, 0.3d);
            roughnessNoise = new OpenSimplex2D(seed.SeedValue).Octaves(3).Spread(0.09d).Scaled(-3.0d, 3.0d);
            tidepoolNoise = TFGNoiseHelpers.ClampedScaled(
                new OpenSimplex2D(seed.SeedValue + 492).Octaves(3).Spread(0.09d), -1.0d, 0.0d, -5.0d, 0.0d);
            tideLevelNoise = TFGBiomeNoise.ShoreTideLevelNoise(seed);
            cellularNoise = new TFGCellular2D(seed.SeedValue + 323).Spread(0.022d);
            var cell = cellularNoise;
            punchbowlCarvingNoise = Noise2D.Fn((x, z) =>
            {
                var c = cell.Cell(x, z);
                if (c.Noise > 0.25d && c.F2 < 0.5d) return 1.0d;
                return c.F1;
            });
            punchbowlSizeNoise = TFGNoiseHelpers.ClampedScaled(
                new OpenSimplex2D(seed.SeedValue).Octaves(3).Spread(0.06d), -0.7d, 0.7d, -0.05d, 0.15d);
        }

        /// <summary>对应 Java ShoreNoise$5.setColumnAndSampleHeight（BiomeExtension 未使用，已去掉）。d5=ocean，d7=land。</summary>
        public double SetColumnAndSampleHeight(double height, int x, int z, double d5, double d7, double d9, double d11, double d14, double d16)
        {
            double tide = tideLevelNoise.Noise(x, z);
            oceanEdgeHeight = tide - 4.0d;
            this.x = x;
            this.z = z;
            oceanWeight = d5;
            double rough = roughnessNoise.Noise(x, z) + tidepoolNoise.Noise(x, z);
            topShelfHeight = 63.0d + rough + 15.0d;
            midShelfHeight = 63.0d + rough + 9.0d;
            lowShelfHeight = 63.0d + rough + 3.0d;
            double intensity = rockShelfIntensity.Noise(x, z);
            if (d5 > 0.1d)
            {
                // 字节码：ClampedMap(d5, 0.1, 0.3, intensity, intensity - d5*3)。
                shelfProgress = Mth.ClampedMap(d5, 0.1d, 0.3d, intensity, intensity - d5 * 3.0d);
            }
            else
            {
                // 字节码：t=ClampedMap(d7, 0.4, 0, intensity, intensity+d7*2)；shelf=ClampedMap(d5, 0, 0.1, intensity+t, intensity)。
                double t = Mth.ClampedMap(d7, 0.4d, 0.0d, intensity, intensity + d7 * 2.0d);
                shelfProgress = Mth.ClampedMap(d5, 0.0d, 0.1d, intensity, intensity + t);
            }
            double steep = steepnessNoise.Noise(x, z);
            if (shelfProgress > topShelfEdge + steep) height = topShelfHeight;
            else if (shelfProgress > topShelfEdge) height = Mth.Map(shelfProgress, topShelfEdge, topShelfEdge + steep, midShelfHeight, topShelfHeight);
            else if (shelfProgress > midShelfEdge + steep) height = midShelfHeight;
            else if (shelfProgress > midShelfEdge) height = Mth.Map(shelfProgress, midShelfEdge, midShelfEdge + steep, lowShelfHeight, midShelfHeight);
            else if (shelfProgress > lowShelfEdge - steep) height = lowShelfHeight;
            else height = oceanEdgeHeight;
            this.height = height;
            return height;
        }

        /// <summary>
        /// 对应 Java ShoreNoise$5.noise(int,double)：y&lt;=edge 返回 0；y&gt;=height 返回 0.7；
        /// height&lt;=low 时 base=0.4+3*(w1-progress)，w1=widthFunction(true,y-edge,low-edge,0.21,0.1)；
        /// carve&lt;0.25 时 base=max(base, 3*max(w2-carve,0))，w2=widthFunction(true,y-edge,top-edge,0.25-size,0.12-size)。
        /// </summary>
        public double Noise(int y, double v)
        {
            if (y <= oceanEdgeHeight) return 0.0d;
            if (y >= height) return 0.7d;
            double carve = punchbowlCarvingNoise.Noise(x, z);
            double b = 0.0d;
            if (height <= lowShelfHeight)
            {
                double w1 = WidthFunction(true, y - oceanEdgeHeight, lowShelfHeight - oceanEdgeHeight, 0.21000000000000002d, 0.1d);
                b = 0.4d + 3.0d * (w1 - shelfProgress);
            }
            if (carve < 0.25d)
            {
                double s = punchbowlSizeNoise.Noise(x, z);
                double w2 = WidthFunction(true, y - oceanEdgeHeight, topShelfHeight - oceanEdgeHeight, 0.25d - s, 0.12d - s);
                b = Math.Max(b, 3.0d * Math.Max(w2 - carve, 0.0d));
            }
            return b;
        }
    }

    /// <summary>
    /// 对应 Java ShoreNoise$6（classic 采样器）。
    /// 构造：shoreNoise=OpenSimplex2D(seed+8719234132).octaves(2).spread(0.003000000026077032).scaled(-0.1,1.1)。
    /// setColumn 用到 IBiomeExtension.tfg$getShoreBaseHeight，此处改为显式 int shoreBaseHeight 参数（Java 10 参中的 BiomeExtension 已去掉，见 ShoreNoiseSampler 注释）。
    /// noise 沿用接口默认实现（Java $6 未定义 noise，默认返回第二参数）。
    /// </summary>
    public sealed class ClassicSampler : ShoreNoiseSampler
    {
        private readonly Noise2D shoreNoise;

        /// <summary>对应 Java ShoreNoise$6(Seed) 构造器体。</summary>
        public ClassicSampler(Seed seed)
        {
            shoreNoise = new OpenSimplex2D(seed.SeedValue + 8719234132).Octaves(2).Spread(0.003000000026077032d).Scaled(-0.1d, 1.1d);
        }

        /// <summary>对应 Java ShoreNoise$6.setColumnAndSampleHeight（BiomeExtension→shoreBaseHeight int；其余槽位不变，多一个尾参）。d9=land，d14/d16 为海洋/陆地高度。</summary>
        public double SetColumnAndSampleHeight(double height, int x, int z, double d5, double d7, double d9, double d11, double d14, double d16, int shoreBaseHeight)
        {
            int e = shoreBaseHeight;
            double s = shoreNoise.Noise(x, z);
            double a = Mth.Clamp(Mth.Map(height, e, e + 20, 0.0d, 0.6d) + s, 0.0d, 1.0d);
            double b = 1.0d - (1.0d - a) * (1.0d - a);
            double c = Mth.Lerp(b, 0.8d, 0.515d);
            double d = 1.15d - 0.3d * c;
            double e2 = d9 < c ? Mth.Map(d9, 0.5d, c, 0.5d, d) : Mth.Map(d9, c, 1.0d, d, 1.0d);
            double f1 = 1.0d - d9;
            double f2 = 1.0d - e2;
            double r = Math.Max(e2 / d9 * d14 + f2 / f1 * d16, e);
            if (r < height) height = r;
            return height;
        }

        /// <summary>实现接口所需的前 9 参版本（shoreBaseHeight 未知时抛，防误用；Java 原签名无此重载）。</summary>
        public double SetColumnAndSampleHeight(double height, int x, int z, double d5, double d7, double d9, double d11, double d14, double d16)
            => throw new NotSupportedException("Classic 需要 shoreBaseHeight，请调用 10 参重载（Java 原从 BiomeExtension 取，viewer 无此类型）。");
    }

    /// <summary>
    /// 对应 Java ShoreNoise$7（seaStacks 采样器）。
    /// 构造：minStackDensity=0.85；noiseScale=3.0；cellularNoise=TFGCellular2D(seed+323).spread(0.05)；
    /// seaStackDistributionNoise=OpenSimplex2D(seed+5424).octaves(2).map(1-|v|).spread(0.015)；
    /// f2MinusF1Noise=lambda$$1（cell：f1&gt;0 返回 f2-f1，否则 1）；
    /// f1Noise=lambda$$2（cell：dist=seaStack.noise(cell.x,cell.y)；dist&gt;=0.85 返回 3，否则 f1）；
    /// cliffNoise=cliffNoise(seed)（存根）；tideLevelNoise=shoreTideLevelNoise(seed)。
    /// </summary>
    public sealed class SeaStacksSampler : ShoreNoiseSampler
    {
        private readonly double minStackDensity = 0.85d;
        private readonly double noiseScale = 3.0d;
        private readonly TFGCellular2D cellularNoise;
        private readonly Noise2D seaStackDistributionNoise;
        private readonly Noise2D f2MinusF1Noise;
        private readonly Noise2D f1Noise;
        private readonly Noise3D cliffNoise;
        private readonly Noise2D tideLevelNoise;
        private double stackNoiseValue;
        private double sandHeight;
        private double landWeight;
        private double tideLevel;
        private double oceanWeightFactor;
        private int x;
        private int z;

        /// <summary>对应 Java ShoreNoise$7(Seed) 构造器体。</summary>
        public SeaStacksSampler(Seed seed)
        {
            cellularNoise = new TFGCellular2D(seed.SeedValue + 323).Spread(0.05d);
            seaStackDistributionNoise = new OpenSimplex2D(seed.SeedValue + 5424).Octaves(2)
                .Map(v => 1.0d - Math.Abs(v)).Spread(0.015d);
            var cell = cellularNoise;
            var dist = seaStackDistributionNoise;
            f2MinusF1Noise = Noise2D.Fn((x, z) =>
            {
                var c = cell.Cell(x, z);
                return c.F1 > 0 ? c.F2 - c.F1 : 1.0d;
            });
            f1Noise = Noise2D.Fn((x, z) =>
            {
                var c = cell.Cell(x, z);
                double d = dist.Noise(c.X, c.Y);
                return d >= 0.85d ? 3.0d : c.F1;
            });
            cliffNoise = TFGBiomeNoise.CliffNoise(seed);
            tideLevelNoise = TFGBiomeNoise.ShoreTideLevelNoise(seed);
        }

        /// <summary>对应 Java ShoreNoise$7.setColumnAndSampleHeight（BiomeExtension 未使用，已去掉）。d5=ocean，d7=land；sand=ClampedMap(d11,0.5,0.8,beach,min(beach,tide-1))；stack=f1n*ClampedMap(|f|,0,0.25,dist,1)；返回 ClampedMap(d5,0,0.5,height,d14/d9)。</summary>
        public double SetColumnAndSampleHeight(double height, int x, int z, double d5, double d7, double d9, double d11, double d14, double d16)
        {
            this.x = x;
            this.z = z;
            landWeight = d7;
            oceanWeightFactor = Mth.ClampedMap(d5, 0.1d, 0.25d, 1.0d, 0.0d);
            tideLevel = tideLevelNoise.Noise(x, z);
            double beach = SimpleBeach(tideLevel, height, d7, d5);
            sandHeight = Mth.ClampedMap(d11, 0.5d, 0.8d, beach, Math.Min(beach, tideLevel - 1.0d));
            double f = f2MinusF1Noise.Noise(x, z);
            double dist = Mth.ClampedMap(seaStackDistributionNoise.Noise(x, z), 0.2d, 0.6d, 3.0d, 1.0d);
            // 字节码：stack = f1Noise * ClampedMap(|f|, 0, 0.25, dist, 1)。
            stackNoiseValue = f1Noise.Noise(x, z) * Mth.ClampedMap(Math.Abs(f), 0.0d, 0.25d, dist, 1.0d);
            return Mth.ClampedMap(d5, 0.0d, 0.5d, height, d14 / d9);
        }

        /// <summary>
        /// 对应 Java ShoreNoise$7.noise(int,double)：y&lt;=sand 返回 0；
        /// c=0.04*|cliff(x,y-tide-1,z)|；w1..w4=(0.06/0.18/0.22/0.26+c)*oceanFactor；base=77-(tide+1)；
        /// edge=widthFunction(false, y-tide-1, base, w1, w2)；
        /// stack=clamp((stackNoise-edge)*10,0,1)*clampedMap(y, tide+1, 77, 3, 0.75)；
        /// land&lt;0.22+c 返回 stack，否则 k=clamp((widthFunction(true,dy,base,w4,w3)-land)*10,0,1)*3，返回 min(k, stack)。
        /// cliffNoise 为存根（调用即抛）。
        /// </summary>
        public double Noise(int y, double v)
        {
            if (y <= sandHeight) return 0.0d;
            double tide1 = tideLevel + 1.0d;
            double dy = y - tide1;
            double c = 0.04d * Math.Abs(cliffNoise.Noise(x, dy, z));
            double w1 = (0.06d + c) * oceanWeightFactor;
            double w2 = (0.18d + c) * oceanWeightFactor;
            double w3 = 0.22d + c;
            double w4 = 0.26d + c;
            double b = 77.0d - tide1;
            double edge = WidthFunction(false, dy, b, w1, w2);
            double stack = Mth.Clamp((stackNoiseValue - edge) * 10.0d, 0.0d, 1.0d)
                * Mth.Map(y, tide1, 77.0d, 3.0d, 0.75d);
            if (landWeight < 0.22d + c) return stack;
            double w = WidthFunction(true, dy, b, w4, w3);
            double k = Mth.Clamp((w - landWeight) * 10.0d, 0.0d, 1.0d) * 3.0d;
            return Math.Min(k, stack);
        }
    }

    /// <summary>
    /// 对应 Java ShoreNoise$8（upperTerrace 采样器）。
    /// 构造：noiseScale=3.0；cliffNoise=cliffNoise(seed)（存根）；lowerTerraceNoise=lowerTerraceNoise(seed)；upperTerraceNoise=upperTerraceNoise(seed)。
    /// setColumn 返回 upperTerrace.noise；noise 用 lowerTerrace 高度 + cliff 3D（存根）+ widthFunction。
    /// </summary>
    public sealed class UpperTerraceSampler : ShoreNoiseSampler
    {
        private readonly double noiseScale = 3.0d;
        private readonly Noise3D cliffNoise;
        private readonly Noise2D lowerTerraceNoise;
        private readonly Noise2D upperTerraceNoise;
        private double landWeight;
        private int x;
        private int z;

        /// <summary>对应 Java ShoreNoise$8(Seed) 构造器体。</summary>
        public UpperTerraceSampler(Seed seed)
        {
            cliffNoise = TFGBiomeNoise.CliffNoise(seed);
            lowerTerraceNoise = TFGBiomeNoise.LowerTerraceNoise(seed);
            upperTerraceNoise = TFGBiomeNoise.UpperTerraceNoise(seed);
        }

        /// <summary>对应 Java ShoreNoise$8.setColumnAndSampleHeight：存 x/z/landWeight(d7)，返回 upperTerrace.noise。</summary>
        public double SetColumnAndSampleHeight(double height, int x, int z, double d5, double d7, double d9, double d11, double d14, double d16)
        {
            this.x = x;
            this.z = z;
            landWeight = d7;
            return upperTerraceNoise.Noise(x, z);
        }

        /// <summary>
        /// 对应 Java ShoreNoise$8.noise(int,double)：low=lowerTerrace.noise；y&lt;=low 返回 0；
        /// c=0.04*|cliff(x,y-74,z)|；lo=0.32+c，hi=0.36+c；land&gt;=lo 返回 clamp((widthFunction(true,y-74,14,hi,lo)-land)*10,0,1)*3；
        /// 否则返回 clampedMap(y, low, low+6, 0, 3)。cliffNoise 为存根（调用即抛）。
        /// </summary>
        public double Noise(int y, double v)
        {
            double low = lowerTerraceNoise.Noise(x, z);
            if (y <= low) return 0.0d;
            double dy = y - 74.0d;
            double c = 0.04d * Math.Abs(cliffNoise.Noise(x, dy, z));
            double lo = 0.32d + c;
            double hi = 0.36d + c;
            if (landWeight >= lo)
            {
                double w = WidthFunction(true, dy, 14.0d, hi, lo);
                return Mth.Clamp((w - landWeight) * 10.0d, 0.0d, 1.0d) * 3.0d;
            }
            return Mth.ClampedMap(y, low, low + 6.0d, 0.0d, 3.0d);
        }
    }

    /// <summary>
    /// 对应 Java ShoreNoise$9（lowerTerrace 采样器）。
    /// 构造：noiseScale=1.0；cliffNoise=cliffNoise(seed)（存根）；lowerTerraceNoise=lowerTerraceNoise(seed)；tideLevelNoise=shoreTideLevelNoise(seed)。
    /// setColumn：存 x/z/ocean(d5)、lowerTerrace 高度、sandHeight=simpleBeach(tide,height,d7,d5)，返回 lowerTerrace 高度。
    /// noise：y&lt;=sand 返回 0；c=0.12*|cliff(x,y-61,z)|；hi=0.26-c，lo=0.22-c；ocean&lt;lo 返回 0；
    /// 否则 w=widthFunction(false,y-61,13,lo,hi)，返回 clamp((ocean-w)*20,0,1)*1。
    /// </summary>
    public sealed class LowerTerraceSampler : ShoreNoiseSampler
    {
        private readonly double noiseScale = 1.0d;
        private readonly Noise3D cliffNoise;
        private readonly Noise2D lowerTerraceNoise;
        private readonly Noise2D tideLevelNoise;
        private double oceanWeight;
        private double lowerTerraceHeight;
        private double sandHeight;
        private int x;
        private int z;

        /// <summary>对应 Java ShoreNoise$9(Seed) 构造器体。</summary>
        public LowerTerraceSampler(Seed seed)
        {
            cliffNoise = TFGBiomeNoise.CliffNoise(seed);
            lowerTerraceNoise = TFGBiomeNoise.LowerTerraceNoise(seed);
            tideLevelNoise = TFGBiomeNoise.ShoreTideLevelNoise(seed);
        }

        /// <summary>对应 Java ShoreNoise$9.setColumnAndSampleHeight（BiomeExtension 未使用，已去掉）。d5=ocean，d7=land。</summary>
        public double SetColumnAndSampleHeight(double height, int x, int z, double d5, double d7, double d9, double d11, double d14, double d16)
        {
            this.x = x;
            this.z = z;
            oceanWeight = d5;
            lowerTerraceHeight = lowerTerraceNoise.Noise(x, z);
            sandHeight = SimpleBeach(tideLevelNoise.Noise(x, z), height, d7, d5);
            return lowerTerraceHeight;
        }

        /// <summary>对应 Java ShoreNoise$9.noise(int,double)。cliffNoise 为存根（调用即抛）。</summary>
        public double Noise(int y, double v)
        {
            if (y <= sandHeight) return 0.0d;
            double dy = y - 61.0d;
            double c = 0.12d * Math.Abs(cliffNoise.Noise(x, dy, z));
            double hi = 0.26d - c;
            double lo = 0.22d - c;
            if (oceanWeight < lo) return 0.0d;
            double w = WidthFunction(false, dy, 13.0d, lo, hi);
            return Mth.Clamp((oceanWeight - w) * 20.0d, 0.0d, 1.0d) * 1.0d;
        }
    }
}

/*
《翻译报告（写入时记录，详见任务回复）》
- 新建 src\TfgNoise.cs，命名空间 TfcViewer.World.Tfg。
- 19 个 javap 文件 → C# 类：TFGNoiseHelpers / TFGBiomeNoise / TFGCellular2D + 嵌套 TFGCell / CenteredFeatureNoise（含嵌套 Cinder/TuffRing/Tuya）/
  CenteredFeatureNoiseSampler / CenteredFeatureBlendType(+扩展) / ShoreNoise（含嵌套 *Sampler，见各节）/
  ShoreNoiseSampler / Noise3D + OpenSimplex3D（后两个为编译所需的最小存根，见“未翻译/存疑”）。
- 未翻译（诚实报告）：① Noise3D/OpenSimplex3D 真实 3D 采样（viewer 无 FNL 3D 实现；cliffNoise 及 $2/$4/$7/$8/$9 的 cliff 采样调用即抛 NotSupportedException）；
  ② OpenSimplex2D.warped 域扭曲（viewer FNLite 无 DomainWarp；火山系 6 方法保持调用形状、运行时抛；DunesSampler 的 duneNoise.warped 按“warp 偏移采样”近似，已标未验证）；
  ③ 依赖 MC/TFC 注册表与世界类型的方法：CenteredFeatureNoise$1/2/3.setColumnAndSampleHeight/getCenterBiome/isValidBiome/calculateCenter、$1.modifyHeightShieldVolcano、
  Classic 的 BiomeExtension 参数（改为显式 shoreBaseHeight）、ShoreNoiseSampler/ShoreNoise 9 参签名的 BiomeExtension 去掉（$6 除外均未使用，$6 改显式参数）；
  ④ ShoreNoise$6.noise 沿用接口默认实现（Java $6 未定义，默认返回第二参数，已用 tfgcore javap -c 核对）；
  ⑤ Embayments/RockyShores.setColumn 中 shelfProgress 的 ocean 分支：字节码为 m_144851(intensity, intensity, d5*3-intensity, …) 嵌套（inMin==value 的退化映射），已逐字转写为 Mth.Map(intensity, intensity, …)（语义可疑但与字节码一致）；
  ⑥ glacialSurfaceTexture 的 triangle 链按字节码恒为 0（triangle 返回恒非负再 min(·,0)），逐字翻译未改；
  ⑦ glacialValleyShapeNoise 的 lambda$50 先算 6*v*v 后弃用，按有效语义转写并注释；
  ⑧ RockyShores.setColumn 末段 lowShelf 分支字节码含 steep 消项后的恒真比较，低 shelf/edge 回退段按字节码转写（该段已标存疑，待 cfr 反编译复核）。
*/
