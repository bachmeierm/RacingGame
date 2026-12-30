using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Roads;

/// <summary>Cuts roads into the landscape.</summary>
public static class TerrainFitting
{
    // Hides the terrain below the surface of the road. The slanted sides of the road cover the step.
    private const float Clearance = 0.12f;

    // Longer than the diagonal of a cell, so that no triangle below the road has a corner outside of the flat part.
    private const float FlatMargin = 1.5f * HeightField.Spacing;

    /// <summary>Between two cross-sections that are further apart, the terrain could rise above the road.</summary>
    public const float MaxSampleDistance = FlatMargin;

    private const int RowsPerBand = 64;

    /// <returns>A copy of the terrain just below the roads, which blends into its old shape beside them.</returns>
    public static HeightField Fit(HeightField terrain, Road road, StreetNetwork? streets = null)
    {
        RoadSample[][] parts = [road.Samples.ToArray(), .. streets?.GetGroundSamples() ?? []];
        var heights = terrain.Heights.ToArray();

        // The editor waits for the result after every change. Bands of rows do not depend on each other.
        Parallel.For(0, (terrain.Rows + RowsPerBand - 1) / RowsPerBand, band =>
        {
            var firstRow = band * RowsPerBand;
            var rowCount = Math.Min(RowsPerBand, terrain.Rows - firstRow);
            FitRows(terrain, parts, firstRow, heights.AsSpan(firstRow * terrain.Columns, rowCount * terrain.Columns));
        });

        return new HeightField(
            terrain.Origin.X,
            terrain.Origin.Z,
            terrain.Columns,
            terrain.Rows,
            heights,
            streets == null ? null : BlockGround.Create(terrain, streets));
    }

    /// <param name="terrain">The terrain without roads.</param>
    /// <param name="parts">The cross-sections of all roads.</param>
    /// <param name="firstRow">The first row to change.</param>
    /// <param name="heights">The heights from this row on.</param>
    private static void FitRows(HeightField terrain, RoadSample[][] parts, int firstRow, Span<float> heights)
    {
        var influences = new Influence[heights.Length];
        Array.Fill(influences, new Influence { ClosestDistance = float.PositiveInfinity });

        foreach (var samples in parts)
        {
            AddInfluences(terrain, samples, firstRow, influences);
        }

        for (var i = 0; i < heights.Length; i++)
        {
            ref readonly var influence = ref influences[i];

            if (influence.ClosestDistance <= 0f)
            {
                heights[i] = influence.ClosestHeight;
            }
            else if (influence.TotalWeight > 0f)
            {
                var roadHeight = (float)(influence.WeightedHeight / influence.TotalWeight);
                heights[i] = float.Lerp(heights[i], roadHeight, influence.Strength);
            }
        }
    }

    private static void AddInfluences(
        HeightField terrain,
        ReadOnlySpan<RoadSample> samples,
        int firstRow,
        Span<Influence> influences)
    {
        for (var i = 0; i < samples.Length; i++)
        {
            if (samples[i].Structure == RoadStructure.Bridge)
            {
                continue;
            }

            // The flat part continues beyond both ends of the road, like it does at the sides.
            var flatBehind = i == 0 ? FlatMargin : GetDistance(samples[i - 1], samples[i]);
            var flatAhead = i == samples.Length - 1 ? FlatMargin : GetDistance(samples[i], samples[i + 1]);
            AddInfluence(terrain, samples[i], flatBehind, flatAhead, firstRow, influences);
        }
    }

    private static float GetDistance(in RoadSample first, in RoadSample second) =>
        MathF.Max(second.Distance - first.Distance, Road.SampleDistance);

    private static void AddInfluence(
        HeightField terrain,
        in RoadSample sample,
        float flatBehind,
        float flatAhead,
        int bandRow,
        Span<Influence> influences)
    {
        var center = sample.Center - terrain.Origin;
        var flatLeft = RoadProfile.GetSurfaceEdge(sample, isLeft: true) + FlatMargin;
        var flatRight = RoadProfile.GetSurfaceEdge(sample, isLeft: false) + FlatMargin;
        var reach = MathF.Max(flatLeft + sample.LeftSide.SlopeWidth, flatRight + sample.RightSide.SlopeWidth);

        var forward = Vector2.Normalize(new Vector2(sample.Forward.X, sample.Forward.Z));
        var right = new Vector2(-forward.Y, forward.X);
        var up = sample.Up;
        var forwardSlope = -(up.X * forward.X + up.Z * forward.Y) / up.Y;
        var rightSlope = -(up.X * right.X + up.Z * right.Y) / up.Y;

        var firstColumn = Math.Max(0, (int)MathF.Ceiling((center.X - reach) / HeightField.Spacing));
        var lastColumn = Math.Min(terrain.Columns - 1, (int)MathF.Floor((center.X + reach) / HeightField.Spacing));
        var firstRow = Math.Max(bandRow, (int)MathF.Ceiling((center.Z - reach) / HeightField.Spacing));
        var lastRow = Math.Min(
            bandRow + influences.Length / terrain.Columns - 1,
            (int)MathF.Floor((center.Z + reach) / HeightField.Spacing));

        for (var row = firstRow; row <= lastRow; row++)
        {
            for (var column = firstColumn; column <= lastColumn; column++)
            {
                var offset = new Vector2(column, row) * HeightField.Spacing - new Vector2(center.X, center.Z);
                var along = Vector2.Dot(offset, forward);
                var across = Vector2.Dot(offset, right);

                // The banking ends with the flat part, otherwise it would grow into a hill on wide slopes.
                var flatAcross = Math.Clamp(across, -flatLeft, flatRight);
                var flatAlong = Math.Clamp(along, -flatBehind, flatAhead);
                var height = center.Y - Clearance + flatAcross * rightSlope + flatAlong * forwardSlope;

                var outside = new Vector2(along, across - flatAcross).Length();
                var isOnRoad = across == flatAcross && along == flatAlong;

                // The walls of a tunnel hold back the ground.
                var slopeWidth = sample.Structure == RoadStructure.Tunnel
                    ? Road.MinSlopeWidth
                    : sample.GetSide(isLeft: across < 0f).SlopeWidth;

                influences[(row - bandRow) * terrain.Columns + column].Add(
                    height, isOnRoad ? MathF.Abs(along) - FlatMargin : outside, slopeWidth);
            }
        }
    }

    /// <summary>What all cross-sections of the road want a grid point to be.</summary>
    private struct Influence
    {
        /// <summary>Not positive below the road, where the closest cross-section decides alone.</summary>
        public float ClosestDistance;
        public float ClosestHeight;

        // Beside the road, all cross-sections in reach share the decision. That avoids steps between two bends.
        public double WeightedHeight;
        public double TotalWeight;
        public float Strength;

        public void Add(float height, float distance, float slopeWidth)
        {
            if (distance < ClosestDistance)
            {
                ClosestDistance = distance;
                ClosestHeight = height;
            }

            if (distance <= 0f || distance >= slopeWidth)
            {
                return;
            }

            var progress = 1f - distance / slopeWidth;
            var strength = progress * progress * (3f - 2f * progress);

            // Falls so quickly that the closest cross-sections dominate.
            var square = (double)distance * distance;
            var weight = strength / (square * square);

            WeightedHeight += height * weight;
            TotalWeight += weight;
            Strength = MathF.Max(Strength, strength);
        }
    }
}
