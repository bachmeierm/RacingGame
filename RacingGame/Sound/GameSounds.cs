using System.Numerics;
using RacingGame.Audio;
using RacingGame.Effects;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Roadside;

namespace RacingGame.Sound;

/// <summary>Lets the scene be heard from the camera.</summary>
internal sealed class GameSounds : IDisposable
{
    // The air around the camera has no place, so the distance does not matter.
    private const float WindDistance = 1f;

    // How loud a car that knocks over an object or breaks a guardrail crashes.
    private const float KnockOverStrength = 0.35f;
    private const float BreakStrength = 1f;
    private const float BurstStrength = 0.8f;

    // A knocked over object belongs to the car within this distance in meters.
    private const float KnockOverReach = 4f;

    // Glass and wood break at full volume up to the first distance in meters, and nobody hears them from the second on.
    private const float DebrisDistance = 10f;
    private const float MaxDebrisDistance = 120f;
    private const float LampGlassStrength = 0.35f;

    // The gate is heard at full volume up to this distance in meters. It opens and closes at this speed in 1/s.
    private const float GateDistance = 8f;
    private const float FullGateSpeed = 1f;

    // A camera that moves faster in m/s has jumped to another place, which must not shift the pitch.
    private const float MaxCameraSpeed = 200f;

    // OpenAL cannot stop the time.
    private const float MinPitch = 0.05f;

    private readonly AudioDevice device;
    private readonly CarSound[] cars;
    private readonly TrafficSound[] traffic;
    private readonly PoliceSound[] police;
    private readonly RadioSynthesizer radio = new();
    private readonly Voice radioVoice;
    private readonly Voice workshopVoice;
    private readonly DebrisSynthesizer debris = new();
    private readonly Voice debrisVoice;
    private WorldPosition debrisPosition;
    private readonly GateSynthesizer gate = new();
    private readonly Voice gateVoice;
    private readonly EntranceSynthesizer entrance = new();
    private readonly Voice entranceVoice;
    private BossEntrance? previousEntrance;
    private bool hasMaraStopped;
    private float previousGateOpening;
    private bool wasRoadBlockAnnounced;
    private bool hadFlatTires;
    private readonly WindSynthesizer wind = new();
    private readonly Voice windVoice;
    private SoundSettings settings;
    private float playerVolume = 1f;
    private WorldPosition previousCameraPosition;

    /// <param name="device">Plays the sounds. This object disposes it.</param>
    /// <param name="settings">How everything sounds.</param>
    /// <param name="scene">Its cars that drive are heard. Other scenes must have as many cars.</param>
    public GameSounds(AudioDevice device, SoundSettings settings, GameScene scene)
    {
        this.device = device;
        this.settings = settings;
        device.Volume = settings.Volume;
        windVoice = device.AddVoice(wind, WindDistance);
        radioVoice = device.AddVoice(radio, WindDistance);
        workshopVoice = device.AddVoice(WorkshopMenu, WindDistance);
        gateVoice = device.AddVoice(gate, GateDistance);
        debrisVoice = device.AddVoice(debris, DebrisDistance);
        entranceVoice = device.AddVoice(entrance, WindDistance);
        cars = new CarSound[scene.Exhausts.Length];

        for (var i = 0; i < cars.Length; i++)
        {
            cars[i] = new CarSound(device, GetEngineTone(i), scene.World.Vehicles[i].EngineSpeed);
        }

        traffic = new TrafficSound[scene.TrafficCars.Length];

        for (var i = 0; i < traffic.Length; i++)
        {
            traffic[i] = new TrafficSound(device, settings.GetTrafficTone(), scene.TrafficCars[i].EngineSpeed);
        }

        police = new PoliceSound[scene.PoliceCars.Length];

        for (var i = 0; i < police.Length; i++)
        {
            police[i] = new PoliceSound(
                device, settings.GetOpponentTone(), scene.PoliceCars[i].Vehicle.EngineSpeed);
        }
    }

    /// <summary>The sounds of the menu in the workshop.</summary>
    public WorkshopSynthesizer WorkshopMenu { get; } = new();

