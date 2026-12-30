using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roadside;

namespace RacingGame.Simulation.Police;

/// <summary>Lets racks beside the road collapse, which wrecks every police car below them.</summary>
public sealed class PursuitBreakers
{
    // The pipes roll over the road for this time in seconds.
    private const float FallTime = 4f;

    // From the rack to the middle of the road, and how far the pipes roll from there, in meters.
    private const float RoadDistance = 8f;
    private const float Radius = 13f;

    // How fast the pipes leave the rack towards the road in m/s. The upper ones fly further.
    private const float PushSpeed = 3.5f;
    private const float PushSpeedPerPart = 0.35f;

    private readonly GameWorld world;
    private readonly int[] first;
    private WorldPosition center;
    private float remainingTime;

    /// <param name="world">Its roadside contains all parts in the order of <see cref="PursuitBreakerParts"/>.</param>
    public PursuitBreakers(GameWorld world)
    {
        this.world = world;
        var result = new List<int>();

        for (var i = 0; i < world.Roadside.Length; i++)
        {
            if (world.Roadside[i].Kind == RoadsideKind.BreakerPost)
            {
                result.Add(i);
                i += PursuitBreakerParts.Count - 1;
            }
        }

        first = [.. result];
    }

    public int Count => first.Length;

    /// <summary>Whether the pipes of a rack are falling or rolling right now.</summary>
    public bool IsFalling => remainingTime > 0f;

    /// <returns>The middle of a rack.</returns>
    public WorldPosition GetPosition(int index) =>
        world.Roadside[first[index] + PursuitBreakerParts.PostCount].Pose.Position;

    /// <returns>True if a rack still stands.</returns>
    public bool IsReady(int index)
    {
        for (var i = 0; i < PursuitBreakerParts.Count; i++)
        {
            if (world.IsKnockedOver(first[index] + i))
            {
                return false;
            }
        }

        return true;
    }

    /// <returns>True if a car at this place is hit by the pipes.</returns>
    public bool Hits(WorldPosition position) =>
        IsFalling && (position - center).LengthSquared() < Radius * Radius;

    /// <summary>Must be called once in every step.</summary>
    public void Step()
    {
        remainingTime -= PhysicsWorld.TimeStep;

        foreach (ref readonly var hit in world.KnockOvers)
        {
            if (world.Roadside[hit.Object].Kind != RoadsideKind.BreakerPost)
            {
                continue;
            }

            foreach (var start in first)
            {
                if (hit.Object >= start && hit.Object < start + PursuitBreakerParts.PostCount)
                {
                    Collapse(start);
                }
            }
        }
    }

    private void Collapse(int start)
    {
        var rack = world.Roadside[start + PursuitBreakerParts.PostCount].Pose;
        var towardsRoad = Vector3.Transform(Vector3.UnitZ, rack.Orientation);

        for (var i = 0; i < PursuitBreakerParts.Count; i++)
        {
            if (!world.IsKnockedOver(start + i))
            {
                world.DropRoadside(start + i, towardsRoad * (PushSpeed + PushSpeedPerPart * i));
            }
        }

        center = rack.Position + towardsRoad * RoadDistance;
        remainingTime = FallTime;
    }
}
