using System.Numerics;

namespace RacingGame.Simulation.Streets;

/// <summary>The area between streets.</summary>
/// <param name="Outline">
/// The outer edges of the surrounding sidewalks relative to the origin of the network, counterclockwise seen from
/// above.
/// </param>
/// <param name="Point">The index of the <see cref="BlockPoint"/> inside of it, if there is one.</param>
/// <param name="Style">The style of this point. Null for a block that stays empty.</param>
public sealed record StreetBlock(Vector3[] Outline, int? Point = null, BlockStyle? Style = null)
{
    /// <returns>A point inside of the outline, in the middle of its widest part.</returns>
    public Vector3 GetInnerPoint()
    {
        // The center of the outline can be outside of an angled block. A horizontal line through it always has a part
        // inside.
        var middle = Outline.Average(point => point.Z);
        var crossings = new List<float>();

        for (var i = 0; i < Outline.Length; i++)
        {
            var (a, b) = (Outline[i], Outline[(i + 1) % Outline.Length]);

            if (a.Z > middle != b.Z > middle)
            {
                crossings.Add((b.X - a.X) * (middle - a.Z) / (b.Z - a.Z) + a.X);
            }
        }

        crossings.Sort();
        var widest = crossings.Chunk(2).MaxBy(pair => pair[1] - pair[0])!;

        return new Vector3((widest[0] + widest[1]) / 2f, Outline.Average(point => point.Y), middle);
    }

    /// <param name="x">The position relative to the origin of the network.</param>
    /// <param name="z">The position relative to the origin of the network.</param>
    public bool Contains(float x, float z)
    {
        // Counts the edges on one side of the point.
        var isInside = false;

        for (var (i, last) = (0, Outline.Length - 1); i < Outline.Length; last = i++)
        {
            var (a, b) = (Outline[i], Outline[last]);

            if (a.Z > z != b.Z > z && x < (b.X - a.X) * (z - a.Z) / (b.Z - a.Z) + a.X)
            {
                isInside = !isInside;
            }
        }

        return isInside;
    }
}
