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

    // Shards are a little longer than wide, and longer the faster they are.
    private const float ShardExposure = 0.008f;
    private const float ShardRadius = 0.022f;
    private const float GlassRadius = 0.009f;
    private const float GlassExposure = 0.02f;
    private static readonly Vector4 ShardColor = new(0.025f, 0.025f, 0.03f, 1f);
    private static readonly Vector4 GlassColor = new(0.75f, 0.95f, 0.95f, 1f);
    private static readonly Vector4 SplinterColor = new(0.34f, 0.23f, 0.12f, 1f);

    // The share of the speed that clouds lose per second.
    private const float CloudDrag = 2.5f;

    // Much brighter than anything the moon lights, so that sparks glow. The color only shows because the cool one is
    // darker: tone mapping turns everything that is very bright white.
    private static readonly Vector3 HotColor = new Vector3(1f, 0.52f, 0.14f) * 12f;
    private static readonly Vector3 CoolColor = new Vector3(1f, 0.16f, 0.015f) * 2f;

    private static readonly CloudLook Dust = new(
        new Vector3(0.3f, 0.26f, 0.21f), Opacity: 0.5f, Radius: 0.35f, Growth: 1.6f, Rise: 0.4f);

    private static readonly CloudLook Smoke = new(
        new Vector3(0.45f), Opacity: 0.12f, Radius: 0.25f, Growth: 2.2f, Rise: 1.2f);

    private static readonly CloudLook TireSmoke = new(
        new Vector3(0.45f), Opacity: 0.28f, Radius: 0.4f, Growth: 2.8f, Rise: 1.4f);

    private static readonly CloudLook WreckSmoke = new(
        new Vector3(0.05f), Opacity: 0.4f, Radius: 0.3f, Growth: 1.8f, Rise: 3.5f);

    private static readonly CloudLook Leaf = new(
        new Vector3(0.09f, 0.11f, 0.04f), Opacity: 1f, Radius: 0.055f, Growth: 0f, Rise: -4f);

    private readonly Particle[] particles = new Particle[Capacity];
    private readonly ParticleInstance[] instances = new ParticleInstance[Capacity];
    private int next;

    /// <param name="kind">How the particle looks and moves.</param>
    /// <param name="position">Where it starts.</param>
    /// <param name="velocity">Its initial velocity in m/s.</param>
    /// <param name="lifetime">When it disappears, in seconds.</param>
    /// <param name="groundNormal">The normal of the ground at the start, or zero if there is none nearby.</param>
    public void Add(
        ParticleKind kind,
        WorldPosition position,
        Vector3 velocity,
        float lifetime,
        Vector3 groundNormal = default)
    {
        particles[next] = new Particle
        {
            Kind = kind,
            Position = position,
            Ground = position,
            GroundNormal = groundNormal,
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
        var drag = MathF.Exp(-CloudDrag * deltaTime);

        foreach (ref var particle in particles.AsSpan())
        {
            if (!particle.IsAlive)
            {
                continue;
            }

            particle.Age += deltaTime;

            if (particle.Kind == ParticleKind.Spark || IsPiece(particle.Kind))
            {
                particle.Velocity.Y -= Gravity * deltaTime;
            }
            else
            {
                particle.Velocity *= drag;
                particle.Velocity.Y += GetCloudLook(particle.Kind).Rise * deltaTime;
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
        AddInstances(ParticleKind.TireSmoke, cameraPosition, ref count);
        AddInstances(ParticleKind.WreckSmoke, cameraPosition, ref count);
        AddInstances(ParticleKind.Dust, cameraPosition, ref count);
        AddInstances(ParticleKind.Leaf, cameraPosition, ref count);
        AddInstances(ParticleKind.Shard, cameraPosition, ref count);
        AddInstances(ParticleKind.Splinter, cameraPosition, ref count);
        AddInstances(ParticleKind.Glass, cameraPosition, ref count);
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
                Ground: Vector4.Zero,
                IsLit: 0);
        }

        if (IsPiece(particle.Kind))
        {
            var isGlass = particle.Kind == ParticleKind.Glass;

            return new ParticleInstance(
                position,
                isGlass ? GlassRadius : ShardRadius,
                particle.Velocity * (isGlass ? GlassExposure : ShardExposure),
                particle.Kind switch
                {
                    ParticleKind.Glass => GlassColor,
                    ParticleKind.Splinter => SplinterColor,
                    _ => ShardColor
                },
                Ground: Vector4.Zero,
                IsLit: 1);
        }

        ref readonly var look = ref GetCloudLook(particle.Kind);
        return new ParticleInstance(
            position,
            look.Radius + look.Growth * age,
            Vector3.Zero,
            new Vector4(look.Color, look.Opacity * (1f - age)),
            new Vector4(
                particle.GroundNormal, -Vector3.Dot(particle.GroundNormal, particle.Ground - cameraPosition)),
            IsLit: 1);
    }

    /// <returns>True for solid pieces, which fall like stones.</returns>
    private static bool IsPiece(ParticleKind kind) =>
        kind is ParticleKind.Shard or ParticleKind.Glass or ParticleKind.Splinter;

    private static ref readonly CloudLook GetCloudLook(ParticleKind kind)
    {
        switch (kind)
        {
            case ParticleKind.Dust:
                return ref Dust;

            case ParticleKind.Smoke:
                return ref Smoke;

            case ParticleKind.TireSmoke:
                return ref TireSmoke;

            case ParticleKind.WreckSmoke:
                return ref WreckSmoke;

            case ParticleKind.Leaf:
                return ref Leaf;

            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null);
        }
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

    /// <param name="Color">The linear RGB color.</param>
    /// <param name="Opacity">The opacity in the middle at the beginning. It falls to zero during the lifetime.</param>
    /// <param name="Radius">The radius at the beginning in meters.</param>
    /// <param name="Growth">How much larger the radius is at the end.</param>
    /// <param name="Rise">The upward acceleration in m/s².</param>
    private readonly record struct CloudLook(Vector3 Color, float Opacity, float Radius, float Growth, float Rise);

    /// <summary>Uses fields, because the values change in place.</summary>
    private struct Particle
    {
        public ParticleKind Kind;
        public WorldPosition Position;
        public Vector3 Velocity;

        // A point on the ground and its normal. The normal is zero if there is no ground nearby.
        public WorldPosition Ground;
        public Vector3 GroundNormal;

        public float Age;
        public float Lifetime;

        public readonly bool IsAlive => Age < Lifetime;
    }
}
