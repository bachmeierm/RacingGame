using System.Numerics;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Traffic;

/// <summary>
/// Rewards the player with boost for driving on the wrong side, passing others closely and knocking things over.
/// </summary>
public sealed class RiskyDriving
{
    /// <summary>How long a near miss is worth a message, in seconds.</summary>
    public const float NearMissTime = 1.2f;

    // Below this speed in m/s, nothing is risky. The second one counts between two cars.
    private const float MinSpeed = 16f;
    private const float MinPassingSpeed = 10f;

    // The most space between two cars that pass each other, in meters.
    private const float NearDistance = 1.4f;

    // Who touches somebody within this time in seconds did not miss them.
    private const float ContactTime = 0.3f;

    // How far the car has to be on the other side of the road in meters.
    private const float OncomingOffset = 0.8f;

    // Finding the street looks at the whole city, so it does not happen in every step.
    private const int StepsPerSearch = 24;

    private readonly RoadMap map;
    private readonly GameWorld world;
    private readonly Vehicle player;
    private readonly float[] distancesAhead;
    private int stepsToSearch;
    private float timeSinceContact;
    private float timeSinceNearMiss = float.PositiveInfinity;

    /// <param name="map">The streets.</param>
    /// <param name="world">The world with all cars.</param>
    /// <param name="player">The car that gets the boost.</param>
    public RiskyDriving(RoadMap map, GameWorld world, Vehicle player)
    {
        this.map = map;
        this.world = world;
        this.player = player;
        distancesAhead = new float[world.Vehicles.Length];
    }

    /// <summary>Whether the player drives fast on the wrong side of a street.</summary>
    public bool IsOncoming { get; private set; }

    /// <summary>Whether the player has just passed another car closely.</summary>
    public bool HasNearMiss => timeSinceNearMiss < NearMissTime;

    /// <summary>The number of near misses so far.</summary>
    public int NearMissCount { get; private set; }

    /// <summary>Must be called after every step of the world.</summary>
    public void Step()
    {
        timeSinceNearMiss += PhysicsWorld.TimeStep;
        timeSinceContact = player.TryGetHardestContact(out _) ? 0f : timeSinceContact + PhysicsWorld.TimeStep;

        if (stepsToSearch-- == 0)
        {
            stepsToSearch = StepsPerSearch - 1;
            IsOncoming = FindsOncomingLane();
        }

        if (IsOncoming)
        {
            player.AddBoost(player.Settings.BoostFromOncoming * PhysicsWorld.TimeStep);
        }

        foreach (ref readonly var impact in world.KnockOvers)
        {
            if (world.Vehicles[impact.Vehicle] == player)
            {
                player.AddBoost(player.Settings.BoostFromKnockOver);
            }
        }

        for (var i = 0; i < distancesAhead.Length; i++)
        {
            FindNearMiss(world.Vehicles[i], ref distancesAhead[i]);
        }
    }

    private bool FindsOncomingLane()
    {
        var body = player.Body;

        if (player.ForwardSpeed < MinSpeed)
        {
            return false;
        }

        var place = map.Find(body.Pose.Position, body.LinearVelocity);
        var sample = map.Ways[place.Way].GetSample(place.Sample);
        var offset = body.Pose.Position - sample.Center;
        var across = Vector3.Dot(offset, sample.Right);

        // Not in junctions, where there is no side.
        return map.IsStreet(place.Way) &&
               across < -OncomingOffset && across > -sample.Width / 2f &&
               MathF.Abs(Vector3.Dot(offset, sample.Forward)) < 1f;
    }

    /// <param name="other">Another car.</param>
    /// <param name="distanceAhead">How far it was ahead of the player in the last step in meters.</param>
    private void FindNearMiss(Vehicle other, ref float distanceAhead)
    {
        if (other == player || !other.IsActive)
        {
            distanceAhead = 0f;
            return;
        }

        var body = player.Body;
        var toPlayer = Quaternion.Conjugate(body.Pose.Orientation);
        var offset = Vector3.Transform(other.Body.Pose.Position - body.Pose.Position, toPlayer);
        var velocity = Vector3.Transform(other.Body.LinearVelocity - body.LinearVelocity, toPlayer);
        var previous = distanceAhead;
        distanceAhead = -offset.Z;

        var space = MathF.Abs(offset.X) - (player.Settings.BodyWidth + other.Settings.BodyWidth) / 2f;

        if (previous > 0f && distanceAhead <= 0f && space < NearDistance &&
            MathF.Abs(offset.Y) < NearDistance && player.ForwardSpeed > MinSpeed && velocity.Z > MinPassingSpeed &&
            timeSinceContact > ContactTime)
        {
            timeSinceNearMiss = 0f;
            NearMissCount++;
            player.AddBoost(player.Settings.BoostFromNearMiss);
        }
    }
}
