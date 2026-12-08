using TfcViewer.Core;

namespace TfcViewer.Climate;

/// <summary>
/// 等价 TFC 4.x（MC 1.21）的 <c>net.dries007.tfc.client.overworld.SolarCalculator</c>：
/// 纬度先用三角波映射到 ±π/2，再由「太阳赤纬 + 时角」算天顶角，最后把天顶角折成太阳时（0..24000）。
/// TFC 4.x 的日温差就取自这套太阳时；TFG（3.2.28 fork）没有这一套，日温差只看小时数。
/// </summary>
/// <remarks>
/// 逐行对应 4.1.2 字节码（CFR 反编译）：
/// <code>
/// getLatitude(z, hemiScale) = Helpers.triangle(-π/2, 0, 1/(4·hemiScale), z - hemiScale/2)
/// getSunPosition: declination = 0.40910518·sin(2π·(0.7780822 + fractionOfYear))
///                 hourAngle   = 2π·(0.5 - fractionOfDay)
///                 zenith      = acos(clamp(sinL·sinD + cosL·cosD·cos(hourAngle), -1, 1))
/// getSunBasedDayTime: 按 zenith 相对 π/2 的位置分段线性映射到 0..24000
/// </code>
/// hemiScale 在 TFC 4.x 里就是 <c>hemisphereScale()</c> = temperatureScale。
/// </remarks>
public static class SolarModel
{
    public const float HalfPi = 1.5707964f;

    /// <summary>SolarCalculator.getLatitude：纬度弧度（-π/2 南极 … +π/2 北极）</summary>
    public static float Latitude(int z, float hemisphereScale)
        => hemisphereScale == 0f
            ? 0f
            : ClimateModel.Triangle(-HalfPi, 0f, 1f / (4f * hemisphereScale), z - 0.5f * hemisphereScale);

    /// <summary>SolarCalculator.getInNorthernHemisphere</summary>
    public static bool InNorthernHemisphere(int z, float hemisphereScale)
    {
        if (hemisphereScale == 0f) return true;
        int adjustedZ = z - (int)(hemisphereScale / 2f);
        int poleToPole = (int)(hemisphereScale * 2f);
        int normalized = PositiveModulo(adjustedZ, poleToPole * 2);
        return normalized > poleToPole;
    }

    /// <summary>SolarCalculator.getSunPosition 的 zenith 分量（弧度）</summary>
    public static float Zenith(int z, float hemisphereScale, float fractionOfYear, float fractionOfDay)
    {
        double latitude = Latitude(z, hemisphereScale);
        // Java: 0.40910518f * Mth.sin((float)(PI * 2 * (0.7780822f + fractionOfYear)))
        double declination = 0.40910518f * MathF.Sin((float)(Math.PI * 2 * (0.7780822f + fractionOfYear)));
        double hourAngle = (float)(Math.PI * 2 * (0.5f - fractionOfDay));
        double sinL = Math.Sin(latitude), cosL = CosFromSin(latitude, sinL);
        double sinD = Math.Sin(declination), cosD = CosFromSin(declination, sinD);
        double cosZenith = Math.Clamp(sinL * sinD + cosL * cosD * Math.Cos(hourAngle), -1.0, 1.0);
        return (float)Math.Acos(cosZenith);
    }

    /// <summary>org.joml.Math.cosFromSin：TFC 用的是 joml 的版本（±√(1-sin²) + 角度归约定符号），末尾舍入与 Math.Cos 不同</summary>
    private static double CosFromSin(double angle, double sin)
    {
        double cos = Math.Sqrt(1.0 - sin * sin);
        double a = angle + 1.5707963267948966;
        double b = a - (int)(a / (Math.PI * 2)) * (Math.PI * 2);
        if (b < 0.0) b = Math.PI * 2 + b;
        return b >= Math.PI ? -cos : cos;
    }

    /// <summary>SolarCalculator.getSunBasedDayTime：太阳时 0..24000（按 zenith 分段线性）</summary>
    public static int SunBasedDayTime(int z, float hemisphereScale, float fractionOfYear, float fractionOfDay)
    {
        float zenith = Zenith(z, hemisphereScale, fractionOfYear, fractionOfDay);
        if (fractionOfDay < 0.5f)
        {
            if (zenith > HalfPi)
            {
                float minZenith = Zenith(z, hemisphereScale, fractionOfYear, 0f);
                return ClampedMapToInt(zenith, minZenith, HalfPi, 18000f, 24000f);
            }
            float maxZenith = Zenith(z, hemisphereScale, fractionOfYear, 0.5f);
            return ClampedMapToInt(zenith, HalfPi, maxZenith, 0f, 6000f);
        }
        if (zenith < HalfPi)
        {
            float maxZenith = Zenith(z, hemisphereScale, fractionOfYear, 0.5f);
            return ClampedMapToInt(zenith, maxZenith, HalfPi, 6000f, 12000f);
        }
        float nightZenith = Zenith(z, hemisphereScale, fractionOfYear, 1f);
        return ClampedMapToInt(zenith, HalfPi, nightZenith, 12000f, 18000f);
    }

    /// <summary>太阳时 → 日内修正（TFC 4.x：fractionOfDay&lt;0.5 升，之后降，范围 -1..1）</summary>
    public static float HourModifier(int sunBasedDayTime)
    {
        float f = sunBasedDayTime / 24000f;
        return f < 0.5f
            ? Mth.Map(f, 0f, 0.5f, -1f, 1f)
            : Mth.Map(f, 0.5f, 1f, 1f, -1f);
    }

    /// <summary>
    /// MC 的 Mth.clampedMap 语义（先夹输入再映射，map 的运算顺序是 (v-min)*(newMax-newMin)/(max-min)+newMin）。
    /// 项目里的 Mth.ClampedMap 是「先映射再夹输出」，末尾浮点舍入不同；这里单独实现，避免动到已对拍的 worldgen 代码。
    /// </summary>
    private static int ClampedMapToInt(float value, float min, float max, float newMin, float newMax)
    {
        // MC: clampedMap = clampedLerp(inverseLerp(value, min, max), newMin, newMax)
        float delta = (value - min) / (max - min);
        delta = delta < 0f ? 0f : (delta > 1f ? 1f : delta);
        float mapped = newMin + delta * (newMax - newMin);
        return (int)mapped;
    }

    private static int PositiveModulo(int value, int modulus)
    {
        int r = value % modulus;
        return r < 0 ? r + modulus : r;
    }
}
