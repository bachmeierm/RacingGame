using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class GameSceneTests
{
    // Two sides with 100 m, a beam every meter and a post every other one.
    private const int RailPartCount = 300;

    [Test]
    public void EveryPartOfAGuardrailIsShownExactlyOnce()
    {
        var road = CreateRoad(RoadBarrier.BreakableGuardrail);
        var scene = CreateScene(road);
        var before = CountInstances(scene);
        Assert.That(scene.World.RailParts.Length, Is.EqualTo(RailPartCount));

        scene.Player.Reset(road.Samples[50].GetPose(height: 0.5f), new Vector3(20f, 0f, -20f));

        for (var i = 0; i < 120; i++)
        {
            scene.World.Step();
        }

        Assert.That(scene.World.Fragments.Length, Is.Positive);
        var allocated = Allocations.StartMeasuring();
        var after = CountInstances(scene);
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
        Assert.That(after, Is.EqualTo(before));
    }

    [Test]
    public void BreakableGuardrailsHaveStripesInTwoColorsAndDoNotGlow()
    {
        var road = CreateRoad(RoadBarrier.BreakableGuardrail);

        foreach (var part in BreakableRails.CreateParts(road).Where(part => !part.IsPost))
        {
            var box = RailBoxes.CreateInstance(part, part.Pose, default);

            Assert.That(box.StripeColor, Is.Not.EqualTo(box.Color));
            Assert.That(box.Emission, Is.EqualTo(Vector3.Zero));
        }
    }

    [Test]
    public void TheRecoveredPlayerStandsOnTheRoadWhereTheyLeftItAndTheGuardrailIsRepaired()
    {
        var road = CreateRoad(RoadBarrier.BreakableGuardrail);
        var scene = CreateScene(road);

        // Lets the car touch the road first, like in the game.
        scene.Player.Reset(road.Samples[40].GetPose(height: 0.45f), new Vector3(20f, 0f, -20f));

        for (var i = 0; i < 480; i++)
        {
            scene.World.Step();
        }

        Assert.That(scene.World.Fragments.Length, Is.Positive);
        Assert.That(scene.Player.Body.Pose.Position.X, Is.GreaterThan(10));

        scene.TryRecoverPlayer();

        var position = scene.Player.Body.Pose.Position;
        Assert.That(position.X, Is.Zero.Within(0.001));
        Assert.That(position.Z, Is.InRange(-47, -39));
        Assert.That(Vector3.Transform(-Vector3.UnitZ, scene.Player.Body.Pose.Orientation).Z, Is.LessThan(-0.999f));
        Assert.That(scene.World.Fragments.Length, Is.Zero);
        Assert.That(scene.World.RailParts.ToArray().Any(part => scene.World.IsBroken(part)), Is.False);
    }

    [Test]
    public void AwayFromTheRoadThePlayerRecoversOnTheSpot()
    {
        var scene = CreateScene(CreateRoad(RoadBarrier.None));
        var upsideDown = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI);
        scene.Player.Reset(new Pose(new WorldPosition(60, 25, -50), upsideDown), Vector3.Zero);

        scene.TryRecoverPlayer();

        var pose = scene.Player.Body.Pose;
        Assert.That(pose.Position.X, Is.EqualTo(60).Within(0.001));
        Assert.That(Vector3.Transform(Vector3.UnitY, pose.Orientation).Y, Is.GreaterThan(0.999f));
    }

    [Test]
    public void TheOpponentWaitsAheadUntilThePlayerDrivesOffAndAgainAfterARecovery()
    {
        var road = CreateRoad(RoadBarrier.Guardrail);
        var scene = CreateScene(road, TestData.DriverSettings);
        var opponent = scene.World.Vehicles[1];
        var start = opponent.Body.Pose.Position;
        Assert.That(start.Z, Is.EqualTo(scene.Player.Body.Pose.Position.Z - 25).Within(0.1));

        Simulate(scene, steps: 240);
        Assert.That((opponent.Body.Pose.Position - start).Length(), Is.LessThan(0.5f));

        scene.Player.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
        Simulate(scene, steps: 240);
        Assert.That(opponent.ForwardSpeed, Is.GreaterThan(3f));

        scene.Player.Input = default;
        scene.TryRecoverPlayer();
        var recovered = opponent.Body.Pose.Position;
        Assert.That(recovered.Z, Is.EqualTo(scene.Player.Body.Pose.Position.Z - 25).Within(0.1));

        Simulate(scene, steps: 240);
        Assert.That((opponent.Body.Pose.Position - recovered).Length(), Is.LessThan(0.5f));
    }

    [Test]
    public void SwitchingTheOrderPutsTheOpponentBehindThePlayerAndBackAhead()
    {
        var road = CreateRoad(RoadBarrier.Guardrail);
        var scene = CreateScene(road, TestData.DriverSettings);
        scene.Player.Reset(road.Samples[50].GetPose(height: 0.5f), Vector3.Zero);

        scene.Race!.SwitchOrder();
        scene.TryRecoverPlayer();
        Assert.That(GetLead(), Is.EqualTo(-25).Within(0.1));

        scene.Race!.SwitchOrder();
        scene.TryRecoverPlayer();
        Assert.That(GetLead(), Is.EqualTo(25).Within(0.1));

        double GetLead() =>
            scene.Player.Body.Pose.Position.Z - scene.World.Vehicles[1].Body.Pose.Position.Z;
    }

    [Test]
    public void AtTheEndOfTheRoadTheOpponentWaitsBehindThePlayer()
    {
        var road = CreateRoad(RoadBarrier.Guardrail);
        var scene = CreateScene(road, TestData.DriverSettings);
        scene.Player.Reset(road.Samples[95].GetPose(height: 0.5f), Vector3.Zero);

        scene.TryRecoverPlayer();

        Assert.That(
            scene.World.Vehicles[1].Body.Pose.Position.Z,
            Is.EqualTo(scene.Player.Body.Pose.Position.Z + 25).Within(0.1));
    }

    [Test]
    public void ThePreviewReplacesTheGuardrailsOfTheWorld()
    {
        var scene = CreateScene(CreateRoad(RoadBarrier.BreakableGuardrail));
        var before = CountInstances(scene);

        scene.PreviewTrack(CreateRoad(RoadBarrier.Guardrail), roadside: []);

        Assert.That(CountInstances(scene), Is.EqualTo(before - RailPartCount));
    }

    [Test]
    public void RecoveringThePlayerPutsUpWhatWasKnockedOver()
    {
        var road = CreateRoad(RoadBarrier.None);
        var item = new RoadsideObject(RoadsideKind.RightCurveSign, X: 0, Z: -30, YawDegrees: 0f);
        var scene = CreateScene(
            road, opponentSettings: null, StandingObject.Place([item], road, TestData.Terrain));
        var before = CountInstances(scene);
        scene.Player.Reset(road.Samples[10].GetPose(height: 0.5f), new Vector3(0f, 0f, -30f));
        Simulate(scene, steps: 240);
        Assert.That(scene.World.IsKnockedOver(0));
        Assert.That(CountInstances(scene), Is.EqualTo(before));

        scene.TryRecoverPlayer();

        Assert.That(scene.World.IsKnockedOver(0), Is.False);
    }

    private static int CountInstances(GameScene scene) =>
        scene.CreateInstances(default, 1f).Length + scene.CreateRailBeams(default, 1f).Length;

    private static Road CreateRoad(RoadBarrier barrier)
    {
        var side = new RoadSide(RoadShoulder.Hatched, ShoulderWidth: 0f, barrier, SlopeWidth: 10f);
        var start = new RoadPoint(0, 20, 0, Width: 8f, BankDegrees: 0f, side, side);

        return new Road([start, start with { Z = -100 }]);
    }

    private static void Simulate(GameScene scene, int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            scene.Step();
        }
    }

    private static GameScene CreateScene(
        Road road,
        DriverSettings? opponentSettings = null,
        params StandingObject[] roadside) => new(
        TestData.CarSettings,
        TestData.BarrierSettings,
        road,
        TestData.Terrain,
        new SceneObjects(),
        roadside,
        nature: [],
        streets: null,
        buildings: [],
        road.Samples[5].GetPose(height: 0.5f),
        TestData.ExhaustSettings,
        opponentSettings,
        TestData.DuelSettings,
        TestData.TorchSettings);
}
