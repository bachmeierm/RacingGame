using System.Numerics;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Navigation;

/// <summary>
/// Finds the way between the other cars: past everything that is in the way as long as there is a gap, otherwise slowly
/// up to it.
/// </summary>
internal static class Avoidance
{
    private const int MaxObstacles = 16;

    // Everything that the car reaches within this time in seconds counts.
    private const float Horizon = 3.5f;

    // Cars that are further away than this and this many seconds of driving never matter.
    private const float BaseRange = 20f;
    private const float RangeTime = 5f;

    // The space between two cars in meters, beside each other and behind each other.
    private const float SideGap = 0.5f;
    private const float FollowGap = 2.5f;

    // How long the movement of the others to the side is expected to go on, in seconds.
    private const float SideMovementTime = 1f;

    // Searching the place of another car on the line looks at every n-th point first.
    private const int SearchStep = 3;

    // Staying where the car is matters more than returning to the line.
    private const float ReturnWeight = 0.4f;

    // The share of the brakes used to come to a stop behind another car.
    private const float BrakeShare = 0.6f;

    /// <param name="tracker">The car and its line.</param>
    /// <param name="vehicles">All cars, also the own one.</param>
    /// <param name="style">How the car drives.</param>
    /// <param name="passesBelowSpeed">Slower cars are passed, the others are followed, in m/s.</param>
    /// <param name="offset">How far right of the line the car wants to drive right now, in meters.</param>
    /// <param name="sideSpeed">How fast the car can change its offset in m/s.</param>
    /// <returns>The offset and the highest speed for the next moment.</returns>
    public static DriverOrder Decide(
        LineTracker tracker,
        ReadOnlySpan<Vehicle> vehicles,
        RouteStyle style,
        float passesBelowSpeed,
        float offset,
        float sideSpeed)
    {
        Span<Obstacle> storage = stackalloc Obstacle[MaxObstacles];
        var count = 0;
        var maxSpeed = float.PositiveInfinity;
        var (left, right) = (-tracker.Point.RoomLeft, tracker.Point.RoomRight);
        var own = tracker.Vehicle;
        var braking = own.Settings.BrakingDeceleration * style.GripUse * BrakeShare;

        foreach (var other in vehicles)
        {
            if (other == own || !other.IsActive || count == MaxObstacles ||
                !TryFind(tracker, other, out var obstacle, out var point))
            {
                continue;
            }

            ref readonly var place = ref tracker.Line.Points[point];

            if (obstacle.Left > place.RoomRight || obstacle.Right < -place.RoomLeft)
            {
                continue;
            }

            if (obstacle.Speed >= passesBelowSpeed)
            {
                if (obstacle.Blocks(offset))
                {
                    maxSpeed = MathF.Min(maxSpeed, obstacle.GetApproachSpeed(braking));
                }

                continue;
            }

            (left, right) = (MathF.Max(left, -place.RoomLeft), MathF.Min(right, place.RoomRight));
            storage[count++] = obstacle;
        }

        var obstacles = storage[..count];

        if (!TryFindGap(obstacles, offset, left, MathF.Max(left, right), out var best))
        {
            best = offset;
        }

        foreach (ref readonly var obstacle in obstacles)
        {
            // Too late to get past it completely.
            if (obstacle.Blocks(best) ||
                (obstacle.Blocks(offset) && obstacle.Time * sideSpeed < obstacle.GetWayOut(offset, best)))
            {
                maxSpeed = MathF.Min(maxSpeed, obstacle.GetApproachSpeed(braking));
            }
        }

        return new DriverOrder(best, maxSpeed, SpeedScale: 1f);
    }

    /// <summary>Tries the line, the current place and both sides of every obstacle.</summary>
    private static bool TryFindGap(
        ReadOnlySpan<Obstacle> obstacles, float offset, float left, float right, out float best)
    {
        best = 0f;
        var bestCost = float.PositiveInfinity;

        for (var i = -2; i < obstacles.Length * 2; i++)
        {
            var candidate = i switch
            {
                -2 => 0f,
                -1 => Math.Clamp(offset, left, right),
                _ => i % 2 == 0 ? obstacles[i / 2].Left : obstacles[i / 2].Right
            };
            var cost = MathF.Abs(candidate - offset) + ReturnWeight * MathF.Abs(candidate);
            var isFree = i == -2 || (candidate >= left && candidate <= right);

            foreach (ref readonly var obstacle in obstacles)
            {
                isFree &= !obstacle.Blocks(candidate);
            }

            if (isFree && cost < bestCost)
            {
                (best, bestCost) = (candidate, cost);
            }
        }

        return bestCost < float.PositiveInfinity;
    }

