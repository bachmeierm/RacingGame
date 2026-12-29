using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Cars;

/// <summary>Shows the vehicles of the world as cars.</summary>
internal sealed class CarView
{
    private const int PartsPerCar = 1 + Vehicle.WheelCount;

    private static readonly Vector3 HeadlampGlow = new Vector3(1f, 0.92f, 0.78f) * 12f;
    private static readonly Vector3 TaillampGlow = new Vector3(1f, 0.03f, 0.02f) * 1.2f;

    private readonly int wheelShape;
    private readonly BodyShape[] bodyShapes;
    private readonly int[] patrolBeacons;
    private readonly int[] suvBeacons;
    private readonly CarInstance[] instances;

    /// <summary>Uploads all shapes, so only call this while loading.</summary>
    /// <param name="renderer">Draws the cars.</param>
    /// <param name="vehicleCapacity">The most vehicles that can be shown.</param>
    public CarView(Renderer renderer, int vehicleCapacity)
    {
        var wheel = WheelShape.Create();
        wheelShape = renderer.AddCarShape(wheel.Vertices, wheel.Indices, wheel.GlassIndexCount);
        bodyShapes = [.. Enum.GetValues<CarModel>().Select(GetDesign).Select(
            design => AddBody(renderer, CarBodyShape.Create(design), design))];
        patrolBeacons = AddBeacons(renderer, CarDesigns.Patrol);
        suvBeacons = AddBeacons(renderer, CarDesigns.Suv);
        instances = new CarInstance[vehicleCapacity * (PartsPerCar + PoliceBeacons.Count)];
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
                    scene, vehicles[i], scene.GetCarLook(i), cameraPosition, interpolationAmount);
            }
        }

        foreach (var vehicle in vehicles)
        {
            var radius = vehicle.Settings.WheelRadius / WheelShape.Radius;

            for (var wheel = 0; wheel < Vehicle.WheelCount && vehicle.IsActive; wheel++)
            {
                var pose = vehicle.GetInterpolatedWheelPose(wheel, interpolationAmount);
                instances[next++] = new CarInstance(
                    wheelShape,
                    pose.Position - cameraPosition,
                    pose.Orientation,
                    new Vector3(1f, radius, radius),
                    Color: Vector3.Zero,
                    HeadlampGlow: Vector3.Zero,
                    TaillampGlow: Vector3.Zero,
                    Surroundings: 0f);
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
                    PoliceBeacons.GetGlow(i, police),
                    TaillampGlow: Vector3.Zero,
                    Surroundings: 0f);
            }
        }

        return instances.AsSpan(0, next);
    }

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
        return new BodyShape(
            renderer.AddCarShape(shape.Vertices, shape.Indices, shape.GlassIndexCount), design.BodySize);
    }

    private CarInstance CreateBody(
        GameScene scene,
        Vehicle vehicle,
        in CarLook look,
        WorldPosition cameraPosition,
        float interpolationAmount)
    {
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
            look.HasLights ? HeadlampGlow : Vector3.Zero,
            look.HasLights ? taillampGlow : Vector3.Zero,
            surroundings);
    }

    private readonly record struct BodyShape(int Number, Vector3 Size);
}
