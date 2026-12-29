using System.Numerics;

namespace RacingGame.Simulation.Streets;

/// <summary>Decides how far the area of a junction reaches into its streets, so that its corners are round.</summary>
internal sealed class JunctionLayout
{
    /// <summary>The curb of every corner is at least this round, in meters.</summary>
    public const float MinCurbRadius = 6f;

    // The sidewalk lies inside of the curve of the curb, where some radius must be left for its outer edge.
    private const float MinInnerRadius = 2f;
    private const int StepsPerCorner = 6;

    // Seen from the center, two neighboring streets need this angle in radians between them.
    private const float MinAngle = 0.5f;

    // With a larger angle between both streets, there is no corner that must be cut off.
    private const float StraightAngle = 2.6f;

    // Leaves room between the end of a street and the center.
    private const float MinLength = 4f;

    private readonly Corner[] corners;

    private JunctionLayout(int junction, ArmLayout[] arms)
    {
        Arms = arms;
        corners = new Corner[arms.Length];

        if (arms.Length < 2)
        {
            return;
        }

        for (var i = 0; i < arms.Length; i++)
        {
            var next = (i + 1) % arms.Length;
            corners[i] = CreateCorner(arms[i], arms[next]);

            if (corners[i].Angle < MinAngle)
            {
                throw new ArgumentException($"The streets at junction {junction} are too close to each other.");
            }

            arms[i] = arms[i] with { Length = MathF.Max(arms[i].Length, corners[i].FromLength) };
            arms[next] = arms[next] with { Length = MathF.Max(arms[next].Length, corners[i].ToLength) };
        }
    }

    /// <summary>The streets counterclockwise, seen from above.</summary>
    public ArmLayout[] Arms { get; }

    public static JunctionLayout[] CreateAll(StreetPlan plan)
    {
        var arms = plan.Junctions.Select(_ => new List<ArmLayout>()).ToArray();

        for (var i = 0; i < plan.Streets.Length; i++)
        {
            var street = plan.Streets[i];
            var (start, end) = (plan.Junctions[street.Start], plan.Junctions[street.End]);
            arms[street.Start].Add(CreateArm(
                new StreetArm(i, IsStart: true), start, street.Points.Length > 0 ? street.Points[0] : end, street));
            arms[street.End].Add(CreateArm(
                new StreetArm(i, IsStart: false), end, street.Points.Length > 0 ? street.Points[^1] : start, street));
        }

        // At a dead end, the street keeps its full length.
        return
        [
            .. arms.Select((list, index) => new JunctionLayout(
                index,
                [
                    .. list
                        .Select(arm => arm with { Length = list.Count < 2 ? 0f : MinLength })
                        .OrderBy(arm => MathF.Atan2(-arm.Direction.Z, arm.Direction.X))
                ]))
        ];
    }

    public ArmLayout GetArm(StreetArm arm) => Array.Find(Arms, candidate => candidate.Arm == arm);

    /// <summary>Connects the edges of two neighboring streets.</summary>
    /// <param name="index">The index of the first street in <see cref="Arms"/>.</param>
    /// <param name="from">The left edge of the first street, seen from the junction.</param>
    /// <param name="to">The right edge of the second one.</param>
    public CurbPoint[] CreateCorner(int index, in CurbPoint from, in CurbPoint to)
    {
        var (first, second) = (Arms[index], Arms[(index + 1) % Arms.Length]);
        var corner = corners[index];
        var result = new List<CurbPoint> { from };

        // Straight on to the round part, if another corner made the junction longer than this one needs.
        var start = from.Position - first.Direction * (first.Length - corner.FromLength);
        var end = to.Position - second.Direction * (second.Length - corner.ToLength);

        for (var i = 0; i <= StepsPerCorner; i++)
        {
            var share = i / (float)StepsPerCorner;
            var point = new CurbPoint(
                GetCurvePoint(start, first.Direction, end, second.Direction, share),
                Outwards: default,
                float.Lerp(from.SidewalkWidth, to.SidewalkWidth, share * share * (3f - 2f * share)));

            // The first and the last point may already be there.
            var isNearFrom = Vector3.Distance(point.Position, from.Position) < 0.05f;
            var isNearTo = Vector3.Distance(point.Position, to.Position) < 0.05f;

            if (!isNearFrom && !isNearTo)
            {
                result.Add(point);
            }
        }

        result.Add(to);

        for (var i = 1; i < result.Count - 1; i++)
        {
            var along = result[i + 1].Position - result[i - 1].Position;
            result[i] = result[i] with
            {
                Outwards = Vector3.Normalize(Vector3.Cross(along with { Y = 0f }, Vector3.UnitY))
            };
        }

        return [.. result];
    }

