using System.Numerics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Navigation;

/// <summary>Knows where the player is on the map. Does not allocate once it is created.</summary>
public sealed class PlayerLocation
{
    // Finding the street looks at the whole city, so it does not happen in every step.
    private const int StepsPerSearch = 24;

    private readonly RoadMap map;
    private readonly Vehicle player;
    private int stepsToSearch;

    /// <param name="map">The streets.</param>
    /// <param name="player">The car to follow.</param>
    public PlayerLocation(RoadMap map, Vehicle player)
    {
        this.map = map;
        this.player = player;
        Search();
    }

    public RoadMap Map => map;

    /// <summary>Where the player really is, also next to the streets.</summary>
    public WorldPosition Position => player.Body.Pose.Position;

    /// <summary>The closest place on a street, in the direction in which the player looks.</summary>
    public MapPlace Place { get; private set; }

    /// <summary>The name of the closest street.</summary>
    public string StreetName => map.Ways[Place.Way].Name;

    /// <summary>Must be called after every step of the world.</summary>
    /// <returns>True if the place was found again, several times per second.</returns>
    public bool Step()
    {
        if (stepsToSearch-- > 0)
        {
            return false;
        }

        Search();
        return true;
    }

    private void Search()
    {
        var pose = player.Body.Pose;
        Place = map.Find(pose.Position, Vector3.Transform(-Vector3.UnitZ, pose.Orientation));
        stepsToSearch = StepsPerSearch - 1;
    }
}
