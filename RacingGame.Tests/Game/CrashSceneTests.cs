using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;

namespace RacingGame.Tests.Game;

/// <summary>Crashes in the shipped city, with everything that belongs to it.</summary>
public sealed class CrashSceneTests
{
    private static readonly TrackData Track = RacingGame.Track.CreateCanyon().Files.Load();
    private static readonly Road Canyon = new(Track.Points);
    private static readonly StreetNetwork Streets = new(Track.Streets!);
    private static readonly HeightField Terrain = TerrainFitting.Fit(Track.Terrain, Canyon, Streets);
    private static readonly Building[] Buildings =
    [
        .. BuildingPlanner.Place(Streets, Track.Streets!.Blocks, Terrain, TestData.BuildingSettings)
            .SelectMany(block => block)
    ];

    private GameScene scene = null!;

    private PlayerCrash Crash => scene.Crash!;

    [SetUp]
    public void SetUp()
    {
        scene = new GameScene(
            TestData.CarSettings,
            TestData.BarrierSettings,
            Canyon,
            Terrain,
            new SceneObjects(),
            roadside: [],
            nature: [],
            Streets,
            Buildings,
            Streets.GetStartPose(),
            TestData.ExhaustSettings,
            trafficSettings: TestData.TrafficSettings,
            policeSettings: TestData.PoliceSettings,
            rivalSettings: TestData.RivalSettings,
            career: new Career(TestData.ProgressSettings, TestData.StreetRacePlans),
            crashSettings: TestData.CrashSettings);
    }

    [Test]
    public void AfterACrashThePlayerDrivesOnInTheStreet()
    {
        var before = CrashIntoAHouse();
        Assert.That(Crash.IsWrecked, Is.False);
        FinishCrash();

        var body = scene.Player.Body;
        var place = scene.Location!.Map.Find(body.Pose.Position, body.LinearVelocity);
        var sample = scene.Location.Map.Ways[place.Way].GetSample(place.Sample);

        Assert.That((body.Pose.Position - before).Length(), Is.LessThan(80f));
        Assert.That((body.Pose.Position - sample.Center).Length(), Is.LessThan(sample.Width / 2f));
        Assert.That(
            scene.Player.ForwardSpeed * 3.6f, Is.EqualTo(TestData.CrashSettings.RestartKmh).Within(1f));
        Assert.That(Vector3.Dot(sample.Forward, Vector3.Normalize(body.LinearVelocity)), Is.GreaterThan(0.95f));
        Assert.That(Crash.Damage, Is.Positive);
    }

    [Test]
    public void AWreckCostsTheNightAndEndsInTheWorkshop()
    {
        var career = scene.Night!.Career;
        career.AddTakedown(TakedownKind.Simple);
        career.Save();
        career.AddTakedown(TakedownKind.Simple);
        var saved = (career.Respect.Saved, career.Money.Saved);

        for (var i = 0; !Crash.IsWrecked; i++)
        {
            Assert.That(i, Is.LessThan(10));
            Assert.That(scene.IsInWorkshop, Is.False);
            CrashIntoAHouse();

            if (!Crash.IsWrecked)
            {
                FinishCrash();
            }
        }

        FinishCrash();

        Assert.That(scene.IsInWorkshop);
        Assert.That(Crash.Damage, Is.Zero);
        Assert.That(career.Respect.Tonight, Is.Zero);
        Assert.That(career.Money.Tonight, Is.Zero);
        Assert.That((career.Respect.Saved, career.Money.Saved), Is.EqualTo(saved));

        // The car stays there until the player leaves.
        scene.Step();
        Assert.That(scene.IsInWorkshop);
    }

    [Test]
    public void OnlyAWreckLosesOneWheel()
    {
        CrashIntoAHouse();
        Assert.That(CountLostWheels(), Is.Zero);

        while (!Crash.IsWrecked)
        {
            FinishCrash();
            CrashIntoAHouse();
        }

        Assert.That(CountLostWheels(), Is.EqualTo(1));
        FinishCrash();
        Assert.That(CountLostWheels(), Is.Zero, "The workshop has mounted a new one.");
    }

    [Test]
    public void SkippingACrashDoesNotAvoidIt()
    {
        CrashIntoAHouse();
        Crash.Skip();

        Assert.That(scene.Step());
        Assert.That(Crash.IsActive, Is.False);
        Assert.That(Crash.Damage, Is.Positive);
    }

    [Test]
    public void ACrashDoesNotAllocate()
    {
        CrashIntoAHouse();
        FinishCrash();
        var allocated = Allocations.StartMeasuring();
        CrashIntoAHouse();
        FinishCrash();

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
    }

    private int CountLostWheels() => Enumerable
        .Range(0, Vehicle.WheelCount)
        .Count(wheel => scene.HasLostWheel(GameScene.PlayerIndex, wheel));

    /// <summary>Drives fast into the closest house.</summary>
    /// <returns>Where the car crashed.</returns>
    private WorldPosition CrashIntoAHouse()
    {
        var pose = Streets.GetStartPose();

        // Long enough for the time in which the car cannot crash again.
        for (var i = 0; i < 480; i++)
        {
            scene.Step();
        }

        for (var turn = 0f; turn < MathF.Tau; turn += 0.2f)
        {
            var orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn);
            var direction = Vector3.Transform(-Vector3.UnitZ, orientation);

            if (!scene.World.TryCastRay(pose.Position + Vector3.UnitY, direction, 60f, out _))
            {
                continue;
            }

            scene.Player.Reset(pose with { Orientation = orientation }, direction * 45f);

            for (var i = 0; i < 480; i++)
            {
                scene.Step();

                if (Crash.IsActive)
                {
                    return Crash.Position;
                }
            }
        }

        throw new AssertionException("The car does not crash.");
    }

    private void FinishCrash()
    {
        var isOver = false;

        for (var i = 0; i < 2000 && !isOver; i++)
        {
            isOver = scene.Step();
        }

        if (!isOver || Crash.IsActive)
        {
            throw new AssertionException("The crash does not end.");
        }
    }
}
