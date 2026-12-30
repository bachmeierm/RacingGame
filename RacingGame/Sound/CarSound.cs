using System.Numerics;
using RacingGame.Audio;
using RacingGame.Effects;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Sound;

/// <summary>Everything that is heard from one car.</summary>
internal sealed class CarSound
{
    // Up to these distances in meters, a sound keeps its full volume. The camera is about 7 m behind the player.
    private const float EngineDistance = 7f;
    private const float TireDistance = 7f;
    private const float ExhaustDistance = 8f;
    private const float BodyDistance = 14f;

    // How much an impact changes the velocity in m/s. Weaker ones are not heard, stronger ones are not louder.
    private const float MinImpactSpeed = 0.5f;
    private const float FullImpactSpeed = 7f;

    // Scraping is heard from the first speed in m/s on and gets louder until the second one.
    private const float MinScrapeSpeed = 2f;
    private const float FullScrapeSpeed = 40f;

    // The turbo needs a moment to follow the engine, in 1/s. It blows off if it was at least this fast.
    private const float SpoolUpRate = 2.6f;
    private const float SpoolDownRate = 6f;
    private const float MinBlowOffSpool = 0.4f;

    // The strongest turbo is as loud as the settings say, even the weakest one has this share.
    private const float FullTurboThrust = 0.5f;
    private const float WeakestTurboVolume = 0.45f;

    // Keeps scraping audible between two short contacts, in 1/s.
    private const float ScrapeFadeRate = 25f;

    private readonly EngineSynthesizer engine;
    private readonly TireSynthesizer tires = new();
    private readonly ExhaustSynthesizer exhaust = new();
    private readonly BodySynthesizer body = new();
    private readonly TurboSynthesizer turbo = new();
    private readonly Voice engineVoice;
    private readonly Voice tireVoice;
    private readonly Voice exhaustVoice;
    private readonly Voice bodyVoice;
    private readonly Voice turboVoice;
    private float scrape;
    private float spool;
    private bool isBlowingOff;

    public CarSound(AudioDevice device, EngineTone tone, float engineSpeed)
    {
        engine = new EngineSynthesizer(tone, engineSpeed);
        engineVoice = device.AddVoice(engine, EngineDistance);
        tireVoice = device.AddVoice(tires, TireDistance);
        exhaustVoice = device.AddVoice(exhaust, ExhaustDistance);
        bodyVoice = device.AddVoice(body, BodyDistance);
        turboVoice = device.AddVoice(turbo, EngineDistance);
    }

    public EngineTone EngineTone
    {
        set => engine.Tone = value;
    }

    /// <summary>Must be called after every step, because each one only knows its own impacts.</summary>
    public void Step(Vehicle vehicle, Exhaust flames)
    {
        scrape *= 1f - ScrapeFadeRate * PhysicsWorld.TimeStep;
        StepTurbo(vehicle);

        if (vehicle.TryGetHardestContact(out var contact))
        {
            var impactSpeed = contact.Impulse / vehicle.Settings.Mass;

            if (impactSpeed > MinImpactSpeed)
            {
                Strike(impactSpeed / FullImpactSpeed);
            }

            var scrapeSpeed = contact.Velocity.Length();
            scrape = MathF.Max(
                scrape, Math.Clamp((scrapeSpeed - MinScrapeSpeed) / (FullScrapeSpeed - MinScrapeSpeed), 0f, 1f));
        }

        if (flames.PopStrength > 0f)
        {
            exhaust.Pop(flames.PopStrength);
        }
    }

    /// <param name="strength">How hard the car hits something, where 1 is as loud as possible.</param>
    public void Strike(float strength) => body.Strike(MathF.Min(strength, 1f));

    /// <summary>Must be called once for each frame.</summary>
    /// <param name="vehicle">The car.</param>
    /// <param name="flames">The flames of its exhaust.</param>
    /// <param name="tireSettings">When the tires start to slide audibly.</param>
    /// <param name="settings">How loud everything is.</param>
    /// <param name="position">The place relative to the camera, in the directions of the camera.</param>
    /// <param name="velocity">The velocity in the same system.</param>
    /// <param name="pitch">The speed of the time.</param>
    public void Update(
        Vehicle vehicle,
        Exhaust flames,
        TireEffectSettings tireSettings,
        SoundSettings settings,
        Vector3 position,
        Vector3 velocity,
        float pitch)
    {
        engine.Speed = vehicle.EngineSpeed;
        engine.Load = vehicle.EngineLoad;
        exhaust.Boost = flames.BoostStrength;
        body.Scrape = scrape;
        turbo.Spool = spool;
        UpdateTires(vehicle, tireSettings);

        // Cars that are not in the world are silent.
        var volume = vehicle.IsActive ? 1f : 0f;
        engineVoice.Place(position, velocity, settings.EngineVolume * volume, pitch);
        tireVoice.Place(position, velocity, settings.TireVolume * volume, pitch);
        exhaustVoice.Place(position, velocity, settings.ExhaustVolume * volume, pitch);
        bodyVoice.Place(position, velocity, settings.ImpactVolume * volume, pitch);
        turboVoice.Place(position, velocity, settings.TurboVolume * volume * GetTurboVolume(vehicle), pitch);
    }

    public void Mute()
    {
        engineVoice.Mute();
        tireVoice.Mute();
        exhaustVoice.Mute();
        bodyVoice.Mute();
        turboVoice.Mute();
    }

    /// <returns>The share of the full loudness, 0 for an engine without a turbo.</returns>
    private static float GetTurboVolume(Vehicle vehicle)
    {
        var thrust = vehicle.Settings.HighSpeedThrust;
        return thrust > 0f ? float.Lerp(WeakestTurboVolume, 1f, MathF.Min(thrust / FullTurboThrust, 1f)) : 0f;
    }

    private void StepTurbo(Vehicle vehicle)
    {
        var redline = vehicle.Settings.RedlineRpm * MathF.Tau / 60f;
        var target = vehicle.EngineLoad * MathF.Min(vehicle.EngineSpeed / redline, 1f);

        // The throttle closes while the pressure is still there, also for a moment in every gear change.
        var isClosed = vehicle.EngineLoad == 0f;

        if (isClosed && !isBlowingOff && spool > MinBlowOffSpool)
        {
            turbo.BlowOff(spool);
        }

        isBlowingOff = isClosed;
        spool += (target - spool) * (target > spool ? SpoolUpRate : SpoolDownRate) * PhysicsWorld.TimeStep;
    }

    private void UpdateTires(Vehicle vehicle, TireEffectSettings settings)
    {
        var slip = 0f;
        var speed = 0f;
        var looseWheels = 0;

        for (var i = 0; i < Vehicle.WheelCount; i++)
        {
            if (vehicle.TryGetTireContact(i, out var contact))
            {
                speed = MathF.Max(speed, contact.Velocity.Length());
                looseWheels += contact.IsLoose ? 1 : 0;
                slip = MathF.Max(slip, contact.IsLoose ? 0f : settings.GetSlipStrength(contact.SlipSpeed));
            }
        }

        tires.Slip = slip;
        tires.Speed = speed;
        tires.Looseness = looseWheels / (float)Vehicle.WheelCount;
    }
}
