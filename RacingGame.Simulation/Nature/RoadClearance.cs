using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;

namespace RacingGame.Simulation.Nature;

/// <summary>
/// Knows how far places are away from a road and its barriers. A grid remembers the closest part of the road, because
/// searching all of them for thousands of plants would take too long while editing.
/// </summary>
public sealed class RoadClearance
{
    /// <summary>Larger distances are not measured.</summary>
    public const float MaxDistance = 15f;

    private const int NoSample = -1;

    private readonly Road road;
    private readonly WorldPosition origin;
    private readonly int columns;
    private readonly int rows;
    private readonly int[] closestSamples;

    /// <param name="road">The road.</param>
    /// <param name="terrain">Only places on this terrain are measured.</param>
    public RoadClearance(Road road, HeightField terrain)
    {
        this.road = road;
        origin = terrain.Origin;
        columns = terrain.Columns;
        rows = terrain.Rows;
        closestSamples = new int[columns * rows];
        Array.Fill(closestSamples, NoSample);

        var distances = new float[closestSamples.Length];
        Array.Fill(distances, float.PositiveInfinity);

        for (var i = 0; i < road.Samples.Length; i++)
        {
            Mark(i, distances);
        }
    }

    /// <summary>Measures the distance to the part of the road that leaves the least room.</summary>
    /// <returns>The distance to the outer edge of the barriers in meters, infinite far away from the road.</returns>
    public float Get(double x, double z)
    {
        var column = (int)Math.Round((x - origin.X) / HeightField.Spacing);
        var row = (int)Math.Round((z - origin.Z) / HeightField.Spacing);

        if (column < 0 || row < 0 || column >= columns || row >= rows)
        {
            return float.PositiveInfinity;
        }

        var index = closestSamples[row * columns + column];

        if (index == NoSample)
        {
            return float.PositiveInfinity;
        }

        ref readonly var sample = ref road.Samples[index];
        return GetClearance(sample, new Vector2((float)(x - sample.Center.X), (float)(z - sample.Center.Z)));
    }

    /// <param name="sample">A part of the road.</param>
    /// <param name="offset">The horizontal position relative to its center.</param>
    private static float GetClearance(in RoadSample sample, Vector2 offset)
    {
        var isLeft = Vector2.Dot(offset, new Vector2(sample.Right.X, sample.Right.Z)) < 0f;
        return offset.Length() - RoadProfile.GetReach(sample, isLeft);
    }

    /// <summary>Remembers a sample at all grid points around it where no other one leaves less room.</summary>
    private void Mark(int index, float[] distances)
    {
        ref readonly var sample = ref road.Samples[index];
        var reach = MaxDistance + MathF.Max(
            RoadProfile.GetReach(sample, isLeft: true), RoadProfile.GetReach(sample, isLeft: false));
        var center = sample.Center - origin;
        var firstColumn = Math.Max((int)((center.X - reach) / HeightField.Spacing), 0);
        var lastColumn = Math.Min((int)((center.X + reach) / HeightField.Spacing), columns - 1);
        var firstRow = Math.Max((int)((center.Z - reach) / HeightField.Spacing), 0);
        var lastRow = Math.Min((int)((center.Z + reach) / HeightField.Spacing), rows - 1);

        for (var row = firstRow; row <= lastRow; row++)
        {
            for (var column = firstColumn; column <= lastColumn; column++)
            {
                var offset = new Vector2(column, row) * HeightField.Spacing - new Vector2(center.X, center.Z);
                var distance = GetClearance(sample, offset);
                ref var closest = ref distances[row * columns + column];

                if (distance < closest && distance <= MaxDistance)
                {
                    closest = distance;
                    closestSamples[row * columns + column] = index;
                }
            }
        }
    }
}
