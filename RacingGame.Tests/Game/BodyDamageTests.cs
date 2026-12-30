using System.Numerics;
using NUnit.Framework;
using RacingGame.Cars;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class BodyDamageTests
{
    private const int StepsPerSecond = 240;
    private const int Player = GameScene.PlayerIndex;
    private const int Other = 1;

    // Both cars drive towards this wall at -Z.
    private static readonly StaticBox Wall = new(
        new Pose(new WorldPosition(0, 2, -20), Quaternion.Identity), new Vector3(20f, 2f, 1f));

    [Test]
    public void AWallPushesTheFrontIn()
    {
        var damage = Crash(speedKmh: 100f, out _);
        var dent = GetDeepest(damage[Player]);
        Assert.That(dent.Position.Z, Is.LessThan(-1.5f));
        Assert.That(dent.Push.Z, Is.InRange(0.15f, 0.41f));
        Assert.That(MathF.Abs(dent.Push.X), Is.LessThan(dent.Push.Z));
    }

    [Test]
    public void ASlowTouchLeavesNoDeepDent()
    {
        var damage = Crash(speedKmh: 10f, out _);
        Assert.That(GetDeepest(damage[Player]).Push.Length(), Is.LessThan(0.06f));
    }

    [Test]
    public void OnlyThePlayerKeepsTheDentsAtAnotherPlace()
    {
        var damage = Crash(speedKmh: 100f, out var world);
        Assert.That(damage[Other], Is.Not.EqualTo(default(CarDents)));

        foreach (var vehicle in world.Vehicles)
        {
            var pose = vehicle.Body.Pose;
            vehicle.Reset(pose with { Position = pose.Position + Vector3.UnitZ * 30f }, Vector3.Zero);
        }

        world.Step();
        damage.Step(world.Vehicles);
        Assert.That(damage[Other], Is.EqualTo(default(CarDents)));
        Assert.That(damage[Player], Is.Not.EqualTo(default(CarDents)));

        damage.Repair(Player);
        Assert.That(damage[Player], Is.EqualTo(default(CarDents)));
    }

    [Test]
    public void AStepDoesNotAllocate()
    {
        Crash(speedKmh: 100f, out _);
        var world = CreateWorld(speedKmh: 100f);
        var damage = new BodyDamage(world.Vehicles.Length);
        var before = Allocations.StartMeasuring();

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            world.Step();
            damage.Step(world.Vehicles);
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        Assert.That(damage[Player], Is.Not.EqualTo(default(CarDents)));
    }

    private static BodyDamage Crash(float speedKmh, out GameWorld world)
    {
        world = CreateWorld(speedKmh);
        var damage = new BodyDamage(world.Vehicles.Length);

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            foreach (var vehicle in world.Vehicles)
            {
                // Keeps slow cars rolling.
                vehicle.Input = new VehicleInput(Throttle: speedKmh < 20f ? 0.2f : 0f, Brake: 0f, Steering: 0f);
            }

            world.Step();
            damage.Step(world.Vehicles);
        }

        return damage;
    }

    private static GameWorld CreateWorld(float speedKmh) =>
        new([Wall], [CreateCar(x: -5f, speedKmh), CreateCar(x: 5f, speedKmh)], []);

    private static VehicleStart CreateCar(float x, float speedKmh) => new(
        TestData.CarSettings,
        new Pose(new WorldPosition(x, Vehicle.RecoveryHeight, -12), Quaternion.Identity),
        new Vector3(0f, 0f, speedKmh / -3.6f));

    private static CarDent GetDeepest(in CarDents dents)
    {
        CarDent[] all = [dents.First, dents.Second, dents.Third, dents.Fourth];

        return all.MaxBy(dent => dent.Push.Length());
    }
}
