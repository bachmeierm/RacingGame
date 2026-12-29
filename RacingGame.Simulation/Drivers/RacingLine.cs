using System.Numerics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Drivers;

/// <summary>
/// The way through all curves of a road with the least bending, and the speed that a car can drive on it. It is
/// computed once, so following it costs next to nothing.
/// </summary>
public sealed class RacingLine : IDrivingLine
{
    // The line is bent on few points first. Otherwise, long curves would need far more iterations.
    private const int CoarsestStride = 32;
    private const int IterationsPerStride = 200;

    // Curves with a larger radius in meters are too fast to drift.
    private const float MaxDriftRadius = 40f;

    private readonly RacingLinePoint[] points;

    /// <param name="road">The road to drive along.</param>
    /// <param name="vehicle">The car that has to follow the line.</param>
    /// <param name="driver">How close to the limit the line is.</param>
    public RacingLine(Road road, VehicleSettings vehicle, DriverSettings driver)
    {
        var offsets = GetOffsets(road.Samples, vehicle.BodyWidth / 2f + driver.EdgeDistance);
        points = CreatePoints(road.Samples, offsets, vehicle.BodyWidth / 2f);

        MarkDrifts(points, float.DegreesToRadians(driver.DriftTurnDegrees));
        SpeedPlan.Apply(points, vehicle, driver.GripUse);
    }

    /// <summary>One point for each sample of the road.</summary>
    public ReadOnlySpan<RacingLinePoint> Points => points;

    /// <summary>
    /// Minimizes the sum of the squared second differences of the positions, which are proportional to the curvature.
    /// </summary>
    /// <returns>The distance of the line to the right of the center for each sample.</returns>
    private static float[] GetOffsets(ReadOnlySpan<RoadSample> samples, float edgeDistance)
    {
        var offsets = new float[samples.Length];

        for (var stride = CoarsestStride; stride > 0; stride /= 2)
        {
            for (var iteration = 0; iteration < IterationsPerStride; iteration++)
            {
                for (var i = stride; i < samples.Length - stride; i += stride)
                {
                    var before = GetBend(samples, offsets, i - stride, stride);
                    var here = GetBend(samples, offsets, i, stride);
                    var after = GetBend(samples, offsets, i + stride, stride);
                    var gradient = Vector3.Dot(before - 2f * here + after, samples[i].Right);
                    var limit = MathF.Max(samples[i].Width / 2f - edgeDistance, 0f);

                    // 6 is the second derivative of the sum with respect to this offset.
                    offsets[i] = Math.Clamp(offsets[i] - gradient / 6f, -limit, limit);
                }
            }

            FillBetween(offsets, stride);
        }

        return offsets;
    }

    /// <returns>The second difference of the positions, zero beyond the ends of the road.</returns>
    private static Vector3 GetBend(ReadOnlySpan<RoadSample> samples, float[] offsets, int index, int stride)
    {
        if (index < stride || index >= samples.Length - stride)
        {
            return Vector3.Zero;
        }

        return GetDifference(samples, offsets, index, index + stride) -
               GetDifference(samples, offsets, index - stride, index);
    }

    private static Vector3 GetDifference(ReadOnlySpan<RoadSample> samples, float[] offsets, int from, int to) =>
        samples[to].Center - samples[from].Center +
        samples[to].Right * offsets[to] - samples[from].Right * offsets[from];

    /// <summary>Halves the distance between the points that have an offset.</summary>
    private static void FillBetween(float[] offsets, int stride)
    {
        var half = stride / 2;

        for (var i = half; half > 0 && i < offsets.Length; i += stride)
        {
            var next = i + half < offsets.Length ? offsets[i + half] : offsets[i - half];
            offsets[i] = (offsets[i - half] + next) / 2f;
        }
    }

    private static RacingLinePoint[] CreatePoints(
        ReadOnlySpan<RoadSample> samples, float[] offsets, float halfCarWidth)
    {
        var result = new RacingLinePoint[samples.Length];
        var last = samples.Length - 1;
        var distance = 0f;

        for (var i = 0; i <= last; i++)
        {
            var before = GetDifference(samples, offsets, Math.Max(i - 1, 0), Math.Max(i, 1));
            var after = GetDifference(samples, offsets, Math.Min(i, last - 1), Math.Min(i + 1, last));
            var beforeLength = before.Length();
            var afterLength = after.Length();
            var limit = MathF.Max(samples[i].Width / 2f - halfCarWidth, 0f);

            result[i] = new RacingLinePoint(
                samples[i].Center + samples[i].Right * offsets[i],
                Vector3.Normalize(before + after),
                samples[i].Right,
                samples[i].Up,
                (after / afterLength - before / beforeLength) * (2f / (beforeLength + afterLength)),
                distance,
                RoomLeft: MathF.Max(limit + offsets[i], 0f),
                RoomRight: MathF.Max(limit - offsets[i], 0f),
                Speed: 0f,
                Drift: 0);
            distance += afterLength;
        }

        return result;
    }

    private static void MarkDrifts(RacingLinePoint[] points, float minTurn)
    {
        for (var start = 0; start < points.Length; start++)
        {
            var direction = GetTightTurn(points[start]);
            var end = start;
            var turn = 0f;

            while (direction != 0 && end < points.Length - 1 && GetTightTurn(points[end]) == direction)
            {
                turn += points[end].Curvature.Length() * (points[end + 1].Distance - points[end].Distance);
                end++;
            }

            if (turn >= minTurn)
            {
                foreach (ref var point in points.AsSpan(start..end))
                {
                    point = point with { Drift = direction };
                }
            }

            start = Math.Max(start, end - 1);
        }
    }

    /// <returns>1 in a tight left curve, -1 in a tight right one, otherwise 0.</returns>
    private static int GetTightTurn(in RacingLinePoint point)
    {
        var turn = Vector3.Cross(point.Forward, point.Curvature).Y;
        return MathF.Abs(turn) < 1f / MaxDriftRadius ? 0 : MathF.Sign(turn);
    }
}
