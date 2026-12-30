using System.Numerics;

namespace RacingGame.Simulation.Roads;

/// <summary>A road along a smooth curve through control points.</summary>
/// <remarks>
/// The curve is a centripetal Catmull-Rom spline. It passes through every point without loops, and moving a point only
/// changes the road nearby. Width and banking blend between the points without overshooting.
/// </remarks>
public sealed class Road
{
    /// <summary>The largest distance between two samples in meters.</summary>
    public const float SampleDistance = 1f;

    private const float MinPointDistance = 2f;
    public const float MinWidth = 3f;
    public const float MaxWidth = 40f;
    public const float MaxBankDegrees = 45f;
    public const float MinSlopeWidth = 1f;
    public const float MaxSlopeWidth = 100f;
    public const float MaxShoulderWidth = 15f;

    // As a share of the distance along the curve.
    private const float MaxClimb = 0.5f;

    private readonly RoadSample[] samples;

    /// <param name="points">The points from the start to the end.</param>
    /// <exception cref="ArgumentException">No valid road passes through the points.</exception>
    public Road(ReadOnlySpan<RoadPoint> points)
    {
        CheckPoints(points);

        var result = new List<RoadSample>();

        for (var i = 0; i < points.Length - 1; i++)
        {
            AddSegment(points, i, result);
        }

        samples = [.. result];
    }

    /// <summary>
    /// The cross-sections from the start to the end. There is one at every control point, so barriers start and end
    /// exactly there.
    /// </summary>
    public ReadOnlySpan<RoadSample> Samples => samples;

    /// <summary>The length of the center line in meters.</summary>
    public float Length => samples[^1].Distance;

    /// <param name="distance">The distance from the start along the center line in meters.</param>
    /// <returns>Nearly the cross-section at this place.</returns>
    public ref readonly RoadSample GetSampleAt(float distance) =>
        ref samples[(int)(Math.Clamp(distance / Length, 0f, 1f) * (samples.Length - 1))];

    /// <returns>The index of the sample that is closest to a position. Checks all of them.</returns>
    public int FindClosestSample(WorldPosition position)
    {
        var closest = 0;
        var closestDistance = float.PositiveInfinity;

        for (var i = 0; i < samples.Length; i++)
        {
            var distance = (samples[i].Center - position).LengthSquared();

            if (distance < closestDistance)
            {
                closest = i;
                closestDistance = distance;
            }
        }

        return closest;
    }

    private static void CheckPoints(ReadOnlySpan<RoadPoint> points)
    {
        if (points.Length < 2)
        {
            throw new ArgumentException("A road needs at least two points.");
        }

        for (var i = 0; i < points.Length; i++)
        {
            var point = points[i];

            // Written so that NaN is rejected too.
            if (!(point.Width >= MinWidth && point.Width <= MaxWidth))
            {
                throw new ArgumentException($"The width of point {i} must be between {MinWidth} and {MaxWidth} m.");
            }

            if (!IsSlopeWidthValid(point.Left) || !IsSlopeWidthValid(point.Right))
            {
                throw new ArgumentException(
                    $"The slope widths of point {i} must be between {MinSlopeWidth} and {MaxSlopeWidth} m.");
            }

            if (!IsShoulderWidthValid(point.Left) || !IsShoulderWidthValid(point.Right))
            {
                throw new ArgumentException(
                    $"The shoulder widths of point {i} must be between 0 and {MaxShoulderWidth} m.");
            }

            if (!(MathF.Abs(point.BankDegrees) <= MaxBankDegrees))
            {
                throw new ArgumentException($"The banking of point {i} must not exceed {MaxBankDegrees} degrees.");
            }

            if (i > 0 && !((point.GetPosition() - points[i - 1].GetPosition()).Length() >= MinPointDistance))
            {
                throw new ArgumentException($"Points {i - 1} and {i} must be at least {MinPointDistance} m apart.");
            }
        }
    }

    private static bool IsSlopeWidthValid(in RoadSide side) =>
        side.SlopeWidth >= MinSlopeWidth && side.SlopeWidth <= MaxSlopeWidth;

    private static bool IsShoulderWidthValid(in RoadSide side) =>
        side.ShoulderWidth >= 0f && side.ShoulderWidth <= MaxShoulderWidth;

