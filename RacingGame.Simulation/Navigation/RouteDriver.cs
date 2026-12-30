using System.Numerics;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Navigation;

/// <summary>Drives a car through the city, around everything that is in the way.</summary>
public sealed class RouteDriver
{
    // Looking for gaps in every step would be a waste, nothing changes that quickly.
    private const int StepsPerDecision = 8;

    // How fast the car moves to the side, in m/s and as a share of its speed.
    private const float MaxSideSpeed = 4.5f;
    private const float SideSpeedShare = 0.35f;

    // Cars that move along the line with less than this in m/s come closer on their own.
    private const float OncomingSpeed = -1f;

    // Below this speed in m/s the car wants to stand, so it is not stuck.
    private const float MinSpeed = 2f;

    // After this time in seconds behind something that does not move, the car backs off.
    private const float MaxWaitTime = 4f;

    // A car that recovers leaves this space to others in meters, behind each other and beside each other.
    private const float RecoveryGap = 1.5f;
    private const float RecoverySideGap = 0.2f;

    // It also leaves the way that both cover in this time in seconds, which is enough for one of them to stop.
    private const float RecoveryTime = 1.5f;

    // After standing for this time in seconds, it recovers anyway. Otherwise, a queue could wait for itself forever.
    private const float MaxCourtesyTime = 8f;

    // Turning around works below this speed in m/s, and is worth it from this distance in meters on.
    private const float TurnAroundSpeed = 4f;
    private const float MinTurnAroundGain = 60f;

    private readonly RoadMap map;
    private readonly RouteLine line;
    private readonly RouteStyle style;
    private readonly LineTracker tracker;
    private readonly Driver driver;
    private readonly SelfRecovery recovery;
    private DriverOrder order;
    private float offset;
    private float waitTime;
    private bool isTurningAround;
    private int stepsToDecision;

    /// <param name="map">The streets.</param>
    /// <param name="vehicle">The car to drive.</param>
    /// <param name="style">How it drives.</param>
    /// <param name="chooser">Decides where it drives.</param>
    /// <param name="phase">Cars with different numbers decide in different steps, which spreads the work.</param>
    public RouteDriver(RoadMap map, Vehicle vehicle, RouteStyle style, IWayChooser chooser, int phase = 0)
    {
        this.map = map;
        this.style = style;
        Chooser = chooser;
        stepsToDecision = phase % StepsPerDecision;
        line = new RouteLine(map, vehicle.Settings, style);
        line.Start(FindPlace(vehicle), chooser);
        driver = new Driver(vehicle, line);
        tracker = driver.Tracker;
        recovery = new SelfRecovery(tracker);
        order = DriverOrder.FollowLine;
    }

    public IWayChooser Chooser { get; }

    /// <summary>
    /// Whether the driver passes cars according to the style. Otherwise, only oncoming ones are avoided.
    /// </summary>
    public bool MayPass { get; set; } = true;

    public Vehicle Vehicle => tracker.Vehicle;

    public RouteLine Line => line;

    public RouteStyle Style => style;

    /// <summary>Whether the car is between two ways.</summary>
    public bool IsInTurn => line.IsInTurn(tracker.Closest);

    /// <summary>The distance to the end of the current way in meters. Only valid outside of a turn.</summary>
    public float DistanceToJunction
    {
        get
        {
            var place = line.GetPlace(tracker.Closest);
            var way = map.Ways[place.Way];

            return way.Length - way.GetSample(place.Sample).Distance;
        }
    }

    /// <summary>The index of the point of the line next to the car.</summary>
    public int Closest => tracker.Closest;

    /// <summary>The way that the car is on, or the one behind the turn that it is in.</summary>
    public int Way => line.GetWay(tracker.Closest);

    /// <summary>How long the car has been standing although it wants to drive, in seconds.</summary>
    public float WaitTime => waitTime;

    /// <summary>True if the car can no longer reach the road on its own.</summary>
    public bool IsLost => recovery.IsLost;

    /// <returns>Where the car stands in its lane.</returns>
    public Pose GetPose(MapPlace place)
    {
        var sample = map.Ways[place.Way].GetSample(place.Sample);
        var pose = sample.GetPose(Vehicle.RecoveryHeight);

        return pose with { Position = pose.Position + sample.Right * style.GetOffset(sample.Width) };
    }

    /// <returns>The closest place on the map in the direction of the car.</returns>
    public MapPlace FindPlace() => FindPlace(Vehicle);

    /// <summary>Starts again where the car is now.</summary>
    public void Restart() => Restart(FindPlace());

    /// <summary>Starts again on a way. A car that faces the other direction turns around first.</summary>
    public void Restart(MapPlace place)
    {
        line.Start(place, Chooser);
        tracker.Find();
        recovery.Reset();
        offset = Math.Clamp(tracker.Offset, -tracker.Point.RoomLeft, tracker.Point.RoomRight);
        order = DriverOrder.FollowLine;
        waitTime = 0f;
        isTurningAround = false;
    }

    /// <summary>
    /// Lets the car stop and turn around if the way to a place is much shorter in the other direction.
    /// </summary>
    /// <param name="target">The place to reach in any direction. Receives the direction with the shorter route.</param>
    /// <returns>True while the car turns around.</returns>
    public bool TurnAroundFor(ref MapPlace target)
    {
        var own = FindOwnPlace();
        var place = target;
        var ahead = GetDistance(own, ref target);
        var behind = GetDistance(map.GetOpposite(own), ref place);
        isTurningAround = !IsInTurn && behind + MinTurnAroundGain < ahead;

        if (isTurningAround)
        {
            target = place;
        }

        return isTurningAround;
    }

