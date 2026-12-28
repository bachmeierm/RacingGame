using System.Numerics;

namespace RacingGame.Simulation.Roads;

/// <summary>The irregular cross-section of a rock face.</summary>
internal static class RockFace
{
    public const int CornerCount = 6;

    /// <summary>How far the rock reaches away from the road at most in meters. The terrain covers its back.</summary>
    public const float MaxDepth = 6f;

    // The lower part is smooth and almost vertical, so that cars can scrape along it.
    private const float SmoothHeight = 1.1f;

    private const float BuriedHeight = 2f;
    private const int GrowthSamples = 14;
    private const float FrontInsideOfGuardrail = 0.15f;

    /// <summary>Creates the corners from the bottom of the front over the top to the bottom of the back.</summary>
    /// <param name="distance">The place along the road, which decides about the irregularities.</param>
    /// <param name="distanceToEnd">The distance to the closest end in samples, negative inside of a guardrail.</param>
    /// <param name="corners">Receives the distance from the side of the road as X and the height as Y.</param>
    public static void GetCorners(float distance, int distanceToEnd, Span<Vector2> corners)
    {
        var front = distanceToEnd < 0 ? FrontInsideOfGuardrail : 0.04f + 0.06f * GetNoise(distance / 4f, 0);
        // Both ends start low and narrow and grow out of the landscape.
        var progress = Math.Clamp((distanceToEnd + 1f) / GrowthSamples, 0f, 1f);
        var growth = float.Lerp(0.15f, 1f, progress * progress * (3f - 2f * progress));
        var depth = MaxDepth * growth;

        corners[0] = new Vector2(front, -0.25f);
        corners[1] = new Vector2(front + 0.08f + 0.06f * GetNoise(distance / 4f, 1), SmoothHeight);
        corners[2] = new Vector2(
            front + 0.15f + growth * (0.2f + 0.5f * GetNoise(distance / 1.7f, 2)),
            SmoothHeight + growth * (1.6f + 0.9f * GetNoise(distance / 2.3f, 3)));
        corners[3] = new Vector2(
            front + 0.2f + growth * (1f + 1.1f * GetNoise(distance / 2.6f, 4)),
            SmoothHeight + growth * (3.2f + 2f * GetNoise(distance / 5f, 5)));
        corners[4] = new Vector2(depth, corners[3].Y);
        corners[5] = new Vector2(depth, -BuriedHeight);
    }

    /// <returns>A smooth random value between 0 and 1, always the same for the same place.</returns>
    private static float GetNoise(float place, int channel)
    {
        var cell = MathF.Floor(place);
        var amount = place - cell;

        return float.Lerp(
            Hash((int)cell, channel), Hash((int)cell + 1, channel), amount * amount * (3f - 2f * amount));
    }

    private static float Hash(int cell, int channel)
    {
        var hash = (uint)(cell * 374761393 + channel * 668265263);
        hash = (hash ^ (hash >> 13)) * 1274126177;

        return ((hash ^ (hash >> 16)) & 0xFFFF) / 65535f;
    }
}
