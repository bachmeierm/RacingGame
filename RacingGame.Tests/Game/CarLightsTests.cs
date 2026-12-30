using System.Numerics;
using NUnit.Framework;
using RacingGame.Cars;
using RacingGame.Rendering;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class CarLightsTests
{
    [Test]
    public void HeadlightsShineAheadAndTaillightsBehindTheCar()
    {
        var scene = TestData.CreateScene();
        var toTheEast = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -MathF.PI / 2f);
        scene.Player.Reset(new Pose(new WorldPosition(100, 5, 20), toTheEast), Vector3.Zero);

        var lights = CreateLights(scene, new WorldPosition(100, 5, 20));

        Assert.That(lights[0].Direction.X, Is.GreaterThan(0.99f));
        Assert.That(lights[1].Direction.X, Is.LessThan(-0.99f));

        // Outside of the body, which would block the light otherwise.
        var halfLength = scene.Player.Settings.BodyLength / 2f;
        Assert.That(lights[0].Position.X, Is.GreaterThan(halfLength));
        Assert.That(lights[1].Position.X, Is.LessThan(-halfLength));
    }

    [Test]
    public void BrakingMakesTheTaillightsBrighter()
    {
        var scene = TestData.CreateScene();
        var before = CreateLights(scene, default)[1].Color.X;

        scene.Player.Input = new VehicleInput(Throttle: 0f, Brake: 1f, Steering: 0f);

        Assert.That(CreateLights(scene, default)[1].Color.X, Is.GreaterThan(before * 2f));
    }

    [Test]
    public void ParkedCarsAreDark()
    {
        var scene = TestData.CreateScene();
        Assert.That(scene.World.Vehicles.Length, Is.GreaterThan(1));

        Assert.That(CreateLights(scene, default), Has.Length.EqualTo(CarLights.Count));
    }

    [TestCase(0f, 0f, -1f)]
    [TestCase(90f, 1f, 0f)]
    [TestCase(270f, -1f, 0f)]
    public void TheMoonStandsInTheGivenDirection(float azimuthDegrees, float x, float z)
    {
        var settings = TestData.AtmosphereSettings with
        {
            MoonAzimuthDegrees = azimuthDegrees,
            MoonElevationDegrees = 30f
        };

        var direction = settings.GetAtmosphere().MoonDirection;

        var horizontal = MathF.Cos(MathF.PI / 6f);
        Assert.That(direction.X, Is.EqualTo(x * horizontal).Within(1e-5f));
        Assert.That(direction.Y, Is.EqualTo(0.5f).Within(1e-5f));
        Assert.That(direction.Z, Is.EqualTo(z * horizontal).Within(1e-5f));
    }

    [Test]
    public void TheUnderglowShinesOnTheStreetBelowTheCar()
    {
        var scene = TestData.CreateScene();
        var count = CreateLights(scene, default).Length;
        scene.PlayerLook = PlayerCarLook.Stock with { Style = CarStyle.Stock with { Underglow = 2 } };
        var lights = CreateLights(scene, default);

        Assert.That(lights, Has.Length.EqualTo(count + 1));
        Assert.That(
            lights.Count(light => light.Direction == -Vector3.UnitY && light.Color.X > light.Color.Y), Is.EqualTo(1));
    }

    private static SpotLight[] CreateLights(GameScene scene, WorldPosition origin) =>
        scene
            .CreateLights(TestData.AtmosphereSettings, GraphicsQuality.High, origin, interpolationAmount: 1f)
            .ToArray();
}
