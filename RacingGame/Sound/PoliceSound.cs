using System.Numerics;
using RacingGame.Audio;
using RacingGame.Simulation.Police;

namespace RacingGame.Sound;

/// <summary>What is heard from a police car: its engine, and its siren while it hunts.</summary>
internal sealed class PoliceSound
{
    // Up to this distance in meters, the siren keeps its full volume.
    private const float SirenDistance = 12f;

    private readonly TrafficSound car;
    private readonly SirenSynthesizer siren = new();
    private readonly Voice sirenVoice;

    public PoliceSound(AudioDevice device, EngineTone tone, float engineSpeed)
    {
        car = new TrafficSound(device, tone, engineSpeed);
        sirenVoice = device.AddVoice(siren, SirenDistance);
    }

    public EngineTone EngineTone
    {
        set => car.EngineTone = value;
    }

    /// <summary>Must be called once for each frame.</summary>
    /// <param name="police">The car.</param>
    /// <param name="settings">How loud everything is.</param>
    /// <param name="position">The place relative to the camera, in the directions of the camera.</param>
    /// <param name="velocity">The velocity in the same system.</param>
    /// <param name="pitch">The speed of the time.</param>
    public void Update(PoliceCar police, SoundSettings settings, Vector3 position, Vector3 velocity, float pitch)
    {
        car.Update(police.Vehicle, settings, position, velocity, pitch);

        if (police.IsWrecked)
        {
            car.Mute();
        }

        siren.IsOn = police.IsHunting;
        sirenVoice.Place(position, velocity, settings.SirenVolume, pitch);
    }

    public void Mute()
    {
        car.Mute();
        sirenVoice.Mute();
    }
}
