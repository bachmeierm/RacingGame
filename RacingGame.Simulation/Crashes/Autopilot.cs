using System.Numerics;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Crashes;

/// <summary>
/// Drives the car of the player along its street while the player watches something else, and keeps it from crashing.
/// </summary>
public sealed class Autopilot : IWayChooser
{
    // Like a racer who does not want to risk anything. Looks far enough ahead to stop.
    private static readonly RouteStyle Style = new(
        RouteStyle.MiddleOfRoad,
        CornerCut: 10f,
        LookAhead: 280f,
        GripUse: 0.8f,
        PassesBelowSpeed: float.PositiveInfinity);

    // Somebody who has almost stopped after the impact gets going again, in m/s.
    private const float MinSpeed = 15f;

    // Further beside the road than this in meters, there is nothing to follow.
    private const float MaxDistanceToRoad = 3f;

    private readonly RoadMap map;
    private readonly GameWorld world;
    private readonly StreetRaces? races;
    private readonly PlayerCrash crash;
    private readonly RouteDriver driver;
    private float speed;
    private bool isOnRoad;

    /// <param name="map">The streets.</param>
    /// <param name="world">The world with all cars.</param>
    /// <param name="player">The car of the player.</param>
    /// <param name="races">The route of a race goes on during the ride. Null without races.</param>
    /// <param name="crash">Does not happen during the ride.</param>
    public Autopilot(RoadMap map, GameWorld world, Vehicle player, StreetRaces? races, PlayerCrash crash)
    {
        this.map = map;
        this.world = world;
        this.races = races;
        this.crash = crash;
        driver = new RouteDriver(map, player, Style, this);
    }

    /// <summary>Whether the player does not control the car.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Takes over with the current speed.</summary>
    public void Start()
    {
        IsActive = true;
        var body = driver.Vehicle.Body;
        speed = MathF.Max(body.LinearVelocity.Length(), MinSpeed);

        var place = driver.FindPlace();
        var sample = map.Ways[place.Way].GetSample(place.Sample);
        var side = Vector3.Dot(body.Pose.Position - sample.Center, sample.Right);
        isOnRoad = MathF.Abs(side) < sample.Width / 2f + MaxDistanceToRoad;

        if (isOnRoad)
        {
            driver.Restart(place);
        }
    }

    /// <summary>Gives the car back to the player.</summary>
    public void Stop() => IsActive = false;

    /// <summary>Must be called before every step of the world.</summary>
    public void Step()
    {
        if (!IsActive)
        {
            return;
        }

        crash.Protect();

        if (isOnRoad)
        {
            driver.Update(world.Vehicles, speed);
        }
        else
        {
            driver.Vehicle.Input = default;
        }
    }

    int IWayChooser.ChooseNext(int way)
    {
        if (races?.Current is { } race && race.Course.TryGetNext(way, out var next))
        {
            return next;
        }

        // Straight on, because that is what the player most likely wants.
        var forward = map.Ways[way].GetSample(map.Ways[way].SampleCount - 1).Forward;
        var best = RoadMap.None;
        var bestAlignment = float.NegativeInfinity;

        foreach (var candidate in map.GetWaysAfter(way))
        {
            var alignment = Vector3.Dot(forward, map.Ways[candidate].GetSample(0).Forward);

            if (candidate != RoadMap.GetOpposite(way) && alignment > bestAlignment)
            {
                best = candidate;
                bestAlignment = alignment;
            }
        }

        return best;
    }
}
