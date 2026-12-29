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

    /// <returns>A copy of the terrain just below the roads, which blends into its old shape beside them.</returns>
    public static HeightField Fit(HeightField terrain, Road road, StreetNetwork? streets = null)
    {
        var influences = new Influence[terrain.Columns * terrain.Rows];
        Array.Fill(influences, new Influence { ClosestDistance = float.PositiveInfinity });

        AddInfluences(terrain, road.Samples, influences);

        if (streets != null)
        {
            foreach (var samples in streets.GetGroundSamples())
            {
                AddInfluences(terrain, samples, influences);
            }
        }

        var heights = terrain.Heights.ToArray();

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

        return new HeightField(terrain.Origin.X, terrain.Origin.Z, terrain.Columns, terrain.Rows, heights);
    }

    private static void AddInfluences(
        HeightField terrain,
        ReadOnlySpan<RoadSample> samples,
        Span<Influence> influences)
    {
        for (var i = 0; i < samples.Length; i++)
        {
            // The flat part continues beyond both ends of the road, like it does at the sides.
            var flatBehind = i == 0 ? FlatMargin : Road.SampleDistance;
            var flatAhead = i == samples.Length - 1 ? FlatMargin : Road.SampleDistance;
            AddInfluence(terrain, samples[i], flatBehind, flatAhead, influences);
        }
    }

    private static void AddInfluence(
        HeightField terrain,
        in RoadSample sample,
        float flatBehind,
        float flatAhead,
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
        var firstRow = Math.Max(0, (int)MathF.Ceiling((center.Z - reach) / HeightField.Spacing));
        var lastRow = Math.Min(terrain.Rows - 1, (int)MathF.Floor((center.Z + reach) / HeightField.Spacing));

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
                var slopeWidth = sample.GetSide(isLeft: across < 0f).SlopeWidth;

                influences[row * terrain.Columns + column].Add(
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
            var weight = strength / Math.Pow(distance, 4);

            WeightedHeight += height * weight;
            TotalWeight += weight;
            Strength = MathF.Max(Strength, strength);
        }
    }
}
