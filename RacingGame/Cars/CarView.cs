using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Cars;

/// <summary>Shows the vehicles of the world as cars.</summary>
internal sealed class CarView
{
    private const int PartsPerCar = 1 + Vehicle.WheelCount;

    // Hood, spoiler, engine, turbo and light strips.
    private const int MaxExtraPartsOfPlayer = 5;

    private const float MaxHoodAngle = 58f * MathF.PI / 180f;
    private const float UnderglowStripGlow = 5f;

    private static readonly Vector3 HeadlampGlow = new Vector3(1f, 0.92f, 0.78f) * 12f;
    private static readonly Vector3 TaillampGlow = new Vector3(1f, 0.03f, 0.02f) * 1.2f;

    private readonly int wheelShape;
    private readonly BodyShape[] bodyShapes;
    private readonly int playerBody;
    private readonly int[] playerRims;
    private readonly int[] spoilers;
    private readonly int[] hoods;
    private readonly int[] engines;
    private readonly int turbo;
    private readonly int underglow;
    private readonly int[] patrolBeacons;
    private readonly int[] suvBeacons;
    private readonly CarInstance[] instances;

    /// <summary>Uploads all shapes, so only call this while loading.</summary>
    /// <param name="renderer">Draws the cars.</param>
    /// <param name="vehicleCapacity">The most vehicles that can be shown.</param>
    public CarView(Renderer renderer, int vehicleCapacity)
    {
        wheelShape = Add(renderer, WheelShape.Create(RimDesign.Stock));
        bodyShapes = [.. Enum.GetValues<CarModel>().Select(GetDesign).Select(
            design => AddBody(renderer, CarBodyShape.Create(design), design))];
        patrolBeacons = AddBeacons(renderer, CarDesigns.Patrol);
        suvBeacons = AddBeacons(renderer, CarDesigns.Suv);
        playerBody = Add(renderer, PlayerCarParts.CreateBody());
        playerRims = [.. PlayerCarParts.Rims.Select(rim => Add(renderer, WheelShape.Create(rim)))];
        spoilers = [.. Enumerable.Range(0, PlayerCarParts.SpoilerCount).Skip(1).Select(
            index => Add(renderer, PlayerCarParts.CreateSpoiler(index)))];
        hoods = [.. Enumerable.Range(0, PlayerCarParts.HoodCount).Select(
            index => Add(renderer, PlayerCarParts.CreateHood(index)))];
        engines = [Add(renderer, EngineShape.CreateEngine(isTuned: false)),
            Add(renderer, EngineShape.CreateEngine(isTuned: true))];
        turbo = Add(renderer, EngineShape.CreateTurbo());
        underglow = Add(renderer, PlayerCarParts.CreateUnderglow());
        instances = new CarInstance[
            vehicleCapacity * (PartsPerCar + PoliceBeacons.Count) + MaxExtraPartsOfPlayer +
            GameWorld.MaxFragmentCount];
    }

    /// <param name="scene">The vehicles and their looks.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>The bodies, the wheels and the beacons of all active cars. Only valid until the next call.</returns>
    public ReadOnlySpan<CarInstance> CreateInstances(
        GameScene scene,
        WorldPosition cameraPosition,
        float interpolationAmount)
    {
        var vehicles = scene.World.Vehicles;
        var next = 0;

        for (var i = 0; i < vehicles.Length; i++)
        {
            if (vehicles[i].IsActive)
            {
                instances[next++] = CreateBody(
                    scene, i, scene.GetCarLook(i), cameraPosition, interpolationAmount);
            }
        }

        if (scene.Player.IsActive)
        {
            // The whole car above only gave its place and its paint.
            var body = instances[0] with { Shape = playerBody };
            instances[0] = body;
            next += WriteParts(scene.PlayerLook, body, instances.AsSpan(next));
        }

        for (var i = 0; i < vehicles.Length; i++)
        {
            var vehicle = vehicles[i];
            var dents = scene.BodyDamage[i];

            for (var wheel = 0; wheel < Vehicle.WheelCount && vehicle.IsActive; wheel++)
            {
                if (scene.HasLostWheel(i, wheel))
                {
                    continue;
                }

                var pose = vehicle.GetInterpolatedWheelPose(wheel, interpolationAmount);

                if (dents != default)
                {
                    pose = BentWheels.Bend(pose, vehicle.GetInterpolatedPose(interpolationAmount), dents);
                }

                instances[next++] = CreateWheel(scene, i, pose, cameraPosition);
            }
        }

        for (var i = 0; i < scene.World.Fragments.Length; i++)
        {
            ref readonly var fragment = ref scene.World.Fragments[i];

            if (fragment.Kind == FragmentKind.CarPart && CarDebris.IsWheel(fragment.Index))
            {
                instances[next++] = CreateWheel(
                    scene,
                    CarDebris.GetVehicle(fragment.Index),
                    scene.World.GetInterpolatedFragmentPose(i, interpolationAmount),
                    cameraPosition);
            }
        }

        foreach (var police in scene.PoliceCars)
        {
            var pose = police.Vehicle.GetInterpolatedPose(interpolationAmount);
            var beacons = police.IsSuv ? suvBeacons : patrolBeacons;
            var design = police.IsSuv ? CarDesigns.Suv : CarDesigns.Patrol;

            for (var i = 0; i < beacons.Length && police.Vehicle.IsActive; i++)
            {
                instances[next++] = new CarInstance(
                    beacons[i],
                    pose.Position - cameraPosition,
                    pose.Orientation,
                    police.Vehicle.Settings.BodySize / design.BodySize,
                    Color: Vector3.Zero,
                    Gloss: 1f,
                    PoliceBeacons.GetGlow(i, police),
                    TaillampGlow: Vector3.Zero,
                    Surroundings: 0f,
                    scene.BodyDamage[police.Vehicle.Index]);
            }
        }

        return instances.AsSpan(0, next);
    }

