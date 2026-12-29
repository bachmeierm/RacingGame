using System.Numerics;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Physics;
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

    // Below this speed in m/s the car wants to stand, so it is not stuck.
    private const float MinSpeed = 2f;

    // After this time in seconds behind something that does not move, the car backs off.
    private const float MaxWaitTime = 4f;

    private readonly RoadMap map;
    private readonly RouteLine line;
    private readonly RouteStyle style;
    private readonly LineTracker tracker;
    private readonly Driver driver;
    private readonly SelfRecovery recovery;
    private DriverOrder order;
    private float offset;
    private float waitTime;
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

    public Vehicle Vehicle => tracker.Vehicle;

    public RouteLine Line => line;

    /// <summary>The index of the point of the line next to the car.</summary>
    public int Closest => tracker.Closest;

    /// <summary>The way that the car is on, or the one behind the turn that it is in.</summary>
    public int Way => line.GetWay(tracker.Closest);

    /// <summary>How long the car has been standing although it wants to drive, in seconds.</summary>
    public float WaitTime => waitTime;

    /// <summary>True if the car can no longer reach the road on its own.</summary>
    public bool IsLost => recovery.IsLost;

    /// <summary>Starts again where the car is now.</summary>
    public void Restart() => Restart(FindPlace(Vehicle));

    /// <summary>Starts again on a way. A car that faces the other direction turns around first.</summary>
    public void Restart(MapPlace place)
    {
        line.Start(place, Chooser);
        tracker.Find();
        recovery.Reset();
        offset = Math.Clamp(tracker.Offset, -tracker.Point.RoomLeft, tracker.Point.RoomRight);
        order = DriverOrder.FollowLine;
        waitTime = 0f;
    }

    /// <summary>Chooses the ways behind the next junction again.</summary>
    public void ChooseAgain() => line.ChooseAgain(tracker.Closest, Chooser);

    /// <summary>Sets the input of the car for the next step.</summary>
    /// <param name="vehicles">All cars, also the own one.</param>
    /// <param name="maxSpeed">The highest speed in m/s.</param>
    public void Update(ReadOnlySpan<Vehicle> vehicles, float maxSpeed)
    {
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
            order = Avoidance.Decide(tracker, vehicles, style, offset, sideSpeed);
        }

        var maxChange = sideSpeed * PhysicsWorld.TimeStep;
        offset += Math.Clamp(order.Offset - offset, -maxChange, maxChange);

        // The limit of the order also depends on others, who may be gone soon.
        var limit = MathF.Min(maxSpeed, order.MaxSpeed);
        waitTime = maxSpeed > MinSpeed && speed < MinSpeed / 2f ? waitTime + PhysicsWorld.TimeStep : 0f;
        driver.Update(new DriverOrder(offset, limit, SpeedScale: 1f));

        if (limit <= MinSpeed && waitTime < MaxWaitTime)
        {
            recovery.Reset();
        }
        else if (recovery.TryUpdate(out var input))
        {
            Vehicle.Input = input;
        }
    }

    private MapPlace FindPlace(Vehicle vehicle) => map.Find(
        vehicle.Body.Pose.Position, Vector3.Transform(-Vector3.UnitZ, vehicle.Body.Pose.Orientation));
}