    /// <returns>A point on a curve that starts and ends in the direction of the streets.</returns>
    private static Vector3 GetCurvePoint(
        Vector3 start,
        Vector3 startDirection,
        Vector3 end,
        Vector3 endDirection,
        float share)
    {
        // With these handles, a Bezier curve is nearly a circle.
        var cosine = Vector3.Dot(startDirection, endDirection);
        var turn = MathF.PI - MathF.Acos(Math.Clamp(cosine, -1f, 1f));
        var chord = Vector3.Distance(start, end);
        var handle = turn < 0.01f
            ? chord / 3f
            : 4f / 3f * MathF.Tan(turn / 4f) * chord / (2f * MathF.Sin(turn / 2f));
        var (b, c) = (start - startDirection * handle, end - endDirection * handle);
        var rest = 1f - share;

        return start * (rest * rest * rest) + b * (3f * rest * rest * share) +
               c * (3f * rest * share * share) + end * (share * share * share);
    }

    private static ArmLayout CreateArm(StreetArm arm, StreetPoint from, StreetPoint to, StreetLine street)
    {
        var direction = new Vector3((float)(to.X - from.X), 0f, (float)(to.Z - from.Z));

        if (!(direction.Length() > 1f))
        {
            throw new ArgumentException($"Street {arm.Street} has two points at nearly the same place.");
        }

        return new ArmLayout(
            arm, Vector3.Normalize(direction), street.Width / 2f, street.SidewalkWidth, Length: 0f);
    }

    /// <returns>The corner between a street and the next one counterclockwise.</returns>
    private static Corner CreateCorner(in ArmLayout from, in ArmLayout to)
    {
        var sine = from.Direction.Z * to.Direction.X - from.Direction.X * to.Direction.Z;
        var cosine = Vector3.Dot(from.Direction, to.Direction);
        var angle = MathF.Atan2(sine, cosine);
        angle = angle <= 0f ? angle + MathF.Tau : angle;

        if (angle > StraightAngle)
        {
            return new Corner(angle, MinLength, MinLength);
        }

        // The edges of both streets meet at these distances, and the round part begins further outside.
        var radius = MathF.Max(MathF.Max(from.SidewalkWidth, to.SidewalkWidth) + MinInnerRadius, MinCurbRadius);
        var round = radius / MathF.Tan(angle / 2f);

        return new Corner(
            angle,
            MathF.Max((to.HalfWidth + from.HalfWidth * cosine) / sine + round, MinLength),
            MathF.Max((from.HalfWidth + to.HalfWidth * cosine) / sine + round, MinLength));
    }

    /// <param name="Arm">The street and its end.</param>
    /// <param name="Direction">The level direction away from the junction.</param>
    /// <param name="HalfWidth">Half of the width of the lanes.</param>
    /// <param name="SidewalkWidth">The width of the sidewalk on each side.</param>
    /// <param name="Length">The distance from the center to the place where the street begins.</param>
    public readonly record struct ArmLayout(
        StreetArm Arm,
        Vector3 Direction,
        float HalfWidth,
        float SidewalkWidth,
        float Length);

    /// <param name="Angle">The angle between both streets in radians.</param>
    /// <param name="FromLength">Where the round part begins on the first street.</param>
    /// <param name="ToLength">Where it ends on the second one.</param>
    private readonly record struct Corner(float Angle, float FromLength, float ToLength);
}
