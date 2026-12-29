using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Effects;

/// <summary>Lets sliding tires smoke and leave marks on firm ground, and all tires raise dust on loose ground.</summary>
/// <param name="particles">Receives smoke and dust.</param>
/// <param name="settings">How much of everything there is.</param>
/// <param name="vehicleCount">The number of vehicles in the world.</param>
internal sealed class TireEffects(ParticleSystem particles, TireEffectSettings settings, int vehicleCount)
{
    // Slower wheels raise no dust, in m/s.
    private const float MinDustSpeed = 4f;

    // All smoke of a standing tire is in the same place, so this share of it is enough. Every cloud costs time in each
    // pixel that it covers. From this speed on in m/s, nothing is left out.
    private const float StandingSmokeShare = 0.27f;
    private const float FullSmokeSpeed = 8f;

    // The share of the velocity of the vehicle that the air behind the tires keeps.
    private const float MinSmokeDrift = 0.2f;
    private const float MaxSmokeDrift = 0.8f;
    private const float DustDrift = 0.25f;

    // The initial speed in random directions in m/s, and upwards.
    private const float SmokeSpread = 1.2f;
    private const float SmokePush = 0.8f;
    private const float DustSpread = 1.2f;
    private const float DustPush = 1f;

    private const float MinSmokeLifetime = 0.8f;
    private const float MaxSmokeLifetime = 2.8f;
    private const float MinDustLifetime = 0.6f;
    private const float MaxDustLifetime = 1.6f;

    private readonly Random random = new();
    private readonly SkidMarks skidMarks = new(vehicleCount);

    /// <summary>Can be replaced at any time.</summary>
    public TireEffectSettings Settings { get; set; } = settings;

    /// <summary>Must be called after every step of the simulation.</summary>
    public void Update(GameWorld world)
    {
        skidMarks.Advance(PhysicsWorld.TimeStep);

        for (var i = 0; i < world.Vehicles.Length; i++)
        {
            for (var wheel = 0; wheel < Vehicle.WheelCount; wheel++)
            {
                Update(world.Vehicles[i], wheel, tire: i * Vehicle.WheelCount + wheel);
            }
        }
    }

    public void Clear() => skidMarks.Clear();

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <returns>The marks relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<SkidMarkInstance> CreateSkidMarks(WorldPosition cameraPosition) =>
        skidMarks.CreateInstances(cameraPosition, Settings.SkidMarkLifetime);

    private void Update(Vehicle vehicle, int wheel, int tire)
    {
        var isGrounded = vehicle.TryGetTireContact(wheel, out var contact);
        var strength = isGrounded && !contact.IsLoose ? Settings.GetSlipStrength(contact.SlipSpeed) : 0f;

        if (strength > 0f)
        {
            skidMarks.Extend(tire, contact, strength * Settings.SkidMarkOpacity);
            AddSmoke(contact, strength);
        }
        else
        {
            skidMarks.Close(tire);
        }

        if (isGrounded && contact.IsLoose)
        {
            AddDust(contact);
        }
    }

    private void AddSmoke(in TireContact contact, float strength)
    {
        var share = float.Lerp(
            StandingSmokeShare, 1f, MathF.Min(contact.Velocity.Length() / FullSmokeSpeed, 1f));
        var expected = Settings.SmokePerSecond * strength * share * PhysicsWorld.TimeStep;

        for (var count = GetCount(expected); count > 0; count--)
        {
            particles.Add(
                ParticleKind.TireSmoke,
                contact.Position,
                contact.Velocity * float.Lerp(MinSmokeDrift, MaxSmokeDrift, random.NextSingle()) +
                contact.Normal * SmokePush +
                GetRandomDirection() * SmokeSpread,
                float.Lerp(MinSmokeLifetime, MaxSmokeLifetime, random.NextSingle()),
                contact.Normal);
        }
    }

    private void AddDust(in TireContact contact)
    {
        var speed = contact.Velocity.Length();

        if (speed < MinDustSpeed)
        {
            return;
        }

        for (var count = GetCount(Settings.DustPerMeter * speed * PhysicsWorld.TimeStep); count > 0; count--)
        {
            particles.Add(
                ParticleKind.Dust,
                contact.Position,
                contact.Velocity * (DustDrift * random.NextSingle()) + contact.Normal * DustPush +
                GetRandomDirection() * DustSpread,
                float.Lerp(MinDustLifetime, MaxDustLifetime, random.NextSingle()),
                contact.Normal);
        }
    }

    /// <summary>Rounds randomly, so that fractions add up over many steps.</summary>
    private int GetCount(float expected) => (int)(expected + random.NextSingle());

    /// <returns>A vector in a random direction with a random length, up to about 1.</returns>
    private Vector3 GetRandomDirection() =>
        new(random.NextSingle() * 2f - 1f, random.NextSingle(), random.NextSingle() * 2f - 1f);
}