    /// <summary>Finds the next place on the route where no other car is close.</summary>
    /// <param name="vehicles">All cars.</param>
    /// <param name="minDistance">The least distance from here in meters.</param>
    /// <param name="space">The least distance to all cars in meters.</param>
    /// <param name="place">Receives the place.</param>
    public bool TryFindFreePlace(
        ReadOnlySpan<Vehicle> vehicles, float minDistance, float space, out MapPlace place)
    {
        var points = line.Points;
        place = default;

        for (var i = tracker.Closest; i < points.Length; i++)
        {
            if (points[i].Distance < tracker.Distance + minDistance || line.IsInTurn(i))
            {
                continue;
            }

            var isFree = true;

            foreach (var vehicle in vehicles)
            {
                isFree &= !vehicle.IsActive || (vehicle.Body.Pose.Position - points[i].Position).Length() > space;
            }

            if (isFree)
            {
                place = line.GetPlace(i);
                return true;
            }
        }

        return false;
    }

    /// <summary>Chooses the ways behind the next junction again.</summary>
    public void ChooseAgain() => line.ChooseAgain(tracker.Closest, Chooser);

    /// <summary>Sets the input of the car for the next step.</summary>
    /// <param name="vehicles">All cars, also the own one.</param>
    /// <param name="maxSpeed">The highest speed in m/s.</param>
    public void Update(ReadOnlySpan<Vehicle> vehicles, float maxSpeed)
    {
        if (isTurningAround)
        {
            maxSpeed = 0f;

            if (Vehicle.Body.LinearVelocity.Length() < TurnAroundSpeed)
            {
                Restart(map.GetOpposite(FindOwnPlace()));
            }
        }

        tracker.Follow();
        tracker.RemovePoints(line.Update(tracker.Closest, Chooser));

        var speed = Vehicle.Body.LinearVelocity.Length();

        if (line.HasEnd && tracker.Point.Speed == 0f && speed < MinSpeed)
        {
            Restart(map.GetOpposite(map.Find(
                Vehicle.Body.Pose.Position, map.Ways[Way].GetSample(map.Ways[Way].SampleCount - 1).Forward)));
        }

        var sideSpeed = MathF.Min(speed * SideSpeedShare, MaxSideSpeed);

        if (stepsToDecision-- == 0)
        {
            stepsToDecision = StepsPerDecision - 1;
            order = Avoidance.Decide(
                tracker, vehicles, style, MayPass ? style.PassesBelowSpeed : OncomingSpeed, offset, sideSpeed);
        }

        var maxChange = sideSpeed * PhysicsWorld.TimeStep;
        offset += Math.Clamp(order.Offset - offset, -maxChange, maxChange);

        // The limit of the order also depends on others, who may be gone soon.
        var limit = MathF.Min(maxSpeed, order.MaxSpeed);
        waitTime = maxSpeed > MinSpeed && speed < MinSpeed / 2f ? waitTime + PhysicsWorld.TimeStep : 0f;
        driver.Update(new DriverOrder(offset, limit, SpeedScale: 1f));
        Vehicle.Input = Vehicle.Input with { Throttle = MathF.Min(Vehicle.Input.Throttle, style.MaxThrottle) };

        if (limit <= MinSpeed && waitTime < MaxWaitTime)
        {
            recovery.Reset();
        }
        else if (recovery.TryUpdate(out var input))
        {
            Vehicle.Input = waitTime > MaxCourtesyTime || IsFree(vehicles, isBehind: input.Brake > 0f)
                ? input
                : input with { Throttle = 0f, Brake = 0f, Handbrake = true };
        }
    }

    /// <returns>True if no other car is or soon arrives directly in front of this one or directly behind it.</returns>
    private bool IsFree(ReadOnlySpan<Vehicle> vehicles, bool isBehind)
    {
        var pose = Vehicle.Body.Pose;
        var maxAcross = Vehicle.Settings.BodyWidth + RecoverySideGap;
        var toLocal = Quaternion.Conjugate(pose.Orientation);
        var side = isBehind ? 1f : -1f;

        foreach (var other in vehicles)
        {
            if (other == Vehicle || !other.IsActive || !RoadLevel.IsSame(other.Body.Pose.Position, pose.Position))
            {
                continue;
            }

            var offset = Vector3.Transform(other.Body.Pose.Position - pose.Position, toLocal);
            var velocity = Vector3.Transform(other.Body.LinearVelocity - Vehicle.Body.LinearVelocity, toLocal);
            var along = offset.Z * side;
            var closingSpeed = MathF.Max(-velocity.Z * side, 0f);
            var maxAlong = Vehicle.Settings.BodyLength + RecoveryGap + closingSpeed * RecoveryTime;

            if (along > 0f && along < maxAlong && MathF.Abs(offset.X) < maxAcross)
            {
                return false;
            }
        }

        return true;
    }

    /// <returns>
    /// The place of the car in the direction of its route. While it turns around, the car itself still faces the other
    /// direction.
    /// </returns>
    private MapPlace FindOwnPlace()
    {
        var place = FindPlace();
        return place.Way == RoadMap.GetOpposite(Way) ? map.GetOpposite(place) : place;
    }

    /// <param name="from">The start.</param>
    /// <param name="to">The place to reach in any direction. Receives the direction with the shorter route.</param>
    private float GetDistance(MapPlace from, ref MapPlace to)
    {
        var opposite = map.GetOpposite(to);
        var distance = map.GetDistance(from, to);
        var oppositeDistance = map.GetDistance(from, opposite);

        if (oppositeDistance < distance)
        {
            to = opposite;
        }

        return MathF.Min(distance, oppositeDistance);
    }

    private MapPlace FindPlace(Vehicle vehicle) => map.Find(
        vehicle.Body.Pose.Position, Vector3.Transform(-Vector3.UnitZ, vehicle.Body.Pose.Orientation));
}