    /// <summary>Can be replaced at any time.</summary>
    public SoundSettings Settings
    {
        set
        {
            settings = value;
            UpdateVolume();

            for (var i = 0; i < cars.Length; i++)
            {
                cars[i].EngineTone = GetEngineTone(i);
            }

            foreach (var car in traffic)
            {
                car.EngineTone = value.GetTrafficTone();
            }

            foreach (var car in police)
            {
                car.EngineTone = value.GetOpponentTone();
            }
        }
    }

    /// <summary>The loudness from 0 to 1 that the player has chosen, in addition to the settings.</summary>
    public float PlayerVolume
    {
        set
        {
            playerVolume = value;
            UpdateVolume();
        }
    }

    /// <summary>Must be called after every step of the simulation.</summary>
    public void Step(GameScene scene)
    {
        var isRoadBlockAnnounced = scene.Police is { HasNewRoadBlock: true };

        if (isRoadBlockAnnounced && !wasRoadBlockAnnounced)
        {
            radio.Call();
        }

        wasRoadBlockAnnounced = isRoadBlockAnnounced;
        var hasFlatTires = scene.Police is { HasFlatTires: true };

        if (hasFlatTires && !hadFlatTires)
        {
            cars[GameScene.PlayerIndex].Strike(BurstStrength);
        }

        hadFlatTires = hasFlatTires;
        StepEntrance(scene.Boss?.Entrance);

        for (var i = 0; i < cars.Length; i++)
        {
            cars[i].Step(scene.World.Vehicles[i], scene.Exhausts[i]);
        }

        foreach (ref readonly var impact in scene.World.Breaks)
        {
            // Parked cars can be pushed through a guardrail too.
            if (impact.BodyIndex < cars.Length)
            {
                cars[impact.BodyIndex].Strike(BreakStrength);
            }
        }

        foreach (ref readonly var impact in scene.World.KnockOvers)
        {
            for (var i = 0; i < cars.Length; i++)
            {
                if ((scene.World.Vehicles[i].Body.Pose.Position - impact.Position).Length() < KnockOverReach)
                {
                    cars[i].Strike(KnockOverStrength);
                }
            }

            StepDebris(scene, impact);
        }
    }

    /// <summary>Must be called once for each frame.</summary>
    /// <param name="scene">What is heard.</param>
    /// <param name="tireSettings">When the tires start to slide audibly.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <param name="camera">The listener.</param>
    /// <param name="realTime">The time since the last frame in seconds.</param>
    /// <param name="gameTime">The time that has passed in the game. Slow motion makes all sounds deeper.</param>
    public void Update(
        GameScene scene,
        TireEffectSettings tireSettings,
        float interpolationAmount,
        in Pose camera,
        float realTime,
        float gameTime)
    {
        var cameraVelocity = GetCameraVelocity(camera.Position, gameTime);
        var toCamera = Quaternion.Conjugate(camera.Orientation);
        var pitch = realTime > 0f ? Math.Clamp(gameTime / realTime, MinPitch, 1f) : 1f;

        for (var i = 0; i < cars.Length; i++)
        {
            var vehicle = scene.World.Vehicles[i];
            var position = vehicle.GetInterpolatedPose(interpolationAmount).Position - camera.Position;
            cars[i].Update(
                vehicle,
                scene.Exhausts[i],
                tireSettings,
                settings,
                Vector3.Transform(position, toCamera),
                Vector3.Transform(vehicle.Body.LinearVelocity - cameraVelocity, toCamera),
                pitch);
        }

        for (var i = 0; i < traffic.Length; i++)
        {
            var vehicle = scene.TrafficCars[i];
            var position = vehicle.GetInterpolatedPose(interpolationAmount).Position - camera.Position;
            traffic[i].Update(
                vehicle,
                settings,
                Vector3.Transform(position, toCamera),
                Vector3.Transform(vehicle.Body.LinearVelocity - cameraVelocity, toCamera),
                pitch);
        }

        for (var i = 0; i < police.Length; i++)
        {
            var car = scene.PoliceCars[i];
            var position = car.Vehicle.GetInterpolatedPose(interpolationAmount).Position - camera.Position;
            police[i].Update(
                car,
                settings,
                Vector3.Transform(position, toCamera),
                Vector3.Transform(car.Vehicle.Body.LinearVelocity - cameraVelocity, toCamera),
                pitch);
        }

        wind.Speed = cameraVelocity.Length();
        windVoice.Place(Vector3.Zero, Vector3.Zero, settings.WindVolume, pitch);
        radioVoice.Place(Vector3.Zero, Vector3.Zero, settings.RadioVolume, pitch);
        workshopVoice.Place(Vector3.Zero, Vector3.Zero, settings.WorkshopVolume, pitch);

        entranceVoice.Place(Vector3.Zero, Vector3.Zero, settings.EntranceVolume, pitch);
        debrisVoice.Place(
            Vector3.Transform(debrisPosition - camera.Position, toCamera), Vector3.Zero, settings.ImpactVolume, pitch);

        if (scene.Night != null)
        {
            UpdateGate(scene.Night.Hideout, camera.Position, toCamera, gameTime, pitch);
        }
    }

