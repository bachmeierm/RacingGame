using System.Numerics;
using RacingGame.Simulation.Buildings;

namespace RacingGame;

/// <summary>A sign that shines at night. Positions belong to the building, whose front is +Z.</summary>
/// <param name="Center">The center of the sign.</param>
/// <param name="HalfSize">Half of the edge lengths.</param>
/// <param name="Color">The color of the light.</param>
internal readonly record struct BuildingSign(Vector3 Center, Vector3 HalfSize, Vector3 Color)
{
    /// <summary>The most signs at one building.</summary>
    public const int MaxCount = 2;

    // Above the shops.
    private const float BannerHeight = 4.4f;
    private const float MinBladeHeight = 6.2f;

    // Buildings along the main streets are higher and have more signs.
    private const float MinTowerHeight = 14f;

    private static readonly Vector3[] Colors =
    [
        new(1f, 0.05f, 0.35f), new(0.05f, 0.7f, 1f), new(1f, 0.12f, 0.05f), new(0.55f, 0.12f, 1f),
        new(0.1f, 1f, 0.45f), new(1f, 0.5f, 0.08f)
    ];

    /// <param name="building">The building.</param>
    /// <param name="signs">Receives up to <see cref="MaxCount"/> signs.</param>
    /// <returns>The number of signs.</returns>
    public static int Create(in Building building, Span<BuildingSign> signs)
    {
        var count = 0;
        var seed = building.Seed / 3;

        if (building.Kind == BuildingKind.Tower && building.Height > MinTowerHeight)
        {
            if (seed % 4 != 0)
            {
                // Sticks out like a blade, so that it can be read from the street.
                var halfHeight = MathF.Min(2.2f + seed % 5, (building.Height - MinBladeHeight) / 2f - 1f);
                var side = seed % 2 == 0 ? -1f : 1f;
                signs[count++] = new BuildingSign(
                    new Vector3(
                        side * (building.HalfWidth - 1.5f), MinBladeHeight + halfHeight, building.HalfDepth + 0.95f),
                    new Vector3(0.14f, halfHeight, 0.8f),
                    Colors[seed / 5 % Colors.Length]);
            }

            // Every passage has a sign, so that it can be found.
            if (seed % 3 != 0 || building.Clearance > 0f)
            {
                signs[count++] = new BuildingSign(
                    new Vector3(
                        0f, MathF.Max(BannerHeight, building.Clearance + 0.8f), building.HalfDepth + 0.12f),
                    new Vector3(building.HalfWidth * (0.3f + seed % 7 * 0.06f), 0.5f, 0.12f),
                    Colors[seed / 11 % Colors.Length]);
            }
        }
        else if (building is { Kind: BuildingKind.Hotel, Clearance: 0f })
        {
            // On the roof, to be seen from far away.
            signs[count++] = new BuildingSign(
                new Vector3(0f, building.Height + 2.1f, building.HalfDepth - 0.6f),
                new Vector3(MathF.Min(building.HalfWidth * 0.6f, 9f), 1.1f, 0.12f),
                Colors[seed / 5 % Colors.Length]);
        }

        return count;
    }
}
