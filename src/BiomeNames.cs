using TfcViewer.World.Region;

namespace TfcViewer.World.Layer;

/// <summary>
/// 层 id → biome 路径（带命名空间，如 <c>tfc:plains</c>），按 worldgen 选表。
/// </summary>
/// <remarks>
/// TFG（群峦格雷）只有 109 层，且 id 顺序与 TFC 4.2.x 的 125 层**完全不同**：
/// 例如 TFG 的 PLAINS=4，而 TFC 的 4 是 deep_ocean_atolls；TFG 的 RIVER=31，TFC 的 31 是 shore。
/// 一旦用错表，查出来的群系名整体错位 → biome_colors.json 查不到 → 渲染回退成哈希随机色，
/// 图例颜色与地图配色全乱（名字也跟着错）。所以凡是要把层 id 转成显示名/配色 key 的地方，
/// 一律经过本类，不要再直接调 TFCLayers.GetFromLayerId。
/// </remarks>
public static class BiomeNames
{
    /// <summary>层 id → 该 worldgen 下的 biome 路径；越界返回占位名（不抛异常，避免渲染线程崩）</summary>
    public static string Get(Worldgen worldgen, int layerId)
    {
        if (worldgen == Worldgen.Tfg)
            return layerId >= 0 && layerId < TfgLayers.Count
                ? TfgLayers.GetName(layerId)
                : $"tfg:unknown_{layerId}";

        return layerId >= 0 && layerId < TFCLayers.Count
            ? TFCLayers.GetFromLayerId(layerId)
            : $"tfc:unknown_{layerId}";
    }
}
