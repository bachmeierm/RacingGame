using System.Numerics;
using ImGuiNET;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class SpeedometerTests
{
    private static readonly Vector2 WindowSize = new(2560f, 1440f);

    [SetUp]
    public void SetUp()
    {
        ImGui.CreateContext();
        var io = ImGui.GetIO();
        io.DisplaySize = WindowSize;
        io.DeltaTime = 1f / 60f;
        io.Fonts.AddFontDefault();
        io.Fonts.GetTexDataAsRGBA32(out IntPtr _, out _, out _);
    }

    [TearDown]
    public void TearDown()
    {
        ImGui.DestroyContext();
    }

    [TestCase(-20f, false)]
    [TestCase(0f, false)]
    [TestCase(200f, false)]
    [TestCase(200f, true)]
    public void EverythingIsShownInsideOfTheWindowWithoutAllocations(float speedKmh, bool boosts)
    {
        var settings = TestData.CarSettings with { BoostFromSpeed = 1f };
        var pose = new Pose(new WorldPosition(0, 0.4975, 0), Quaternion.Identity);
        var velocity = new Vector3(0f, 0f, -speedKmh / 3.6f);
        var world = new GameWorld([], [new VehicleStart(settings, pose, velocity)], []);
        var car = world.Vehicles[0];
        Simulate(world, seconds: 1f);
        car.Input = new VehicleInput(Throttle: 0f, Brake: 0f, Steering: 0f, Boost: boosts);
        Simulate(world, seconds: 0.1f);
        Assert.That(car.IsBoosting, Is.EqualTo(boosts));

        AssertShown(new Speedometer(), car);

        var vertices = ImGui.GetDrawData().CmdLists[0].VtxBuffer;
        Assert.That(vertices.Size, Is.GreaterThan(500));

        for (var i = 0; i < vertices.Size; i++)
        {
            Assert.That(vertices[i].pos.X, Is.InRange(WindowSize.X / 2f, WindowSize.X));
            Assert.That(vertices[i].pos.Y, Is.InRange(WindowSize.Y / 2f, WindowSize.Y));
        }
    }

    /// <summary>ImGui creates far too many points for very short arcs, which exceeds the memory of a frame.</summary>
    [Test]
    public void TheFirstBitsOfBoostNeedFewVertices()
    {
        var settings = TestData.CarSettings with { BoostFromSpeed = 0.002f };
        var pose = new Pose(new WorldPosition(0, 0.4975, 0), Quaternion.Identity);
        var start = new VehicleStart(settings, pose, new Vector3(0f, 0f, -70f));
        var world = new GameWorld([], [start], []);
        var speedometer = new Speedometer();

        for (var i = 0; i < 240; i++)
        {
            world.Step();

            // With too many vertices, ImGui would end the process while it renders.
            ImGui.NewFrame();
            speedometer.Draw(WindowSize, world.Vehicles[0]);
            Assert.That(ImGui.GetBackgroundDrawList().VtxBuffer.Size, Is.LessThan(10_000));
            ImGui.Render();
        }

        Assert.That(world.Vehicles[0].BoostAmount, Is.InRange(0.0005f, 0.01f));
    }

    private static void Simulate(GameWorld world, float seconds)
    {
        for (var i = 0; i < seconds / PhysicsWorld.TimeStep; i++)
        {
            world.Step();
        }
    }

    private static void AssertShown(Speedometer speedometer, Vehicle car)
    {
        // The first frame may allocate in the runtime.
        Draw(speedometer, car);
        var allocated = Allocations.StartMeasuring();
        Draw(speedometer, car);
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
    }

    private static void Draw(Speedometer speedometer, Vehicle car)
    {
        ImGui.NewFrame();
        speedometer.Draw(WindowSize, car);
        ImGui.Render();
    }
}
