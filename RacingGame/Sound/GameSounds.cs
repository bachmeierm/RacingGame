using System.Numerics;
using RacingGame.Audio;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Sound;

/// <summary>Lets the cars of the scene be heard from the camera.</summary>
internal sealed class GameSounds : IDisposable
{
    // The camera is about this far behind the car in meters, where the engine should still have its full volume.
    private const float EngineDistance = 7f;

    // A camera that moves faster in m/s has jumped to another place, which must not shift the pitch.
    private const float MaxCameraSpeed = 200f;

    // OpenAL cannot stop the time.
    private const float MinPitch = 0.05f;

    private readonly AudioDevice device;
    private readonly EngineSynthesizer engine;
    private readonly Voice engineVoice;
    private SoundSettings settings;
    private WorldPosition previousCameraPosition;

    /// <param name="device">Plays the sounds. This object disposes it.</param>
    /// <param name="settings">How everything sounds.</param>
    /// <param name="player">The car whose engine is heard.</param>
    public GameSounds(AudioDevice device, SoundSettings settings, Vehicle player)
    {
        this.device = device;
        this.settings = settings;
        device.Volume = settings.Volume;
        engine = new EngineSynthesizer(settings.GetEngineTone(), player.EngineSpeed);
        engineVoice = device.AddVoice(engine, EngineDistance);
    }

    /// <summary>Can be replaced at any time.</summary>
    public SoundSettings Settings
    {
        set
        {
            settings = value;
            device.Volume = value.Volume;
            engine.Tone = value.GetEngineTone();
        }
    }

    /// <summary>Must be called once for each frame.</summary>
    /// <param name="player">The car whose engine is heard.</param>
    /// <param name="playerPose">The interpolated pose of the car.</param>
    /// <param name="camera">The listener.</param>
    /// <param name="realTime">The time since the last frame in seconds.</param>
    /// <param name="gameTime">The time that has passed in the game. Slow motion makes all sounds deeper.</param>
    public void Update(Vehicle player, in Pose playerPose, in Pose camera, float realTime, float gameTime)
    {
        var cameraVelocity = GetCameraVelocity(camera.Position, gameTime);
        var toCamera = Quaternion.Conjugate(camera.Orientation);

        engine.Speed = player.EngineSpeed;
        engine.Load = player.EngineLoad;
        engineVoice.Place(
            Vector3.Transform(playerPose.Position - camera.Position, toCamera),
            Vector3.Transform(player.Body.LinearVelocity - cameraVelocity, toCamera),
            settings.EngineVolume,
            realTime > 0f ? Math.Clamp(gameTime / realTime, MinPitch, 1f) : 1f);
    }

    /// <summary>Silences the game while it stands still.</summary>
    public void Mute() => engineVoice.Mute();

    public void Dispose() => device.Dispose();

    private Vector3 GetCameraVelocity(WorldPosition position, float gameTime)
    {
        var movement = position - previousCameraPosition;
        previousCameraPosition = position;

        return movement.Length() < MaxCameraSpeed * gameTime ? movement / gameTime : Vector3.Zero;
    }
}
