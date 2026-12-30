using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Crashes;

/// <summary>Rides through the shipped city without other cars.</summary>
public sealed class AutopilotTests
{
    private const int StepsPerSecond = 240;

    private static readonly TrackData Track = RacingGame.Track.CreateCanyon().Files.Load();
    private static readonly StreetNetwork Streets = new(Track.Streets!);
    private static readonly RoadMap Map = new(Streets);

    [Test]
    public void TheCarStaysOnItsStreetAndKeepsItsSpeed()
    {
        var tested = 0;

        for (var way = 0; way < Map.Ways.Length; way += 14)
        {
            if (!Map.IsPublic(way) || Map.Ways[way].Length < 80f)
            {
                continue;
            }

            // The player has turned a little during the impact.
            var start = Map.Ways[way].SampleCount / 3;
            var sample = Map.Ways[way].GetSample(start);
            var speed = GetPossibleSpeed(Map.Ways[way], start);
            var pose = sample.GetPose(Vehicle.RecoveryHeight);
            pose = pose with
            {
                Orientation = pose.Orientation * Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.25f)
            };
            var (world, autopilot) = Create(pose, sample.Forward * speed);
            var player = world.Vehicles[0];
            autopilot.Start();

            for (var i = 0; i < StepsPerSecond; i++)
            {
                autopilot.Step();
                world.Step();
            }

            var body = player.Body;
            var place = Map.Find(body.Pose.Position, body.LinearVelocity);
            var here = Map.Ways[place.Way].GetSample(place.Sample);
            var side = MathF.Abs(Vector3.Dot(body.Pose.Position - here.Center, here.Right));
            Assert.That(side, Is.LessThan(here.Width / 2f), $"{way}");
            Assert.That(body.LinearVelocity.Length(), Is.GreaterThan(0.6f * speed), $"{way}");
            tested++;
        }

        Assert.That(tested, Is.GreaterThan(8));
    }

    [Test]
    public void ItOnlyDrivesWhileItIsActiveAndDoesNotAllocate()
    {
        var (world, autopilot) = Create(Streets.GetStartPose(), Vector3.Zero);
        var player = world.Vehicles[0];
        var own = new VehicleInput(Throttle: 0f, Brake: 1f, Steering: 0f);
        player.Input = own;
        autopilot.Step();
        Assert.That(player.Input, Is.EqualTo(own));

        autopilot.Start();
        autopilot.Step();
        autopilot.Stop();
        var before = Allocations.StartMeasuring();
        autopilot.Start();

        for (var i = 0; i < StepsPerSecond; i++)
        {
            autopilot.Step();
            world.Step();
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        Assert.That(player.Input.Brake, Is.LessThan(1f));

        autopilot.Stop();
        player.Input = own;
        autopilot.Step();
        Assert.That(player.Input, Is.EqualTo(own));
    }

    /// <returns>The speed in m/s that the tires allow in the tightest curve during the ride, or 30.</returns>
    private static float GetPossibleSpeed(MapWay way, int start)
    {
        const float maxSpeed = 30f;
        const float maxAcceleration = 9f;
        var result = maxSpeed;

        for (var i = start; i < way.SampleCount - 1; i++)
        {
            var (here, next) = (way.GetSample(i), way.GetSample(i + 1));
            var turn = MathF.Acos(Math.Clamp(Vector3.Dot(here.Forward, next.Forward), -1f, 1f));

            if (here.Distance - way.GetSample(start).Distance < maxSpeed && turn > 0f)
            {
                result = MathF.Min(result, MathF.Sqrt(maxAcceleration * (next.Distance - here.Distance) / turn));
            }
        }

        return result;
    }

    private static (GameWorld World, Autopilot Autopilot) Create(Pose pose, Vector3 velocity)
    {
        var world = new GameWorld(
            [], [new VehicleStart(TestData.CarSettings, pose, velocity)], [], [Streets.CreateCollision()]);
        var crash = new PlayerCrash(world, world.Vehicles[0], TestData.CrashSettings);

        return (world, new Autopilot(Map, world, world.Vehicles[0], races: null, crash));
    }
}
