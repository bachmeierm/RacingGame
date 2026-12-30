using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roadside;

namespace RacingGame.Effects;

/// <summary>Creates sparks and dust where vehicles hit or scrape along something.</summary>
internal sealed class CrashEffects(ParticleSystem particles)
{
    private const int SparksPerBreak = 320;
    private const int DustPerBreak = 24;
    private const int SparksPerKnockOver = 60;
    private const int ShardsPerWreck = 130;
    private const float ShardSpread = 7f;
    private const float MinShardLifetime = 0.7f;
    private const float MaxShardLifetime = 1.8f;
    private const float KnockOverRadius = 0.3f;
    private const int GlassPerPane = 500;
    private const float PaneRadius = 1.4f;
    private const int GlassPerLamp = 40;
    private const int SplintersPerTree = 60;

    // The leaves that a small tree loses, from the middle of its crown above the impact in meters.
    private const int LeavesPerTree = 90;
    private const float CrownHeight = 2.6f;
    private const float CrownRadius = 1f;
    private const float LeafSpread = 2.5f;
    private const float MinLeafLifetime = 1.2f;
    private const float MaxLeafLifetime = 3.2f;

    // Sparks and dust of a break start this far around the impact in meters, because the whole piece bursts.
    private const float BreakRadius = 1.3f;

    // Particles for each meter that a vehicle scrapes along. Slower than the minimum in m/s, there are none.
    private const float SparksPerMeter = 7f;
    private const float DustPerMeter = 1.2f;
    private const float MinScrapeSpeed = 4f;

    // Particles for each m/s that an impact changes the velocity. Weaker impacts than the minimum create none.
    private const float SparksPerImpactSpeed = 9f;
    private const float DustPerImpactSpeed = 3f;
    private const float MinImpactSpeed = 1.5f;
    private const float MaxImpactSpeed = 12f;

    // The initial speed in random directions in m/s.
    private const float SparkSpread = 9f;
    private const float DustSpread = 1.5f;

    private const float MinSparkLifetime = 0.25f;
    private const float MaxSparkLifetime = 0.9f;
    private const float MinDustLifetime = 0.8f;
    private const float MaxDustLifetime = 2.2f;

    private readonly Random random = new();

    /// <summary>Lets something burst into sparks and dust.</summary>
    public void AddBurst(WorldPosition position, Vector3 velocity)
    {
        AddSparks(SparksPerBreak, position, BreakRadius, velocity, Vector3.UnitY * 2f);
        AddDust(DustPerBreak, position, BreakRadius, velocity * 0.5f);
    }

    /// <summary>Lets small pieces of a car fly in all directions.</summary>
    public void AddWreckage(WorldPosition position, Vector3 velocity)
    {
        AddPieces(ParticleKind.Shard, ShardsPerWreck, position, BreakRadius, velocity);
    }

    /// <summary>Must be called after every step, because each one only knows its own impacts.</summary>
    public void Update(GameWorld world)
    {
        foreach (ref readonly var impact in world.Breaks)
        {
            AddBurst(impact.Position, impact.Velocity);
        }

        foreach (ref readonly var impact in world.KnockOvers)
        {
            AddBroken(world.Roadside[impact.Object], impact);
        }

        foreach (var vehicle in world.Vehicles)
        {
            if (vehicle.TryGetHardestContact(out var contact))
            {
                AddContact(contact, contact.Impulse / vehicle.Settings.Mass);
            }
        }
    }

    private void AddBroken(in StandingObject item, in KnockOver impact)
    {
        if (item.Kind == RoadsideKind.SmallTree)
        {
            AddLeaves(impact.Position + Vector3.UnitY * CrownHeight, impact.Velocity);
            AddPieces(
                ParticleKind.Splinter, SplintersPerTree, impact.Position, KnockOverRadius, impact.Velocity * 0.6f);
            return;
        }

        AddSparks(SparksPerKnockOver, impact.Position, KnockOverRadius, impact.Velocity, Vector3.UnitY * 2f);

        if (item.Kind == RoadsideKind.ShelterWall)
        {
            AddPieces(ParticleKind.Glass, GlassPerPane, item.Pose.Position, PaneRadius, impact.Velocity * 0.7f);
        }
        else if (LampHead.Exists(item.Kind))
        {
            // The cable tears and the bulb bursts.
            var head = LampHead.GetPose(item).Position;
            AddSparks(SparksPerKnockOver, head, KnockOverRadius, Vector3.Zero, Vector3.Zero);
            AddPieces(ParticleKind.Glass, GlassPerLamp, head, KnockOverRadius, Vector3.Zero);
        }
    }

