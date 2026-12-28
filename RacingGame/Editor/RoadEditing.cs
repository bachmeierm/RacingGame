using System.Numerics;
using RacingGame.Simulation.Roads;

namespace RacingGame.Editor;

/// <summary>Changes to the control points of a road. They return new points and leave the old ones alone.</summary>
internal static class RoadEditing
{
    // Long enough for a gentle start of the next part.
    private const float ExtensionLength = 40f;

    public static RoadPoint[] Change(
        RoadPoint[] points,
        PointSelection selection,
        Func<RoadPoint, RoadPoint> change)
    {
        var result = points.ToArray();

        for (var i = selection.First; i <= selection.Last; i++)
        {
            result[i] = change(result[i]);
        }

        return result;
    }

    public static RoadPoint[] Move(RoadPoint[] points, PointSelection selection, Vector3 offset) =>
        Change(points, selection, point => point with
        {
            X = point.X + offset.X,
            Y = point.Y + offset.Y,
            Z = point.Z + offset.Z
        });

    /// <summary>Adds a point in the middle of the curve behind another one or extends the road at its end.</summary>
    /// <param name="points">The points of the road.</param>
    /// <param name="road">The road that these points form.</param>
    /// <param name="index">The point before the new one.</param>
    public static RoadPoint[] InsertAfter(RoadPoint[] points, Road road, int index)
    {
        var point = points[index];
        var start = FindSample(road, points, index);

        // The banking is not copied to the end, because the road continues straight.
        if (index == points.Length - 1)
        {
            var end = road.Samples[start];
            var position = end.Center + end.Forward * ExtensionLength;
            var added = point with { X = position.X, Y = position.Y, Z = position.Z, BankDegrees = 0f };

            return [.. points, added];
        }

        var next = points[index + 1];
        var middle = road.Samples[(start + FindSample(road, points, index + 1)) / 2];

        return
        [
            .. points[..(index + 1)],
            point with
            {
                X = middle.Center.X,
                Y = middle.Center.Y,
                Z = middle.Center.Z,
                Width = middle.Width,
                BankDegrees = (point.BankDegrees + next.BankDegrees) / 2f,
                Left = middle.LeftSide,
                Right = middle.RightSide
            },
            .. points[(index + 1)..]
        ];
    }

    /// <summary>Removes points, but keeps the two that every road needs.</summary>
    public static RoadPoint[] Remove(RoadPoint[] points, PointSelection selection) =>
        points.Length - selection.Count < 2
            ? points
            : [.. points[..selection.First], .. points[(selection.Last + 1)..]];

    /// <returns>The index of the sample at a control point.</returns>
    public static int FindSample(Road road, RoadPoint[] points, int index)
    {
        var sample = 0;

        // Visits the points in order, because the road may come close to a point several times.
        for (var i = 1; i <= index; i++)
        {
            var position = points[i].GetPosition();

            while (sample < road.Samples.Length - 1 && (road.Samples[sample].Center - position).Length() > 0.01f)
            {
                sample++;
            }
        }

        return sample;
    }

    /// <returns>The index of the sample that is closest to a position.</returns>
    public static int FindClosestSample(Road road, Simulation.WorldPosition position)
    {
        var closest = 0;
        var closestDistance = float.PositiveInfinity;

        for (var i = 0; i < road.Samples.Length; i++)
        {
            var distance = (road.Samples[i].Center - position).LengthSquared();

            if (distance < closestDistance)
            {
                closest = i;
                closestDistance = distance;
            }
        }

        return closest;
    }
}
