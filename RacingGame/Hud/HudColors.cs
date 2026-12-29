namespace RacingGame.Hud;

/// <summary>The colors of all displays as ImGui packs them: opacity, blue, green, red.</summary>
internal static class HudColors
{
    public const uint White = 0xFFFFF8F4;
    public const uint Gray = 0xFFC4B4A4;
    public const uint Cyan = 0xFFFFE63C;
    public const uint Blue = 0xFFFF6E32;
    public const uint Magenta = 0xFFA03CFF;
    public const uint Amber = 0xFF28B4FF;
    public const uint Orange = 0xFF3278FF;
    public const uint Red = 0xFF4040FF;
    public const uint LightBlue = 0xFFFFA550;
    public const uint Yellow = 0xFF3CE6FF;
    public const uint Pink = 0xFFE650FF;
    public const uint Green = 0xFF64FF8C;

    public static uint WithOpacity(uint color, float opacity) =>
        (color & 0x00FFFFFF) | ((uint)((color >> 24) * Math.Clamp(opacity, 0f, 1f)) << 24);

    /// <summary>Mixes two colors including their opacity.</summary>
    public static uint Mix(uint from, uint to, float share)
    {
        var result = 0u;

        for (var shift = 0; shift < 32; shift += 8)
        {
            var start = (from >> shift) & 0xFF;
            var end = (to >> shift) & 0xFF;
            result |= (uint)(start + (end - (float)start) * share) << shift;
        }

        return result;
    }
}