    private void AddPieces(ParticleKind kind, int count, WorldPosition position, float radius, Vector3 velocity)
    {
        for (var i = 0; i < count; i++)
        {
            particles.Add(
                kind,
                position + GetRandomDirection() * radius,
                velocity * random.NextSingle() + Vector3.UnitY * 3f + GetRandomDirection() * ShardSpread,
                float.Lerp(MinShardLifetime, MaxShardLifetime, random.NextSingle()));
        }
    }

    /// <param name="contact">Where the vehicle touches something.</param>
    /// <param name="impactSpeed">How much the contact changed the velocity.</param>
    private void AddContact(in SurfaceContact contact, float impactSpeed)
    {
        var scrapeSpeed = contact.Velocity.Length();
        var distance = scrapeSpeed > MinScrapeSpeed ? scrapeSpeed * PhysicsWorld.TimeStep : 0f;
        var impact = impactSpeed > MinImpactSpeed ? MathF.Min(impactSpeed, MaxImpactSpeed) : 0f;

        if (contact.IsLoose)
        {
            var count = distance * DustPerMeter + impact * DustPerImpactSpeed;
            AddDust(GetCount(count), contact.Position, radius: 0f, contact.Velocity * 0.3f);
        }
        else
        {
            var count = distance * SparksPerMeter + impact * SparksPerImpactSpeed;
            AddSparks(GetCount(count), contact.Position, radius: 0f, contact.Velocity, contact.Normal * 2f);
        }
    }

    /// <summary>Rounds randomly, so that fractions add up over many steps.</summary>
    private int GetCount(float expected) => (int)(expected + random.NextSingle());

    private void AddSparks(int count, WorldPosition position, float radius, Vector3 velocity, Vector3 push)
    {
        for (var i = 0; i < count; i++)
        {
            // The slower ones are left behind and spread along the way.
            var start = velocity * random.NextSingle() + push + GetRandomDirection() * SparkSpread;
            particles.Add(
                ParticleKind.Spark,
                position + GetRandomDirection() * radius,
                start,
                float.Lerp(MinSparkLifetime, MaxSparkLifetime, random.NextSingle()));
        }
    }

    private void AddLeaves(WorldPosition position, Vector3 velocity)
    {
        for (var i = 0; i < LeavesPerTree; i++)
        {
            particles.Add(
                ParticleKind.Leaf,
                position + GetRandomDirection() * CrownRadius,
                velocity * (0.4f * random.NextSingle()) + GetRandomDirection() * LeafSpread,
                float.Lerp(MinLeafLifetime, MaxLeafLifetime, random.NextSingle()));
        }
    }

    private void AddDust(int count, WorldPosition position, float radius, Vector3 velocity)
    {
        for (var i = 0; i < count; i++)
        {
            particles.Add(
                ParticleKind.Dust,
                position + GetRandomDirection() * radius,
                velocity * random.NextSingle() + GetRandomDirection() * DustSpread,
                float.Lerp(MinDustLifetime, MaxDustLifetime, random.NextSingle()));
        }
    }

    /// <returns>A direction with a random length up to 1.</returns>
    private Vector3 GetRandomDirection()
    {
        var height = random.NextSingle() * 2f - 1f;
        var (sine, cosine) = MathF.SinCos(random.NextSingle() * MathF.Tau);
        var radius = MathF.Sqrt(1f - height * height);

        return new Vector3(radius * cosine, height, radius * sine) * random.NextSingle();
    }
}
