using System.Numerics;
using RacingGame.Effects;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>The simulated world and how everything except the meshes of road and terrain looks.</summary>
internal sealed class GameScene
{
    /// <summary>The index of the player in the vehicles of the world.</summary>
    public const int PlayerIndex = 0;

    private const int OpponentIndex = 1;

    private static readonly Vector3 PylonColor = new(0.9f, 0.08f, 0.25f);
    private static readonly Vector3 PlayerColor = new(0.05f, 0.25f, 0.8f);
    private static readonly Vector3 OpponentColor = new(0.55f, 0.03f, 0.04f);
    private static readonly Vector3 ParkedCarColor = new(0.45f, 0.45f, 0.5f);

    private readonly Road road;
    private readonly SceneObjects objects;
    private readonly SpotLight[] lights;
    private readonly int litCarCount;
    private BoxInstance[] instances = [];

    // The guardrails of an edited road that is not part of the world yet.
    private RailPart[]? previewedRails;

    /// <param name="carSettings">How all cars drive.</param>
    /// <param name="barrierSettings">What guardrails withstand.</param>
    /// <param name="road">The road, already cut into the terrain.</param>
    /// <param name="terrain">The landscape.</param>
    /// <param name="objects">What else there is.</param>
    /// <param name="playerStart">Where the player starts.</param>
    /// <param name="opponentSettings">How the opponent drives, or null if there is none.</param>
    /// <param name="duelSettings">The rules of a duel, only needed with an opponent.</param>
    /// <param name="torchSettings">The torches at start and finish of a duel, only needed with an opponent.</param>
    public GameScene(
        VehicleSettings carSettings,
        BarrierSettings barrierSettings,
        Road road,
        HeightField terrain,
        SceneObjects objects,
        Pose playerStart,
        DriverSettings? opponentSettings = null,
        DuelSettings? duelSettings = null,
        TorchSettings? torchSettings = null)
    {
        this.road = road;
        this.objects = objects;

        VehicleStart[] cars =
        [
            new VehicleStart(carSettings, playerStart, Vector3.Zero),
            .. opponentSettings == null ? [] : GetOpponentStart(carSettings, road, playerStart),
            .. objects.ParkedCars.Select(pose => new VehicleStart(carSettings, pose, Vector3.Zero))
        ];

        World = new GameWorld(
            objects.Boxes,
            cars,
            objects.Pylons,
            [RoadProfile.CreateCollision(road), .. objects.Collisions],
            terrain,
            BreakableRails.CreateParts(road),
            barrierSettings);
        litCarCount = opponentSettings == null ? 1 : 2;
        lights = new SpotLight[litCarCount * CarLights.Count + Torches.Count];

        if (opponentSettings != null)
        {
            ArgumentNullException.ThrowIfNull(duelSettings);
            ArgumentNullException.ThrowIfNull(torchSettings);
            Race = new Race(road, World, Player, World.Vehicles[OpponentIndex], opponentSettings, duelSettings);
            Torches = new Torches(road, Race, torchSettings);
        }

        ResizeInstances(World.RailParts.Length);
    }

    public GameWorld World { get; }

    /// <summary>The race against the opponent, or null if there is none.</summary>
    public Race? Race { get; }

    /// <summary>The torches of the race, or null if there is none.</summary>
    public Torches? Torches { get; }

    public Vehicle Player => World.Vehicles[PlayerIndex];

    /// <summary>Advances the world by one step.</summary>
    public void Step()
    {
        Race?.Update();
        World.Step();
    }

