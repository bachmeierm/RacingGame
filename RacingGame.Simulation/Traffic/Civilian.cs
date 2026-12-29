using System.Numerics;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Traffic;

/// <summary>A driver without a hurry, who turns at random and stops after a crash.</summary>
internal sealed class Civilian : IWayChooser
{
    private const int NoJunction = -1;

    // Civilians pass everything that is slower than this in m/s, and follow the others.
    private const float PassingSpeed = 1.5f;

    // The cars never drive faster than they can stop within this distance in meters.
    private const float LookAhead = 110f;

    // Where to wait for a free junction, and from how far away to ask for it, in meters. Others need the space in front
    // to turn into a narrow street.
    private const float StopDistance = 9f;
    private const float ClaimMargin = 6f;

    // Full throttle would carry the cars out of their lane behind every junction.
    private const float MaxThrottle = 0.35f;

    // Below this speed in m/s, the brake would drive the car backwards.
    private const float StandingSpeed = 0.5f;

    // After waiting this long in seconds, civilians drive around what is in the way. Close to a junction, it is
    // probably a queue.
    private const float Patience = 5f;
    private const float PassingTime = 8f;
    private const float MinPassingDistance = 40f;

    private readonly int number;
    private readonly RoadMap map;
    private readonly JunctionClaims claims;
    private readonly TrafficSettings settings;
    private readonly Random random;
    private readonly RouteDriver driver;
    private readonly float speed;
    private int claimedJunction = NoJunction;
    private float shock;
    private float passing;
    private Vector3 previousVelocity;

    /// <param name="number">Tells the civilians apart.</param>
    /// <param name="vehicle">The car.</param>
    /// <param name="map">The streets.</param>
    /// <param name="claims">The junctions, which all civilians share.</param>
    /// <param name="settings">How civilians drive.</param>
    /// <param name="random">Decides where they drive.</param>
    public Civilian(
        int number, Vehicle vehicle, RoadMap map, JunctionClaims claims, TrafficSettings settings, Random random)
    {
        this.number = number;
        this.map = map;
        this.claims = claims;
        this.settings = settings;
        this.random = random;
        speed = settings.SpeedKmh / 3.6f * float.Lerp(0.85f, 1.1f, random.NextSingle());
        driver = new RouteDriver(
            map,
            vehicle,
            new RouteStyle(
                Lane: number % 2, CornerCut: 0f, LookAhead, settings.GripUse, PassingSpeed, MaxThrottle),
            this,
            phase: number);
    }

    public RouteDriver Driver => driver;

    public Vehicle Vehicle => driver.Vehicle;

    /// <summary>How long the car has not been able to move, in seconds.</summary>
    public float WaitTime => driver.WaitTime;

    public bool IsLost => driver.IsLost;

    int IWayChooser.ChooseNext(int way)
    {
        var ways = map.GetWaysAfter(way);
        var first = random.Next(ways.Length);

        for (var i = 0; i < ways.Length; i++)
        {
            var next = ways[(first + i) % ways.Length];

            if (next != RoadMap.GetOpposite(way) && map.IsStreet(next) && !map.IsDeadEnd(next))
            {
                return next;
            }
        }

        return RoadMap.None;
    }

    /// <summary>Starts to drive in the middle of a street.</summary>
    public void Appear(MapPlace place)
    {
        Vehicle.Reset(driver.GetPose(place), map.Ways[place.Way].GetSample(place.Sample).Forward * speed);
        Resume(place);
    }

    /// <summary>Drives on from where the car is, for example after somebody else has driven it.</summary>
    public void Resume() => Resume(driver.FindPlace());

    /// <summary>Lets others cross the junction that this driver has asked for.</summary>
    public void Pause() => ReleaseJunction();

    private void Resume(MapPlace place)
    {
        driver.Restart(place);
        shock = 0f;
        passing = 0f;
        previousVelocity = Vehicle.Body.LinearVelocity;
    }

    public void Vanish()
    {
        ReleaseJunction();
        Vehicle.Deactivate();
    }

    /// <summary>Sets the input of the car for the next step.</summary>
    /// <param name="vehicles">All cars.</param>
    public void Step(ReadOnlySpan<Vehicle> vehicles)
    {
        // Tires need many steps for such a change, only an impact is that sudden.
        var velocity = Vehicle.Body.LinearVelocity;

        if ((velocity - previousVelocity).Length() > settings.CrashSpeedKmh / 3.6f)
        {
            shock = settings.ShockTime;
        }

        previousVelocity = velocity;

        if (shock > 0f)
        {
            shock -= PhysicsWorld.TimeStep;
            Vehicle.Input = new VehicleInput(
                Throttle: 0f, Brake: Vehicle.ForwardSpeed > StandingSpeed ? 1f : 0f, Steering: 0f, Handbrake: true);
            ReleaseJunction();

            if (shock <= 0f)
            {
                driver.Restart();
            }

            return;
        }

        passing = driver.WaitTime > Patience ? PassingTime : passing - PhysicsWorld.TimeStep;
        driver.MayPass = passing > 0f && !driver.IsInTurn && driver.DistanceToJunction > MinPassingDistance;
        driver.Update(vehicles, GetMaxSpeed());
    }

    /// <summary>Slows down in front of a junction as long as it belongs to somebody else.</summary>
    private float GetMaxSpeed()
    {
        if (driver.IsInTurn)
        {
            return speed;
        }

        var junction = map.Ways[driver.Way].End;

        if (claimedJunction != junction)
        {
            ReleaseJunction();
        }

        var braking = Vehicle.Settings.BrakingDeceleration * settings.GripUse;
        var remaining = driver.DistanceToJunction - StopDistance;
        var current = Vehicle.Body.LinearVelocity.Length();

        if (remaining > current * current / (2f * braking) + ClaimMargin)
        {
            return speed;
        }

        if (claims.TryClaim(junction, number, driver.Way, driver.DistanceToJunction))
        {
            claimedJunction = junction;
            return speed;
        }

        return MathF.Min(speed, MathF.Sqrt(2f * braking * MathF.Max(remaining, 0f)));
    }

    private void ReleaseJunction()
    {
        if (claimedJunction != NoJunction)
        {
            claims.Release(claimedJunction, number);
            claimedJunction = NoJunction;
        }
    }
}
