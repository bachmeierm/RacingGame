using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation.Roads;

namespace RacingGame.Tests.Game;

public sealed class GameSceneTests
{
    // Two sides with 100 m and two rows of parts with a length of 1 m.
    private const int RailPartCount = 400;

    [Test]
    public void EveryPartOfAGuardrailIsShownExactlyOnce()
    {
        var road = CreateRoad(RoadBarrier.BreakableGuardrail);
        var scene = CreateScene(road);
        var before = scene.CreateInstances(default, 1f).Length;
        Assert.That(scene.World.RailParts.Length, Is.EqualTo(RailPartCount));

        scene.Player.Reset(road.Samples[50].GetPose(height: 0.5f), new Vector3(20f, 0f, -20f));

        for (var i = 0; i < 120; i++)
        {
            scene.World.Step();
        }

        Assert.That(scene.World.FragmentCount, Is.Positive);
        var allocated = Allocations.StartMeasuring();
        var after = scene.CreateInstances(default, 1f).Length;
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
        Assert.That(after, Is.EqualTo(before));
    }

    [Test]
    public void ThePreviewReplacesTheGuardrailsOfTheWorld()
    {
        var scene = CreateScene(CreateRoad(RoadBarrier.BreakableGuardrail));
        var before = scene.CreateInstances(default, 1f).Length;

        scene.PreviewGuardrails(CreateRoad(RoadBarrier.Guardrail));

        Assert.That(scene.CreateInstances(default, 1f).Length, Is.EqualTo(before - RailPartCount));
    }

    private static Road CreateRoad(RoadBarrier barrier)
    {
        var side = new RoadSide(RoadShoulder.Hatched, ShoulderWidth: 0f, barrier, SlopeWidth: 10f);
        var start = new RoadPoint(0, 20, 0, Width: 8f, BankDegrees: 0f, side, side);

        return new Road([start, start with { Z = -100 }]);
    }

    private static GameScene CreateScene(Road road) => new(
        TestData.CarSettings,
        TestData.BarrierSettings,
        road,
        TestData.Terrain,
        new SceneObjects(),
        road.Samples[5].GetPose(height: 0.5f));
}
