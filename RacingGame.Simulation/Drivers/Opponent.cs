using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Drivers;

/// <summary>
/// Races against another vehicle. Ahead of it, it blocks the way. Behind it, it pushes, and passes a rival that is much
/// too slow. It is hard but fair: in curves it keeps its distance, and it leaves room for a rival next to it.
/// </summary>
public sealed class Opponent
{
    // Distances along the road in meters.
    private const float DefendDistance = 25f;
    private const float FollowDistance = 60f;
    private const float RubberBandDistance = 100f;
    private const float CurveGap = 3f;
    private const float AlongsideMargin = 1f;

    // The pressure of a rival behind is full up to the first distance and gone at the second one.
    private const float FullPressureDistance = 8f;
    private const float NoPressureDistance = 20f;

    // The distances between the sides of the cars in meters when they are next to each other.
    private const float SideGap = 0.5f;
    private const float PassingGap = 0.9f;

    // How fast the driver changes to another lane in m/s.
    private const float LaneChangeSpeed = 3f;

    // Curves with a smaller radius in meters count as dangerous this long before they begin, in seconds.
    private const float DangerousRadius = 70f;
    private const float CurveLeadTime = 1f;

    // The driver approaches with this deceleration in m/s² in mind and hits the rival at most with this speed in m/s.
    private const float ApproachDeceleration = 6f;
    private const float MaxPushSpeed = 3f;

    // A rival is an obstacle below this speed in m/s and below this share of the planned speed.
    private const float ObstacleSpeed = 15f;
    private const float ObstacleSpeedShare = 0.6f;

    // Beyond this distance to the lanes in meters, the rival is out of the race.
    private const float MaxRivalDistance = 5f;

    private readonly Driver driver;
    private readonly LineTracker own;
    private readonly LineTracker rival;
    private readonly SelfRecovery recovery;
    private readonly Mistakes mistakes = new();
    private DriverSettings settings;
    private float offset;

    /// <param name="vehicle">The car to drive.</param>
    /// <param name="rival">The car to race against.</param>
    /// <param name="line">The line to follow.</param>
    /// <param name="settings">How to drive.</param>
    public Opponent(Vehicle vehicle, Vehicle rival, RacingLine line, DriverSettings settings)
    {
        driver = new Driver(vehicle, line);
        own = driver.Tracker;
        this.rival = new LineTracker(rival, line);
        recovery = new SelfRecovery(own);
        this.settings = settings;
    }

    /// <summary>The number of mistakes under pressure so far.</summary>
    public int MistakeCount => mistakes.Count;

    /// <summary>Where the opponent is.</summary>
    internal LineTracker Tracker => own;

    /// <param name="line">Another line along the same road.</param>
    /// <param name="settings">How to drive from now on.</param>
    public void Apply(RacingLine line, DriverSettings settings)
    {
        own.Line = line;
        rival.Line = line;
        this.settings = settings;
    }

    /// <summary>Must be called after one of the vehicles was moved.</summary>
    public void Reset()
    {
        own.Find();
        rival.Find();
        recovery.Reset();
        mistakes.Reset();
        offset = 0f;
    }

    /// <summary>Must be called after only the rival was moved.</summary>
    public void OnRivalMoved()
    {
        rival.Find();
    }

    /// <summary>Brakes on the line until the vehicle stands, instead of racing.</summary>
    public void Stop()
    {
        own.Follow();

        if (recovery.IsLost)
        {
            own.Vehicle.Input = Driver.Waiting;
        }
        else
        {
            driver.Update(DriverOrder.FollowLine with { MaxSpeed = 0f });
        }
    }

    /// <summary>Sets the input of the vehicle for the next step.</summary>
    public void Update()
    {
        own.Follow();
        rival.Follow();

        var gap = rival.Distance - own.Distance;
        own.Vehicle.EnginePower = 1f + settings.RubberBand * Math.Clamp(gap / RubberBandDistance, -1f, 1f);

        if (recovery.IsLost)
        {
            own.Vehicle.Input = Driver.Waiting;
            return;
        }

        if (own.Point.Speed > 0f && recovery.TryUpdate(out var input))
        {
            own.Vehicle.Input = input;
            offset = own.Offset;
            return;
        }

        var (targetOffset, maxSpeed) = IsRivalOnRoad() ? GetTactics(gap) : (0f, float.PositiveInfinity);
        targetOffset = Math.Clamp(targetOffset, -own.Point.RoomLeft, own.Point.RoomRight);

        var maxChange = LaneChangeSpeed * PhysicsWorld.TimeStep;
        offset += Math.Clamp(targetOffset - offset, -maxChange, maxChange);

        var speedScale = mistakes.Update(settings.MistakesPerMinute, GetPressure(gap), driver.IsBraking);
        driver.Update(new DriverOrder(offset, maxSpeed, speedScale));
    }