    /// <summary>Silences the game while it stands still.</summary>
    public void Mute()
    {
        windVoice.Mute();
        radioVoice.Mute();
        workshopVoice.Mute();
        gateVoice.Mute();
        debrisVoice.Mute();
        entranceVoice.Mute();

        foreach (var car in police)
        {
            car.Mute();
        }

        foreach (var car in cars)
        {
            car.Mute();
        }

        foreach (var car in traffic)
        {
            car.Mute();
        }
    }

    public void Dispose() => device.Dispose();

    private void StepDebris(GameScene scene, in KnockOver impact)
    {
        var kind = scene.World.Roadside[impact.Object].Kind;
        var glass = kind == RoadsideKind.ShelterWall ? 1f : LampHead.Exists(kind) ? LampGlassStrength : 0f;

        if ((glass == 0f && kind != RoadsideKind.SmallTree) ||
            (scene.Player.Body.Pose.Position - impact.Position).Length() > MaxDebrisDistance)
        {
            return;
        }

        // The latest one takes the sound along. Two at once are always close to each other.
        debrisPosition = impact.Position;

        if (glass > 0f)
        {
            debris.ShatterGlass(glass);
        }
        else
        {
            debris.SnapWood(1f);
        }
    }

    private void StepEntrance(BossEntrance? current)
    {
        if (current == null)
        {
            if (previousEntrance != null)
            {
                entrance.Stop();
            }
        }
        else if (current != previousEntrance)
        {
            entrance.Rise(BossEntrance.StopTime);
            hasMaraStopped = false;
        }
        else if (!hasMaraStopped && current.Time >= BossEntrance.StopTime)
        {
            entrance.Strike();
            hasMaraStopped = true;
        }

        previousEntrance = current;
    }

    private void UpdateGate(
        Hideout hideout, WorldPosition camera, Quaternion toCamera, float gameTime, float pitch)
    {
        var change = MathF.Abs(hideout.GateOpening - previousGateOpening);
        previousGateOpening = hideout.GateOpening;
        gate.Movement = gameTime > 0f ? MathF.Min(change / gameTime / FullGateSpeed, 1f) : 0f;

        var pose = hideout.Pose;
        var place = pose.Position + Vector3.Transform(
            new Vector3(0f, Workshop.GateHeight, -Workshop.HalfDepth), pose.Orientation);
        gateVoice.Place(
            Vector3.Transform(place - camera, toCamera), Vector3.Zero, settings.WorkshopVolume, pitch);
    }

    private void UpdateVolume() => device.Volume = settings.Volume * playerVolume;

    private EngineTone GetEngineTone(int car) =>
        car == GameScene.PlayerIndex ? settings.GetPlayerTone() : settings.GetOpponentTone();

    private Vector3 GetCameraVelocity(WorldPosition position, float gameTime)
    {
        var movement = position - previousCameraPosition;
        previousCameraPosition = position;

        return movement.Length() < MaxCameraSpeed * gameTime ? movement / gameTime : Vector3.Zero;
    }
}
