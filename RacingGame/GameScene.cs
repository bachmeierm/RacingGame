using System.Numerics;
using RacingGame.Cars;
using RacingGame.Effects;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>The simulated world and how everything except the road, the terrain and nature looks.</summary>
internal sealed class GameScene
{
    /// <summary>The index of the player in the vehicles of the world.</summary>
    public const int PlayerIndex = 0;

    private const int OpponentIndex = 1;

    private static readonly Vector3 PylonColor = new(0.9f, 0.08f, 0.25f);
    private static readonly Vector3 PlayerColor = new(0.02f, 0.13f, 0.5f);
    private static readonly Vector3 OpponentColor = new(0.38f, 0.015f, 0.02f);
    private static readonly Vector3 ParkedCarColor = new(0.45f, 0.45f, 0.5f);

    private readonly Road road;
    private readonly SceneObjects objects;
    private readonly RoadsideView roadsideView;
    private readonly SpotLight[] lights;
    private readonly int litCarCount;
    private readonly Exhaust[] exhausts;
    private readonly ParticleInstance[] flames;
    private BoxInstance[] instances = [];
    private BoxInstance[] railBeams = [];

    // The guardrails of an edited road that is not part of the world yet.
    private RailPart[]? previewedRails;

    /// <param name="carSettings">How all cars drive.</param>
    /// <param name="barrierSettings">What guardrails withstand.</param>
    /// <param name="road">The road, already cut into the terrain.</param>
    /// <param name="terrain">The landscape.</param>
    /// <param name="objects">What else there is.</param>
    /// <param name="roadside">What stands beside the road.</param>
    /// <param name="nature">The plants and rocks. This class only makes them solid.</param>
    /// <param name="streets">The streets of the city, or null without one.</param>
    /// <param name="buildings">The buildings of the city.</param>
    /// <param name="playerStart">Where the player starts.</param>
    /// <param name="exhaustSettings">The flames of the cars that drive.</param>
    /// <param name="opponentSettings">How the opponent drives, or null if there is none.</param>
    /// <param name="duelSettings">The rules of a duel, only needed with an opponent.</param>
    /// <param name="torchSettings">The torches at start and finish of a duel, only needed with an opponent.</param>
    public GameScene(
        VehicleSettings carSettings,
        BarrierSettings barrierSettings,
        Road road,
        HeightField terrain,
        SceneObjects objects,
        ReadOnlySpan<StandingObject> roadside,
        ReadOnlySpan<PlacedNature> nature,
        StreetNetwork? streets,
        ReadOnlySpan<Building> buildings,
        Pose playerStart,
        ExhaustSettings exhaustSettings,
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
            [
                RoadProfile.CreateCollision(road),
                .. CreateCityCollision(streets, buildings),
                .. objects.Collisions,
                .. NatureCollision.Create(nature)
            ],
            terrain,
            BreakableRails.CreateParts(road),
            barrierSettings,
            roadside);
        roadsideView = new RoadsideView(World);
        litCarCount = opponentSettings == null ? 1 : 2;
        lights = new SpotLight[litCarCount * (CarLights.Count + 1) + Torches.Count + RoadsideView.MaxLights];
        exhausts = new Exhaust[litCarCount];
        flames = new ParticleInstance[litCarCount * Exhaust.MaxFlameCount];

        for (var i = 0; i < litCarCount; i++)
        {
            exhausts[i] = new Exhaust(World.Vehicles[i], exhaustSettings);
        }

        if (opponentSettings != null)
        {
            ArgumentNullException.ThrowIfNull(duelSettings);
            ArgumentNullException.ThrowIfNull(torchSettings);
            Race = new Race(road, World, Player, World.Vehicles[OpponentIndex], opponentSettings, duelSettings);
            Torches = new Torches(road, Race, torchSettings);
        }

