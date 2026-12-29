using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Nature;

/// <summary>
/// Knows how far places are away from roads and their barriers. A grid remembers the closest part of a road, because
/// searching all of them for thousands of plants would take too long while editing.
/// </summary>
public sealed class RoadClearance
{
    /// <summary>Larger distances are not measured.</summary>
    public const float MaxDistance = 15f;

    private const int NoSample = -1;
    private const int RowsPerBand = 64;

    private readonly RoadSample[] samples;
    private readonly WorldPosition origin;
    private readonly int columns;
    private readonly int rows;
    private readonly int[] closestSamples;

    /// <param name="road">The road.</param>
    /// <param name="terrain">Only places on this terrain are measured.</param>
    /// <param name="streets">The streets of a city, if there is one.</param>
    public RoadClearance(Road road, HeightField terrain, StreetNetwork? streets = null)
    {
        samples = [.. road.Samples, .. streets?.GetGroundSamples().SelectMany(part => part) ?? []];
        origin = terrain.Origin;
        columns = terrain.Columns;
        rows = terrain.Rows;
        closestSamples = new int[columns * rows];
        Array.Fill(closestSamples, NoSample);

        var distances = new float[closestSamples.Length];
        Array.Fill(distances, float.PositiveInfinity);

        // The editor waits for the result after every change. Bands of rows do not depend on each other.
        Parallel.For(0, (rows + RowsPerBand - 1) / RowsPerBand, band =>
        {
            var firstRow = band * RowsPerBand;
            var lastRow = Math.Min(firstRow + RowsPerBand, rows) - 1;

            for (var i = 0; i < samples.Length; i++)
            {
                Mark(i, distances, firstRow, lastRow);
            }
        });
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

        ref readonly var sample = ref samples[index];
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
    private void Mark(int index, float[] distances, int minRow, int maxRow)
    {
        ref readonly var sample = ref samples[index];
        var reach = MaxDistance + MathF.Max(
            RoadProfile.GetReach(sample, isLeft: true), RoadProfile.GetReach(sample, isLeft: false));
        var center = sample.Center - origin;
        var firstColumn = Math.Max((int)((center.X - reach) / HeightField.Spacing), 0);
        var lastColumn = Math.Min((int)((center.X + reach) / HeightField.Spacing), columns - 1);
        var firstRow = Math.Max((int)((center.Z - reach) / HeightField.Spacing), minRow);
        var lastRow = Math.Min((int)((center.Z + reach) / HeightField.Spacing), maxRow);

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