    /// <summary>
    /// Puts the player back on the road where they left it, facing its end. Away from the road, the car only gets back
    /// on its wheels. The opponent waits next to this place again and all guardrails are repaired, except in a round of
    /// a duel.
    /// </summary>
    /// <returns>False if the player must not recover now.</returns>
    public bool TryRecoverPlayer()
    {
        if (Race is { CanRecover: false })
        {
            return false;
        }

        var position = Player.LastFirmPosition;
        var closestIndex = road.FindClosestSample(position);
        ref readonly var closest = ref road.Samples[closestIndex];

        if (closest.IsOnSurface(position))
        {
            Player.Reset(closest.GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        }
        else
        {
            Player.Recover();
        }

        if (Race != null)
        {
            Race.OnPlayerRecovered(closestIndex);
        }
        else
        {
            World.RestoreGuardrails();
        }

        return true;
    }

    /// <summary>Shows the intact guardrails of another road instead of those in the world. Allocates memory.</summary>
    public void PreviewGuardrails(Road road)
    {
        previewedRails = BreakableRails.CreateParts(road);
        ResizeInstances(previewedRails.Length);
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>The boxes relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<BoxInstance> CreateInstances(WorldPosition cameraPosition, float interpolationAmount)
    {
        for (var i = 0; i < objects.Boxes.Length; i++)
        {
            ref readonly var box = ref objects.Boxes[i];
            instances[i] = CreateInstance(box.Pose, box.HalfSize, objects.BoxColors[i], cameraPosition);
        }

        var next = objects.Boxes.Length;

        for (var i = 0; i < World.Vehicles.Length; i++)
        {
            var color = GetCarColor(i);
            var car = instances.AsSpan(next, TestCar.InstanceCount);
            TestCar.WriteInstances(World.Vehicles[i], color, HasLights(i), cameraPosition, interpolationAmount, car);
            next += TestCar.InstanceCount;
        }

        for (var i = 0; i < World.Props.Length; i++)
        {
            var pose = World.GetInterpolatedPropPose(i, interpolationAmount);
            instances[next++] = CreateInstance(pose, SceneObjects.PylonHalfSize, PylonColor, cameraPosition);
        }

        if (Torches != null)
        {
            Torches.WriteInstances(cameraPosition, instances.AsSpan(next, Torches.Count));
            next += Torches.Count;
        }

        if (previewedRails != null)
        {
            foreach (ref readonly var part in previewedRails.AsSpan())
            {
                instances[next++] = RailBoxes.CreateInstance(part, part.Pose, cameraPosition);
            }
        }
        else
        {
            AddGuardrails(cameraPosition, interpolationAmount, ref next);
        }

        return instances.AsSpan(0, next);
    }

    /// <param name="settings">How bright the lights are.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>
    /// The lights relative to the camera, those of the player first. Only valid until the next call.
    /// </returns>
    public ReadOnlySpan<SpotLight> CreateLights(
        AtmosphereSettings settings,
        WorldPosition cameraPosition,
        float interpolationAmount)
    {
        for (var i = 0; HasLights(i); i++)
        {
            var target = lights.AsSpan(i * CarLights.Count, CarLights.Count);
            CarLights.Write(World.Vehicles[i], settings, cameraPosition, interpolationAmount, target);
        }

        var count = litCarCount * CarLights.Count;
        count += Torches?.WriteLights(cameraPosition, lights.AsSpan(count)) ?? 0;

        return lights.AsSpan(0, count);
    }

    private static VehicleStart[] GetOpponentStart(VehicleSettings settings, Road road, in Pose player) =>
        [
            new VehicleStart(
                settings,
                Race.GetOpponentPose(road, road.FindClosestSample(player.Position), isBehind: false),
                Vector3.Zero)
        ];

    /// <summary>Parked cars come after those that drive and are dark.</summary>
    private bool HasLights(int carIndex) => carIndex < litCarCount;

    private Vector3 GetCarColor(int index)
    {
        if (index == PlayerIndex)
        {
            return PlayerColor;
        }

        return index == OpponentIndex && Race != null ? OpponentColor : ParkedCarColor;
    }

    private void AddGuardrails(WorldPosition cameraPosition, float interpolationAmount, ref int next)
    {
        foreach (ref readonly var part in World.RailParts)
        {
            if (!World.IsBroken(part))
            {
                instances[next++] = RailBoxes.CreateInstance(part, part.Pose, cameraPosition);
            }
        }

        for (var i = 0; i < World.FragmentCount; i++)
        {
            var pose = World.GetInterpolatedFragmentPose(i, interpolationAmount);
            instances[next++] = RailBoxes.CreateInstance(World.GetFragmentPart(i), pose, cameraPosition);
        }
    }

    private void ResizeInstances(int railPartCount)
    {
        instances = new BoxInstance[
            objects.Boxes.Length + World.Vehicles.Length * TestCar.InstanceCount + World.Props.Length +
            (Torches == null ? 0 : Torches.Count) + railPartCount + GameWorld.MaxFragmentCount];
    }

    private static BoxInstance CreateInstance(in Pose pose, Vector3 halfSize, Vector3 color, WorldPosition origin) =>
        new(pose.Position - origin, pose.Orientation, halfSize, color);
}
