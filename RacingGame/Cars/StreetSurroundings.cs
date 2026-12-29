using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Streets;

namespace RacingGame.Cars;

/// <summary>Knows where cars have lit houses around them, which their paint mirrors.</summary>
internal sealed class StreetSurroundings
{
    // The lights appear over this distance behind the border of the city in meters.
    private const float FadeDistance = 50f;

    private readonly WorldPosition origin;
    private readonly Vector3 minimum = new(float.PositiveInfinity);
    private readonly Vector3 maximum = new(float.NegativeInfinity);

    /// <param name="streets">The city, or null if there is none.</param>
    public StreetSurroundings(StreetNetwork? streets)
    {
        if (streets == null)
        {
            return;
        }

        origin = streets.Origin;

        foreach (var block in streets.Blocks)
        {
            foreach (var corner in block.Style == null ? [] : block.Outline)
            {
                minimum = Vector3.Min(minimum, corner);
                maximum = Vector3.Max(maximum, corner);
            }
        }
    }

    /// <returns>0 far away from the city and 1 inside of it.</returns>
    public float Get(WorldPosition position)
    {
        var offset = position - origin;
        var depth = MathF.Min(
            MathF.Min(offset.X - minimum.X, maximum.X - offset.X),
            MathF.Min(offset.Z - minimum.Z, maximum.Z - offset.Z));

        return Math.Clamp(depth / FadeDistance, 0f, 1f);
    }
}
