using System.Numerics;
using RacingGame.Audio;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Sound;

/// <summary>What is heard from a car of the traffic: only its engine, because many of them drive at once.</summary>
internal sealed class TrafficSound
{
    // Up to this distance in meters, the engine keeps its full volume.
    private const float EngineDistance = 5f;

    private readonly EngineSynthesizer engine;
    private readonly Voice voice;

    public TrafficSound(AudioDevice device, EngineTone tone, float engineSpeed)
    {
        engine = new EngineSynthesizer(tone, engineSpeed);
        voice = device.AddVoice(engine, EngineDistance);
    }

    public EngineTone EngineTone
    {
        set => engine.Tone = value;
    }

    /// <summary>Must be called once for each frame.</summary>
    /// <param name="vehicle">The car. It is silent while it is not active.</param>
    /// <param name="settings">How loud everything is.</param>
    /// <param name="position">The place relative to the camera, in the directions of the camera.</param>
    /// <param name="velocity">The velocity in the same system.</param>
    /// <param name="pitch">The speed of the time.</param>
    public void Update(
        Vehicle vehicle,
        SoundSettings settings,
        Vector3 position,
        Vector3 velocity,
        float pitch)
    {
        engine.Speed = vehicle.EngineSpeed;
        engine.Load = vehicle.EngineLoad;
        voice.Place(
            position, velocity, vehicle.IsActive ? settings.EngineVolume * settings.TrafficVolume : 0f, pitch);
    }

    public void Mute() => voice.Mute();
}