    private static int Add(Renderer renderer, CarShape shape) =>
        renderer.AddCarShape(shape.Vertices, shape.Indices, shape.GlassIndexCount);

    private static CarDesign GetDesign(CarModel model) => model switch
    {
        CarModel.Player => CarDesigns.Player,
        CarModel.Rival => CarDesigns.Rival,
        CarModel.Traffic => CarDesigns.Traffic,
        CarModel.Patrol => CarDesigns.Patrol,
        CarModel.Suv => CarDesigns.Suv,
        _ => throw new ArgumentOutOfRangeException(nameof(model), model, message: null)
    };

    private static int[] AddBeacons(Renderer renderer, CarDesign design) =>
    [
        AddBody(renderer, CarBodyShape.CreateBeacon(design, side: -1f), design).Number,
        AddBody(renderer, CarBodyShape.CreateBeacon(design, side: 1f), design).Number
    ];

    private static BodyShape AddBody(Renderer renderer, CarShape shape, CarDesign design)
    {
        return new BodyShape(Add(renderer, shape), design.BodySize);
    }

    /// <summary>Adds everything that the player can choose.</summary>
    /// <param name="look">What is mounted.</param>
    /// <param name="body">The body, whose place and paint the parts share.</param>
    /// <param name="parts">Receives them.</param>
    /// <returns>Their number.</returns>
    private int WriteParts(in PlayerCarLook look, in CarInstance body, Span<CarInstance> parts)
    {
        var count = 0;
        parts[count++] = OpenHood(body with { Shape = hoods[look.Style.Hood] }, look.HoodOpening);

        if (look.Style.Spoiler > 0)
        {
            parts[count++] = body with { Shape = spoilers[look.Style.Spoiler - 1] };
        }

        // Nobody can see them below a closed hood.
        if (look.HoodOpening > 0f)
        {
            parts[count++] = body with { Shape = engines[look.HasTunedEngine ? 1 : 0] };

            if (look.HasTurbo)
            {
                parts[count++] = body with { Shape = turbo };
            }
        }

        if (look.Style.Underglow > 0)
        {
            parts[count++] = body with
            {
                Shape = underglow,
                HeadlampGlow = PlayerCarParts.UnderglowColors[look.Style.Underglow] * UnderglowStripGlow
            };
        }

        return count;
    }

    /// <summary>Turns the hood around the line below the windshield.</summary>
    private static CarInstance OpenHood(in CarInstance hood, float opening)
    {
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitX, opening * MaxHoodAngle);
        var hinge = CarBodyShape.GetHinge(CarDesigns.Player) * hood.Scale;

        return hood with
        {
            Position = hood.Position + Vector3.Transform(hinge - Vector3.Transform(hinge, turn), hood.Rotation),
            Rotation = hood.Rotation * turn
        };
    }

    private CarInstance CreateWheel(GameScene scene, int vehicle, in Pose pose, WorldPosition cameraPosition)
    {
        var shape = vehicle == GameScene.PlayerIndex ? playerRims[scene.PlayerLook.Style.Rims] : wheelShape;
        var radius = scene.World.Vehicles[vehicle].Settings.WheelRadius / WheelShape.Radius;

        return new CarInstance(
            shape,
            pose.Position - cameraPosition,
            pose.Orientation,
            new Vector3(1f, radius, radius),
            Color: Vector3.Zero,
            Gloss: 1f,
            HeadlampGlow: Vector3.Zero,
            TaillampGlow: Vector3.Zero,
            Surroundings: 0f);
    }

    private CarInstance CreateBody(
        GameScene scene,
        int index,
        in CarLook look,
        WorldPosition cameraPosition,
        float interpolationAmount)
    {
        var vehicle = scene.World.Vehicles[index];
        var shape = bodyShapes[(int)look.Model];
        var pose = vehicle.GetInterpolatedPose(interpolationAmount);
        var surroundings = scene.Surroundings.Get(pose.Position);
        var taillampGlow = TaillampGlow * CarLights.GetTaillightFactor(vehicle);

        return new CarInstance(
            shape.Number,
            pose.Position - cameraPosition,
            pose.Orientation,
            vehicle.Settings.BodySize / shape.Size,
            look.Color,
            look.Gloss,
            look.HasLights ? HeadlampGlow : Vector3.Zero,
            look.HasLights ? taillampGlow : Vector3.Zero,
            surroundings,
            scene.BodyDamage[index]);
    }

    private readonly record struct BodyShape(int Number, Vector3 Size);
}
