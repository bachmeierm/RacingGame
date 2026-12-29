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

    /// <summary>After this time in seconds, a car that does not move is given up.</summary>
    internal const float MaxWaitTime = 25f;

    private readonly GameWorld world;
    private readonly TrafficSettings settings;
    private readonly HiddenPlaces places;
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
        this.world = world;
        this.settings = settings;
        var random = new Random(seed);
        places = new HiddenPlaces(map, world, random);
        civilians = new Civilian[settings.CarCount];
        Claims = new JunctionClaims(map.JunctionCount);

        for (var i = 0; i < civilians.Length; i++)
        {
            civilians[i] = new Civilian(i, world.Vehicles[firstVehicle + i], map, Claims, settings, random);
            civilians[i].Vanish();
        }
    }

    /// <summary>The junctions, which all calm drivers share.</summary>
    internal JunctionClaims Claims { get; }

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

        if ((isFar || civilian.IsLost || civilian.WaitTime > MaxWaitTime) &&
            !Visibility.CanSee(world, player, position))
        {
            civilian.Vanish();
        }
    }

    private void TryAppear(Civilian civilian, WorldPosition player, int tries, bool canBeSeen)
    {
        var distances = (settings.MinDistance, settings.MaxDistance);

        if (places.TryFind(civilian.Driver, player, distances, tries, canBeSeen, out var place))
        {
            civilian.Appear(place);
        }
    }
}