    /// <param name="gap">How far the rival is ahead in meters, negative if it is behind.</param>
    /// <returns>The place beside the racing line and the highest speed.</returns>
    private (float Offset, float MaxSpeed) GetTactics(float gap)
    {
        var size = own.Vehicle.Settings.BodySize;
        var isCurve = IsCurveAhead();

        if (MathF.Abs(gap) < size.Z + AlongsideMargin && MathF.Abs(own.Offset - rival.Offset) > size.X * 0.75f)
        {
            return (GetOffsetBesideRival(size.X + SideGap), float.PositiveInfinity);
        }

        if (gap is < 0f and > -DefendDistance)
        {
            return (isCurve ? 0f : rival.Offset * settings.Aggression, float.PositiveInfinity);
        }

        return gap is >= 0f and < FollowDistance
            ? Follow(gap - size.Z, size.X, isCurve)
            : (0f, float.PositiveInfinity);
    }

    /// <param name="freeDistance">The distance between both cars.</param>
    /// <param name="width">The width of a car.</param>
    /// <param name="isCurve">Whether the rival must not be pushed here.</param>
    private (float Offset, float MaxSpeed) Follow(float freeDistance, float width, bool isCurve)
    {
        var rivalSpeed = MathF.Max(
            Vector3.Dot(rival.Vehicle.Body.LinearVelocity, rival.Point.Forward), 0f);
        var isObstacle = rivalSpeed < MathF.Min(own.Point.Speed * ObstacleSpeedShare, ObstacleSpeed);
        var target = isCurve ? 0f : rival.Offset * settings.Aggression;

        if (isObstacle)
        {
            var hasMoreRoomRight = own.Point.RoomRight - rival.Offset > own.Point.RoomLeft + rival.Offset;
            target = rival.Offset + (width + PassingGap) * (hasMoreRoomRight ? 1f : -1f);
        }

        if (MathF.Abs(own.Offset - rival.Offset) > width + SideGap / 2f)
        {
            return (target, float.PositiveInfinity);
        }

        var pushes = !isCurve && !isObstacle;
        var free = freeDistance - (pushes ? 0f : CurveGap);
        var approach = free > 0f
            ? MathF.Sqrt(rivalSpeed * rivalSpeed + 2f * ApproachDeceleration * free)
            : MathF.Max(rivalSpeed + free, 0f);

        return (target, approach + (pushes ? settings.Aggression * MaxPushSpeed : 0f));
    }

    /// <returns>The smallest change of the line that leaves room for a rival next to the car.</returns>
    private float GetOffsetBesideRival(float distance) => own.Offset > rival.Offset
        ? MathF.Max(rival.Offset + distance, 0f)
        : MathF.Min(rival.Offset - distance, 0f);

    private bool IsCurveAhead()
    {
        var speed = own.Vehicle.Body.LinearVelocity.Length();
        ref readonly var ahead = ref own.GetPointAhead(speed * CurveLeadTime);

        return IsDangerous(own.Point) || IsDangerous(ahead) || IsDangerous(rival.Point);

        static bool IsDangerous(in RacingLinePoint point) => point.Curvature.Length() > 1f / DangerousRadius;
    }

    private bool IsRivalOnRoad()
    {
        var height = rival.Vehicle.Body.Pose.Position.Y - rival.Point.Position.Y;

        return rival.Offset > -rival.Point.RoomLeft - MaxRivalDistance &&
               rival.Offset < rival.Point.RoomRight + MaxRivalDistance &&
               Math.Abs(height) < MaxRivalDistance;
    }

    private static float GetPressure(float gap) => gap < 0f
        ? Math.Clamp((NoPressureDistance + gap) / (NoPressureDistance - FullPressureDistance), 0f, 1f)
        : 0f;
}
