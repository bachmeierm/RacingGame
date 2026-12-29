using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;

namespace RacingGame.Effects;

/// <summary>
/// Moves particles, which only matter for the look and never touch anything. Their number is limited, new ones replace
/// the oldest.
/// </summary>
internal sealed class ParticleSystem
{
    public const int Capacity = 8192;

    /// <summary>How fast sparks fall in m/s².</summary>
    public const float Gravity = 9.81f;

    // Sparks are drawn as long as the way they fly in this time in seconds, like on a photo.
    private const float SparkExposure = 0.045f;
    private const float SparkRadius = 0.014f;

    // The share of the speed that dust loses per second, and how it rises.
    private const float DustDrag = 2.5f;
    private const float DustRise = 0.4f;
    private const float DustRadius = 0.35f;
    private const float DustGrowth = 1.6f;
    private const float DustOpacity = 0.5f;

    private const float SmokeRise = 1.2f;
    private const float SmokeRadius = 0.25f;
    private const float SmokeGrowth = 2.2f;
    private const float SmokeOpacity = 0.12f;

    // Much brighter than anything the moon lights, so that sparks glow. The color only shows because the cool one is
    // darker: tone mapping turns everything that is very bright white.
    private static readonly Vector3 HotColor = new Vector3(1f, 0.52f, 0.14f) * 12f;
    private static readonly Vector3 CoolColor = new Vector3(1f, 0.16f, 0.015f) * 2f;

    private static readonly Vector3 DustColor = new(0.3f, 0.26f, 0.21f);
    private static readonly Vector3 SmokeColor = new(0.45f, 0.45f, 0.45f);

    private readonly Particle[] particles = new Particle[Capacity];
    private readonly ParticleInstance[] instances = new ParticleInstance[Capacity];
    private int next;

    /// <param name="kind">How the particle looks and moves.</param>
    /// <param name="position">Where it starts.</param>
    /// <param name="velocity">Its initial velocity in m/s.</param>
    /// <param name="lifetime">When it disappears, in seconds.</param>
    public void Add(ParticleKind kind, WorldPosition position, Vector3 velocity, float lifetime)
    {
        particles[next] = new Particle
        {
            Kind = kind,
            Position = position,
            Velocity = velocity,
            Lifetime = lifetime
        };
        next = (next + 1) % Capacity;
    }

    public void Clear()
    {
        Array.Clear(particles);
    }

    /// <param name="deltaTime">The time that has passed in the game in seconds.</param>
    public void Update(float deltaTime)
    {
        var drag = MathF.Exp(-DustDrag * deltaTime);

        foreach (ref var particle in particles.AsSpan())
        {
            if (!particle.IsAlive)
            {
                continue;
            }

            particle.Age += deltaTime;

            if (particle.Kind == ParticleKind.Spark)
            {
                particle.Velocity.Y -= Gravity * deltaTime;
            }
            else
            {
                particle.Velocity *= drag;
                particle.Velocity.Y += (particle.Kind == ParticleKind.Smoke ? SmokeRise : DustRise) * deltaTime;
            }

            particle.Position += particle.Velocity * deltaTime;
        }
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <returns>The particles relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<ParticleInstance> CreateInstances(WorldPosition cameraPosition)
    {
        var count = 0;

        // Sparks glow through smoke and dust.
        AddInstances(ParticleKind.Smoke, cameraPosition, ref count);
        AddInstances(ParticleKind.Dust, cameraPosition, ref count);
        AddInstances(ParticleKind.Spark, cameraPosition, ref count);

        return instances.AsSpan(0, count);
    }

    private static ParticleInstance CreateInstance(in Particle particle, WorldPosition cameraPosition)
    {
        var position = particle.Position - cameraPosition;
        var age = particle.Age / particle.Lifetime;

        if (particle.Kind == ParticleKind.Spark)
        {
            // Small pieces of metal lose most of their heat at the beginning.
            var heat = (1f - age) * (1f - age);
            var color = Vector3.Lerp(CoolColor, HotColor, heat);
            return new ParticleInstance(
                position,
                SparkRadius,
                particle.Velocity * SparkExposure,
                new Vector4(color, 1f - age * age),
                IsLit: 0);
        }

        if (particle.Kind == ParticleKind.Smoke)
        {
            return new ParticleInstance(
                position,
                SmokeRadius + SmokeGrowth * age,
                Vector3.Zero,
                new Vector4(SmokeColor, SmokeOpacity * (1f - age)),
                IsLit: 1);
        }

        var radius = DustRadius + DustGrowth * age;
        return new ParticleInstance(
            position, radius, Vector3.Zero, new Vector4(DustColor, DustOpacity * (1f - age)), IsLit: 1);
    }

    private void AddInstances(ParticleKind kind, WorldPosition cameraPosition, ref int count)
    {
        foreach (ref readonly var particle in particles.AsSpan())
        {
            if (particle.IsAlive && particle.Kind == kind)
            {
                instances[count++] = CreateInstance(particle, cameraPosition);
            }
        }
    }

    /// <summary>Uses fields, because the values change in place.</summary>
    private struct Particle
    {
        public ParticleKind Kind;
        public WorldPosition Position;
        public Vector3 Velocity;
        public float Age;
        public float Lifetime;

        public readonly bool IsAlive => Age < Lifetime;
    }
}
