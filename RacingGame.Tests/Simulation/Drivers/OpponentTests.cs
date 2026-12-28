using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Drivers;

/// <summary>Races on a straight road along -Z, so that the position across the road is X.</summary>
public sealed class OpponentTests
{
    private const int StepsPerSecond = 240;

    private static readonly DriverSettings Settings = TestData.DriverSettings with { MistakesPerMinute = 0f };
    private static readonly Road Road = CreateRoad();
    private static readonly RacingLine Line = new(Road, TestData.CarSettings, Settings);

    [TestCase(-2f)]
    [TestCase(2f)]
    public void ItBlocksARivalBehind(float side)
    {
        var race = new Race(opponent: 60, rival: 45, rivalSide: side);
        race.Run(seconds: 2.5f, rivalSpeed: 25f, side);

        Assert.That(race.Opponent.Body.Pose.Position.X * MathF.Sign(side), Is.GreaterThan(1));
    }

    [Test]
    public void ItPushesARivalAheadOnlyGently()
    {
        var race = new Race(opponent: 20, rival: 35);
        race.Run(seconds: 12f, rivalSpeed: 20f);

        Assert.That(race.Contacts, Is.Positive);
        Assert.That(race.HardestPush, Is.LessThan(3f));
        Assert.That(race.Rival.Body.Pose.Position.X, Is.Zero.Within(2));
    }

    [Test]
    public void WithoutAggressionItDoesNotTouchTheRival()
    {
        var race = new Race(opponent: 20, rival: 35, settings: Settings with { Aggression = 0f });
        race.Run(seconds: 12f, rivalSpeed: 20f);

        Assert.That(race.Contacts, Is.Zero);
    }

    [TestCase(-1.5f)]
    [TestCase(1.5f)]
    public void ItPassesAStandingRivalWithoutTouchingIt(float side)
    {
        var race = new Race(opponent: 10, rival: 150, rivalSide: side);
        race.Run(seconds: 9f, rivalSpeed: 0f, side);

        Assert.That(race.Contacts, Is.Zero);
        Assert.That(race.Opponent.Body.Pose.Position.Z, Is.LessThan(race.Rival.Body.Pose.Position.Z - 10));
    }

    [Test]
    public void ItLeavesRoomForARivalBesideIt()
    {
        var race = new Race(opponent: 40, rival: 40, rivalSide: 2.5f, opponentSide: -0.5f);

        for (var i = 0; i < 4 * StepsPerSecond; i++)
        {
            race.Run(1f / StepsPerSecond, race.Opponent.ForwardSpeed + 1f, 2.5f);
        }

        Assert.That(race.Contacts, Is.Zero);
    }

    [Test]
    public void ItOnlyMakesMistakesUnderPressure()
    {
        var mistakes = new Mistakes();

        for (var i = 0; i < 600 * StepsPerSecond; i++)
        {
            Assert.That(mistakes.Update(perMinute: 2f, pressure: 0f, isBraking: true), Is.EqualTo(1f));
        }

        for (var i = 0; i < 600 * StepsPerSecond; i++)
        {
            mistakes.Update(perMinute: 2f, pressure: 1f, isBraking: true);
        }

        Assert.That(mistakes.Count, Is.InRange(8, 30));
    }

    [Test]
    public void TheRubberBandChangesOnlyThePowerOfTheEngine([Values(0f, 0.2f)] float strength)
    {
        var settings = Settings with { RubberBand = strength };
        var behind = new Race(opponent: 20, rival: 400, settings: settings);
        var ahead = new Race(opponent: 400, rival: 20, settings: settings);
        behind.Run(seconds: 3f, rivalSpeed: 0f);
        ahead.Run(seconds: 0.1f, rivalSpeed: 0f);

        Assert.That(behind.Opponent.EnginePower, Is.EqualTo(1f + strength).Within(0.001f));
        Assert.That(ahead.Opponent.EnginePower, Is.EqualTo(1f - strength).Within(0.001f));

        var normal = new Race(opponent: 20, rival: 400, settings: Settings with { RubberBand = 0f });
        normal.Run(seconds: 3f, rivalSpeed: 0f);
        Assert.That(
            behind.Opponent.ForwardSpeed - normal.Opponent.ForwardSpeed,
            strength > 0f ? Is.GreaterThan(1f) : Is.Zero);
    }

