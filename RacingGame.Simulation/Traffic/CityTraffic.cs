using RacingGame.Simulation.Navigation;

namespace RacingGame.Simulation.Traffic;

/// <summary>
/// A few civilians around the player. The same cars are used again and again: whoever is far away or stuck vanishes
/// out of sight and appears on another street.
/// </summary>
public sealed class CityTraffic
{
    // One car after the other is checked in this distance of steps, because looking for walls takes time.
    private const int StepsPerCheck = 24;
    private const int TriesPerCheck = 60;
    private const int TriesAtStart = 400;

    // A new car needs this much space in meters, and starts this many cross-sections away from junctions.
    private const float FreeDistance = 30f;
    private const int JunctionMargin = 12;

    // After this time in seconds, a car that does not move is given up.
    private const float MaxWaitTime = 25f;

    private readonly RoadMap map;
    private readonly GameWorld world;
    private readonly TrafficSettings settings;
    private readonly Random random;
    private readonly Civilian[] civilians;
    private int stepsToCheck;
    private int nextToCheck;
    private bool isStarted;

    /// <param name="map">The streets.</param>
    /// <param name="world">The world with the cars.</param>
    /// <param name="firstVehicle">The index of the first car of the traffic. The others follow.</param>
    /// <param name="settings">How they drive.</param>
    /// <param name="seed">The same number gives the same traffic.</param>
    public CityTraffic(RoadMap map, GameWorld world, int firstVehicle, TrafficSettings settings, int seed)
    {
        this.map = map;
        this.world = world;
        this.settings = settings;
        random = new Random(seed);
        civilians = new Civilian[settings.CarCount];
        var claims = new JunctionClaims(map.JunctionCount);

        for (var i = 0; i < civilians.Length; i++)
        {
            civilians[i] = new Civilian(i, world.Vehicles[firstVehicle + i], map, claims, settings, random);
            civilians[i].Vanish();
        }
    }

    /// <summary>Lets everybody drive. Must be called before the step of the world.</summary>
    /// <param name="player">The place that the traffic surrounds, and from which nobody must see cars appear.</param>
    public void Step(WorldPosition player)
    {
        if (!isStarted)
        {
            // Nobody has seen anything yet, so the cars may appear everywhere.
            isStarted = true;

            foreach (var civilian in civilians)
            {
                TryAppear(civilian, player, TriesAtStart, canBeSeen: true);
            }
        }

        if (civilians.Length > 0 && stepsToCheck-- == 0)
        {
            stepsToCheck = StepsPerCheck - 1;
            Check(civilians[nextToCheck], player);
            nextToCheck = (nextToCheck + 1) % civilians.Length;
        }

        foreach (var civilian in civilians)
        {
            if (civilian.Vehicle.IsActive)
            {
                civilian.Step(world.Vehicles);
            }
        }
    }

    private void Check(Civilian civilian, WorldPosition player)
    {
        if (!civilian.Vehicle.IsActive)
        {
            TryAppear(civilian, player, TriesPerCheck, canBeSeen: false);
            return;
        }

        var position = civilian.Vehicle.Body.Pose.Position;
        var isFar = (position - player).Length() > settings.MaxDistance;

        if ((isFar || civilian.IsLost || civilian.WaitTime > MaxWaitTime) && !Visibility.CanSee(world, player, position))
        {
            civilian.Vanish();
        }
    }

    private void TryAppear(Civilian civilian, WorldPosition player, int tries, bool canBeSeen)
    {
        for (var i = 0; i < tries; i++)
        {
            var way = random.Next(map.Ways.Length);
            var place = new MapPlace(way, random.Next(map.Ways[way].SampleCount));
            var position = civilian.GetPose(place).Position;
            var distance = (position - player).Length();

            if (map.IsStreet(way) && !map.IsDeadEnd(way) &&
                place.Sample >= JunctionMargin && place.Sample < map.Ways[way].SampleCount - JunctionMargin &&
                distance > settings.MinDistance && distance < settings.MaxDistance && IsFree(position))
            {
                // Only one look per check, even if there would be a better place.
                if (canBeSeen || !Visibility.CanSee(world, player, position))
                {
                    civilian.Appear(place);
                }

                return;
            }
        }
    }

    private bool IsFree(WorldPosition position)
    {
        foreach (var vehicle in world.Vehicles)
        {
            if (vehicle.IsActive && (vehicle.Body.Pose.Position - position).LengthSquared() < FreeDistance * FreeDistance)
            {
                return false;
            }
        }

        return true;
    }
}