        ResizeInstances(World.RailParts);
    }

    public GameWorld World { get; }

    /// <summary>The race against the opponent, or null if there is none.</summary>
    public Race? Race { get; }

    /// <summary>The torches of the race, or null if there is none.</summary>
    public Torches? Torches { get; }

    /// <summary>Can be replaced at any time.</summary>
    public ExhaustSettings ExhaustSettings
    {
        set
        {
            foreach (var exhaust in exhausts)
            {
                exhaust.Settings = value;
            }
        }
    }

    /// <summary>The exhausts of the cars that drive, which are the first vehicles of the world.</summary>
    public ReadOnlySpan<Exhaust> Exhausts => exhausts;

    public Vehicle Player => World.Vehicles[PlayerIndex];

    /// <param name="index">The index in the vehicles of the world.</param>
    public CarLook GetCarLook(int index)
    {
        if (index == PlayerIndex)
        {
            return new CarLook(CarModel.Player, PlayerColor, HasLights(index));
        }

        return index == OpponentIndex && Race != null
            ? new CarLook(CarModel.Rival, OpponentColor, HasLights(index))
            : new CarLook(CarModel.Player, ParkedCarColor, HasLights(index));
    }

    private static List<TriangleMesh> CreateCityCollision(StreetNetwork? streets, ReadOnlySpan<Building> buildings)
    {
        var result = new List<TriangleMesh>();

        if (streets != null)
        {
            result.Add(streets.CreateCollision());
        }

        if (BuildingCollision.Create(buildings) is { } collision)
        {
            result.Add(collision);
        }

        return result;
    }

    /// <summary>Advances the world by one step.</summary>
    public void Step()
    {
        Race?.Update();
        World.Step();
    }

    /// <summary>Lets the cars backfire. Must be called after every step.</summary>
    /// <param name="particles">Receives the sparks.</param>
    public void StepExhausts(ParticleSystem particles)
    {
        foreach (var exhaust in exhausts)
        {
            exhaust.Step(particles);
        }
    }

    /// <summary>
    /// Puts the player back on the road where they left it, facing its end. Away from the road, the car only gets back
    /// on its wheels. The opponent waits next to this place again and the track is restored, except in a round of a
    /// duel.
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
            World.RestoreTrack();
        }

        return true;
    }

    /// <summary>Shows an intact track instead of guardrails and objects in the world. Allocates memory.</summary>
    public void PreviewTrack(Road road, StandingObject[] roadside)
    {
        previewedRails = BreakableRails.CreateParts(road);
        roadsideView.Preview(roadside);
        ResizeInstances(previewedRails);
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>
    /// The boxes relative to the camera, including the posts of breakable guardrails. Only valid until the next call.
    /// </returns>
    public ReadOnlySpan<BoxInstance> CreateInstances(WorldPosition cameraPosition, float interpolationAmount)
    {
        for (var i = 0; i < objects.Boxes.Length; i++)
        {
            ref readonly var box = ref objects.Boxes[i];
            instances[i] = CreateInstance(box.Pose, box.HalfSize, objects.BoxColors[i], cameraPosition);
        }

        var next = objects.Boxes.Length;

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

        next += roadsideView.WriteInstances(cameraPosition, interpolationAmount, instances.AsSpan(next));
        next += AddRailParts(arePosts: true, cameraPosition, interpolationAmount, instances.AsSpan(next));

        return instances.AsSpan(0, next);
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>
    /// The beams of the breakable guardrails relative to the camera. Only valid until the next call.
    /// </returns>
    public ReadOnlySpan<BoxInstance> CreateRailBeams(WorldPosition cameraPosition, float interpolationAmount) =>
        railBeams.AsSpan(0, AddRailParts(arePosts: false, cameraPosition, interpolationAmount, railBeams));

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>The flames of the exhausts relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<ParticleInstance> CreateFlames(WorldPosition cameraPosition, float interpolationAmount)
    {
        var count = 0;

        foreach (var exhaust in exhausts)
        {
            count += exhaust.WriteFlames(cameraPosition, interpolationAmount, flames.AsSpan(count));
        }

        return flames.AsSpan(0, count);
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

        foreach (var exhaust in exhausts)
        {
            if (exhaust.TryGetLight(cameraPosition, interpolationAmount, out var light))
            {
                lights[count++] = light;
            }
        }

        count += Torches?.WriteLights(cameraPosition, lights.AsSpan(count)) ?? 0;
        count += roadsideView.WriteLights(settings, cameraPosition, lights.AsSpan(count));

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

    /// <summary>Adds either the posts or the beams of the breakable guardrails, no matter whether broken.</summary>
    /// <returns>Their number.</returns>
    private int AddRailParts(
        bool arePosts,
        WorldPosition cameraPosition,
        float interpolationAmount,
        Span<BoxInstance> target)
    {
        var count = 0;

        foreach (ref readonly var part in previewedRails ?? World.RailParts)
        {
            if (part.IsPost == arePosts && (previewedRails != null || !World.IsBroken(part)))
            {
                target[count++] = RailBoxes.CreateInstance(part, part.Pose, cameraPosition);
            }
        }

        for (var i = 0; previewedRails == null && i < World.Fragments.Length; i++)
        {
            ref readonly var fragment = ref World.Fragments[i];

            if (fragment.Kind != FragmentKind.RailPart)
            {
                continue;
            }

            ref readonly var part = ref World.RailParts[fragment.Index];

            if (part.IsPost == arePosts)
            {
                var pose = World.GetInterpolatedFragmentPose(i, interpolationAmount);
                target[count++] = RailBoxes.CreateInstance(part, pose, cameraPosition);
            }
        }

        return count;
    }

    private void ResizeInstances(ReadOnlySpan<RailPart> railParts)
    {
        var postCount = 0;

        foreach (ref readonly var part in railParts)
        {
            postCount += part.IsPost ? 1 : 0;
        }

        // Fragments stay in the world after their guardrail was restored, so they need their own room.
        railBeams = new BoxInstance[railParts.Length - postCount + GameWorld.MaxFragmentCount];
        instances = new BoxInstance[
            objects.Boxes.Length + World.Props.Length +
            (Torches == null ? 0 : Torches.Count) + roadsideView.InstanceCapacity + postCount +
            GameWorld.MaxFragmentCount];
    }

    private static BoxInstance CreateInstance(in Pose pose, Vector3 halfSize, Vector3 color, WorldPosition origin) =>
        new(pose.Position - origin, pose.Orientation, halfSize, color);
}