    [TestCase(180f, 0f)]
    [TestCase(90f, -3.4f)]
    [TestCase(-90f, 3.4f)]
    public void ItTurnsAroundOnItsOwn(float yawDegrees, float side)
    {
        var race = new Race(opponent: 100, rival: 500, opponentSide: side, opponentYawDegrees: yawDegrees);
        race.Run(seconds: 15f, rivalSpeed: 0f);

        Assert.That(race.Opponent.Body.Pose.Position.Z, Is.LessThan(-150));
        Assert.That(race.Opponent.ForwardSpeed, Is.GreaterThan(15f));
    }

    [Test]
    public void ItGivesUpWhenItLiesOnItsRoof()
    {
        var race = new Race(opponent: 100, rival: 500);
        var upsideDown = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI);
        race.Opponent.Reset(new Pose(race.Opponent.Body.Pose.Position, upsideDown), Vector3.Zero);
        race.Run(seconds: 3f, rivalSpeed: 0f);

        Assert.That(race.Opponent.Input, Is.EqualTo(Driver.Waiting));
    }

    [Test]
    public void ARaceAllocatesNothing()
    {
        var race = new Race(opponent: 20, rival: 35);
        race.Run(seconds: 0.1f, rivalSpeed: 20f);

        var allocated = Allocations.StartMeasuring();
        race.Run(seconds: 12f, rivalSpeed: 20f);

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
    }

    private static Road CreateRoad()
    {
        var side = new RoadSide(RoadShoulder.Hatched, ShoulderWidth: 0f, RoadBarrier.Guardrail, SlopeWidth: 10f);
        var start = new RoadPoint(0, 5, 0, Width: 9f, BankDegrees: 0f, side, side);

        return new Road([start, start with { Z = -600 }]);
    }

    private sealed class Race
    {
        private readonly GameWorld world;
        private readonly Opponent opponent;
        private readonly Driver rivalDriver;

        /// <param name="opponent">The sample where the opponent starts.</param>
        /// <param name="rival">The sample where its rival starts.</param>
        /// <param name="rivalSide">How far to the right of the center the rival starts.</param>
        /// <param name="opponentSide">How far to the right of the center the opponent starts.</param>
        /// <param name="opponentYawDegrees">How far the opponent is turned to the left.</param>
        /// <param name="settings">How the opponent drives.</param>
        public Race(
            int opponent,
            int rival,
            float rivalSide = 0f,
            float opponentSide = 0f,
            float opponentYawDegrees = 0f,
            DriverSettings? settings = null)
        {
            world = new GameWorld(
                [],
                [CreateStart(opponent, opponentSide, opponentYawDegrees), CreateStart(rival, rivalSide, 0f)],
                [],
                [RoadProfile.CreateCollision(Road)]);
            this.opponent = new Opponent(Opponent, Rival, Line, settings ?? Settings);
            rivalDriver = new Driver(Rival, Line);
        }

        public Vehicle Opponent => world.Vehicles[0];

        public Vehicle Rival => world.Vehicles[1];

        /// <summary>The number of steps in which the cars pushed each other.</summary>
        public int Contacts { get; private set; }

        /// <summary>The largest change of the speed of the rival in one of these steps in m/s.</summary>
        public float HardestPush { get; private set; }

        public void Run(float seconds, float rivalSpeed, float rivalSide = 0f)
        {
            for (var i = 0; i < seconds * StepsPerSecond; i++)
            {
                opponent.Update();
                rivalDriver.Update(new DriverOrder(rivalSide, rivalSpeed, SpeedScale: 1f));

                var before = Rival.Body.LinearVelocity;
                world.Step();
                var push = (Rival.Body.LinearVelocity - before).Length();

                // Neither engine nor tires change the speed this much in one step.
                if (push > 0.15f)
                {
                    Contacts++;
                    HardestPush = MathF.Max(HardestPush, push);
                }
            }
        }

        private static VehicleStart CreateStart(int sample, float side, float yawDegrees)
        {
            var pose = Road.Samples[sample].GetPose(height: 0.45f);
            var yaw = Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(yawDegrees));

            return new VehicleStart(
                TestData.CarSettings,
                new Pose(pose.Position + new Vector3(side, 0f, 0f), yaw * pose.Orientation),
                Vector3.Zero);
        }
    }
}
