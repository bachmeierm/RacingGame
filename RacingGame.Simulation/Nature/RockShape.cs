using System.Numerics;

namespace RacingGame.Simulation.Nature;

/// <summary>
/// The irregular shapes of the rocks. Collision and rendering use the same corners with the indices of
/// <see cref="Icosphere"/>.
/// </summary>
public static class RockShape
{
    private const float MinRadius = 0.78f;
    private const float MaxRadius = 1.18f;

    // Rocks are flatter than wide and lie partly in the ground.
    private const float Flatness = 0.75f;
    private const float CenterHeight = 0.2f;

    /// <summary>Creates the corners of a rock with a radius of about 1 m, relative to the ground below it.</summary>
    /// <param name="variant">Rocks with different numbers look different.</param>
    public static Vector3[] CreateCorners(int variant)
    {
        var random = new Random(variant);
        var result = Icosphere.Corners.ToArray();

        foreach (ref var corner in result.AsSpan())
        {
            var radius = float.Lerp(MinRadius, MaxRadius, random.NextSingle());
            corner = corner * new Vector3(radius, radius * Flatness, radius) + Vector3.UnitY * CenterHeight;
        }

        return result;
    }
}
