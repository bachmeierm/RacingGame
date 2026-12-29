using System.Numerics;
using RacingGame.Simulation.Buildings;

namespace RacingGame;

/// <summary>Chooses colors and shapes, so that neighbors look different.</summary>
internal static class BuildingLook
{
    private static readonly Vector3[] GlowColors =
    [
        new(1f, 0.08f, 0.4f), new(0.05f, 0.65f, 1f), new(0.55f, 0.15f, 1f), new(0.1f, 1f, 0.55f),
        new(1f, 0.45f, 0.08f)
    ];

    /// <returns>
    /// A number that differs between neighbors in a row, whether divided by 3, 4 or 5. See RowPlanner.
    /// </returns>
    public static uint GetNumber(in Building building) => building.Seed / 7;

    /// <returns>One of three to five colors, a little darker or brighter.</returns>
    public static Vector3 Pick(Vector3[] colors, in Building building) =>
        colors[GetNumber(building) % (uint)colors.Length] * (0.85f + building.Seed % 31 / 100f);

    /// <returns>The color of a luminous tube.</returns>
    public static Vector3 GetGlow(in Building building) => GlowColors[building.Seed / 3 % GlowColors.Length];
}