    /// <returns>False if the other car is not in the way.</returns>
    private static bool TryFind(LineTracker tracker, Vehicle other, out Obstacle obstacle, out int closest)
    {
        obstacle = default;
        closest = 0;
        var own = tracker.Vehicle;
        var body = other.Body;
        var speed = MathF.Max(own.ForwardSpeed, 0f);
        var range = BaseRange + speed * RangeTime;

        if ((body.Pose.Position - own.Body.Pose.Position).LengthSquared() > range * range)
        {
            return false;
        }

        closest = FindPoint(tracker, body.Pose.Position, range);
        ref readonly var point = ref tracker.Line.Points[closest];

        if (!RoadLevel.IsSame(body.Pose.Position, point.Position))
        {
            return false;
        }

        var offset = body.Pose.Position - point.Position;

        // The size of the turned car along and across the line.
        var forward = Vector3.Transform(-Vector3.UnitZ, body.Pose.Orientation);
        var (cosine, sine) = (
            MathF.Abs(Vector3.Dot(forward, point.Forward)), MathF.Abs(Vector3.Dot(forward, point.Right)));
        var halfLength = (cosine * other.Settings.BodyLength + sine * other.Settings.BodyWidth) / 2f;
        var halfWidth = (sine * other.Settings.BodyLength + cosine * other.Settings.BodyWidth) / 2f;

        var ahead = point.Distance + Vector3.Dot(offset, point.Forward) - tracker.Distance;
        var reach = halfLength + own.Settings.BodyLength / 2f;

        if (ahead < -reach)
        {
            return false;
        }

        var gap = MathF.Max(ahead - reach, 0f);
        var otherSpeed = Vector3.Dot(body.LinearVelocity, point.Forward);
        var closingSpeed = speed - otherSpeed;
        var time = gap == 0f ? 0f : closingSpeed <= 0f ? float.PositiveInfinity : gap / closingSpeed;

        // Slow cars close ahead always count, otherwise a waiting car would forget why it waits.
        if (time > Horizon && gap > FollowGap * 2f)
        {
            return false;
        }

        var sideMovement = Vector3.Dot(body.LinearVelocity, point.Right) * MathF.Min(time, SideMovementTime);
        var across = Vector3.Dot(offset, point.Right);
        var width = halfWidth + own.Settings.BodyWidth / 2f + SideGap;

        obstacle = new Obstacle(
            MathF.Min(across, across + sideMovement) - width,
            MathF.Max(across, across + sideMovement) + width,
            gap,
            time,
            otherSpeed);

        return true;
    }

    /// <returns>The index of the point of the line next to a place that is not far behind the car.</returns>
    private static int FindPoint(LineTracker tracker, WorldPosition position, float range)
    {
        var points = tracker.Line.Points;
        var first = Math.Max(tracker.Closest - SearchStep, 0);
        var end = tracker.Point.Distance + range;
        var closest = first;
        var closestDistance = float.PositiveInfinity;

        for (var i = first; i < points.Length && points[i].Distance < end; i += SearchStep)
        {
            Try(points, i);
        }

        var middle = closest;

        for (var i = Math.Max(middle - SearchStep + 1, 0); i < Math.Min(middle + SearchStep, points.Length); i++)
        {
            Try(points, i);
        }

        return closest;

        void Try(ReadOnlySpan<RacingLinePoint> line, int index)
        {
            var distance = (line[index].Position - position).LengthSquared();

            if (distance < closestDistance)
            {
                (closest, closestDistance) = (index, distance);
            }
        }
    }

    /// <summary>Another car, seen from the line.</summary>
    /// <param name="Left">Offsets from here to the right are blocked, in meters.</param>
    /// <param name="Right">Offsets up to here are blocked.</param>
    /// <param name="Gap">The space between both cars in meters.</param>
    /// <param name="Time">When the own car arrives there, in seconds.</param>
    /// <param name="Speed">The speed along the line in m/s, negative if it comes closer.</param>
    private readonly record struct Obstacle(float Left, float Right, float Gap, float Time, float Speed)
    {
        public bool Blocks(float offset) => offset > Left && offset < Right;

        /// <returns>How far the car has to move to the side in meters.</returns>
        public float GetWayOut(float offset, float target) => target > offset ? Right - offset : offset - Left;

        /// <returns>The speed that still allows to slow down behind the obstacle.</returns>
        public float GetApproachSpeed(float braking) =>
            MathF.Max(Speed, 0f) + MathF.Sqrt(2f * braking * MathF.Max(Gap - FollowGap, 0f));
    }
}
