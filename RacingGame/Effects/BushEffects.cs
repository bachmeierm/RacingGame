using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;

namespace RacingGame.Effects;

/// <summary>Whirls up leaves where vehicles drive through bushes and hedges. The plants do not notice it.</summary>
internal sealed class BushEffects
{
    // Larger than half of a car and a bush together, so that the cells around a car contain all bushes it touches.
    private const double CellSize = 6;

    // The radius of a bush of average size in meters.
    private const float BushRadius = 0.9f;

    // Leaves for each meter that a vehicle drives through a bush. Slower than the minimum in m/s, there are none.
    private const float LeavesPerMeter = 14f;
    private const float MinSpeed = 2f;

    // The share of the velocity that the leaves take over at most, and their speed in random directions in m/s.
    private const float SpeedShare = 0.45f;
    private const float Spread = 2.2f;
    private const float Push = 2.5f;

    private const float MinLifetime = 0.8f;
    private const float MaxLifetime = 2.4f;

    private readonly ParticleSystem particles;
    private readonly Dictionary<(int Column, int Row), PlacedNature[]> cells;
    private readonly Random random = new();

    /// <param name="particles">Receives the leaves.</param>
    /// <param name="objects">All plants and rocks of the world.</param>
    public BushEffects(ParticleSystem particles, IEnumerable<PlacedNature> objects)
    {
        this.particles = particles;
        cells = objects
            .Where(item => item.Kind is NatureKind.Bush or NatureKind.Hedge)
            .GroupBy(item => GetCell(item.Position))
            .ToDictionary(group => group.Key, group => group.ToArray());
    }

    /// <summary>Must be called after every step of the simulation.</summary>
    public void Update(GameWorld world)
    {
        foreach (var vehicle in world.Vehicles)
        {
            var body = vehicle.Body;

            if (body.LinearVelocity.Length() > MinSpeed)
            {
                Update(body);
            }
        }
    }

    private static (int Column, int Row) GetCell(WorldPosition position) =>
        ((int)Math.Floor(position.X / CellSize), (int)Math.Floor(position.Z / CellSize));

    /// <returns>True if the box of the body touches a sphere around the bush.</returns>
    private static bool Touches(in RigidBody body, in PlacedNature bush)
    {
        var radius = BushRadius * bush.Scale;
        var center = bush.Position + Vector3.UnitY * (radius * 0.5f) - body.Pose.Position;
        var local = Vector3.Transform(center, Quaternion.Conjugate(body.Pose.Orientation));
        var closest = Vector3.Clamp(local, -body.HalfSize, body.HalfSize);

        return Vector3.DistanceSquared(local, closest) < radius * radius;
    }

    private void Update(in RigidBody body)
    {
        var (column, row) = GetCell(body.Pose.Position);

        for (var x = column - 1; x <= column + 1; x++)
        {
            for (var z = row - 1; z <= row + 1; z++)
            {
                if (!cells.TryGetValue((x, z), out var bushes))
                {
                    continue;
                }

                foreach (ref readonly var bush in bushes.AsSpan())
                {
                    if (Touches(body, bush))
                    {
                        AddLeaves(bush, body.LinearVelocity);
                    }
                }
            }
        }
    }

    private void AddLeaves(in PlacedNature bush, Vector3 velocity)
    {
        // Rounds randomly, so that fractions add up over many steps.
        var expected = velocity.Length() * PhysicsWorld.TimeStep * LeavesPerMeter;
        var count = (int)(expected + random.NextSingle());
        var radius = BushRadius * bush.Scale;

        for (var i = 0; i < count; i++)
        {
            var offset = new Vector3(GetRandom(), random.NextSingle(), GetRandom()) * radius;
            var start = velocity * (SpeedShare * random.NextSingle()) +
                        new Vector3(GetRandom(), GetRandom(), GetRandom()) * Spread +
                        Vector3.UnitY * Push;
            particles.Add(
                ParticleKind.Leaf,
                bush.Position + offset,
                start,
                float.Lerp(MinLifetime, MaxLifetime, random.NextSingle()));
        }
    }

    /// <returns>A random value between -1 and 1.</returns>
    private float GetRandom() => random.NextSingle() * 2f - 1f;
}