    private static void AddSegment(ReadOnlySpan<RoadPoint> points, int index, List<RoadSample> result)
    {
        var start = points[index];
        var end = points[index + 1];
        var isLast = index == points.Length - 2;
        var curve = Curve.Create(points, index);

        // The curve does not advance evenly, so the samples are placed with the help of a table of distances.
        Span<float> distances = stackalloc float[257];
        var last = distances.Length - 1;
        distances[0] = 0f;

        for (var i = 1; i <= last; i++)
        {
            var step = curve.GetPosition((float)i / last) - curve.GetPosition((float)(i - 1) / last);
            distances[i] = distances[i - 1] + step.Length();
        }

        var length = distances[last];
        var startDistance = result.Count == 0
            ? 0f
            : result[^1].Distance + (start.GetPosition() - result[^1].Center).Length();
        var count = (int)MathF.Ceiling(length / SampleDistance);
        var entry = 0;

        for (var i = 0; i < count + (isLast ? 1 : 0); i++)
        {
            var distance = length * i / count;

            while (entry < last - 1 && distances[entry + 1] < distance)
            {
                entry++;
            }

            var within = (distance - distances[entry]) / (distances[entry + 1] - distances[entry]);
            var progress = Math.Clamp((entry + within) / last, 0f, 1f);
            var blend = progress * progress * (3f - 2f * progress);

            var sample = CreateSample(
                start.GetPosition() + curve.GetPosition(progress),
                curve.GetDirection(progress),
                float.Lerp(start.BankDegrees, end.BankDegrees, blend) * MathF.PI / 180f,
                index) with
            {
                Width = float.Lerp(start.Width, end.Width, blend),
                Distance = startDistance + distance,
                LeftSide = RoadSide.Blend(start.Left, end.Left, blend),
                RightSide = RoadSide.Blend(start.Right, end.Right, blend),
                Structure = start.Structure
            };

            if (result.Count > 0)
            {
                CheckCurve(result[^1], sample, index);
            }

            result.Add(sample);
        }
    }

    private static RoadSample CreateSample(WorldPosition center, Vector3 forward, float bank, int segment)
    {
        if (MathF.Abs(forward.Y) > MaxClimb)
        {
            throw new ArgumentException($"The road after point {segment} is too steep.");
        }

        var level = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));

        return new RoadSample
        {
            Center = center,
            Forward = forward,
            Right = Vector3.Transform(level, Quaternion.CreateFromAxisAngle(forward, bank))
        };
    }

    /// <summary>In a curve that is too tight for its width, the inner edge would run backwards.</summary>
    private static void CheckCurve(in RoadSample previous, in RoadSample current, int segment)
    {
        var center = current.Center - previous.Center;
        var left = center - RoadProfile.GetReach(current, isLeft: true) * current.Right +
                   RoadProfile.GetReach(previous, isLeft: true) * previous.Right;
        var right = center + RoadProfile.GetReach(current, isLeft: false) * current.Right -
                    RoadProfile.GetReach(previous, isLeft: false) * previous.Right;

        if (Vector3.Dot(left, previous.Forward) <= 0f || Vector3.Dot(right, previous.Forward) <= 0f)
        {
            throw new ArgumentException($"The curve after point {segment} is too tight for the road and its barriers.");
        }
    }

    /// <summary>The curve between two points, relative to the first one.</summary>
    /// <param name="End">The second point.</param>
    /// <param name="StartTangent">The derivative at the first point.</param>
    /// <param name="EndTangent">The derivative at the second point.</param>
    private readonly record struct Curve(Vector3 End, Vector3 StartTangent, Vector3 EndTangent)
    {
        public static Curve Create(ReadOnlySpan<RoadPoint> points, int index)
        {
            var origin = points[index].GetPosition();
            var end = points[index + 1].GetPosition() - origin;

            // The road continues straight beyond its first and last point.
            var before = index > 0 ? points[index - 1].GetPosition() - origin : -end;
            var after = index + 2 < points.Length ? points[index + 2].GetPosition() - origin : 2f * end;

            // The square root makes the spline centripetal.
            var timeBefore = MathF.Sqrt(before.Length());
            var time = MathF.Sqrt(end.Length());
            var timeAfter = MathF.Sqrt((after - end).Length());

            var startTangent = -before / timeBefore - (end - before) / (timeBefore + time) + end / time;
            var endTangent = end / time - after / (time + timeAfter) + (after - end) / timeAfter;

            return new Curve(end, startTangent * time, endTangent * time);
        }

        /// <param name="progress">From 0 at the first point to 1 at the second.</param>
        public Vector3 GetPosition(float progress)
        {
            var squared = progress * progress;
            var cubed = squared * progress;

            return StartTangent * (cubed - 2f * squared + progress) +
                   End * (3f * squared - 2f * cubed) +
                   EndTangent * (cubed - squared);
        }

        /// <param name="progress">From 0 at the first point to 1 at the second.</param>
        public Vector3 GetDirection(float progress)
        {
            var squared = progress * progress;

            return Vector3.Normalize(
                StartTangent * (3f * squared - 4f * progress + 1f) +
                End * (6f * (progress - squared)) +
                EndTangent * (3f * squared - 2f * progress));
        }
    }
}
