using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

/// <summary>Checks the shipped quarter at the foot of the canyon.</summary>
/// <remarks>The tests only read the shared streets and terrain.</remarks>
[Parallelizable(ParallelScope.Children)]
public sealed class QuarterTests
{
    private const int StepsPerSecond = 240;

    private readonly StreetNetwork streets;
    private readonly Road canyon;
    private readonly HeightField terrain;

    public QuarterTests()
    {
        var track = Track.CreateCanyon().Files.Load();
        canyon = new Road(track.Points);
        streets = new StreetNetwork(track.Streets!);
        terrain = TerrainFitting.Fit(track.Terrain, canyon, streets);
    }

    [Test]
    public void EveryJunctionCanBeReachedFromTheCanyon()
    {
        var reached = new HashSet<int> { streets.Streets[0].Line.Start };
        var hasChanged = true;

        while (hasChanged)
        {
            hasChanged = false;

            foreach (var street in streets.Streets)
            {
                if (reached.Contains(street.Line.Start) || reached.Contains(street.Line.End))
                {
                    hasChanged |= reached.Add(street.Line.Start) | reached.Add(street.Line.End);
                }
            }
        }

        Assert.That(reached, Has.Count.EqualTo(streets.Junctions.Length));
    }

    [Test]
    public void NoStreetEndsInTheOpen()
    {
        var ends = new[] { canyon.Samples[0].Center, canyon.Samples[^1].Center }.Select(streets.FindJunction).ToArray();
        Assert.That(ends, Has.None.Null.And.Unique);

        for (var i = 0; i < streets.Junctions.Length; i++)
        {
            // The road through the canyon continues at both of its ends.
            var arms = (ends.Contains(i) ? 1 : 0) + streets.Streets.ToArray().Sum(
                street => (street.Line.Start == i ? 1 : 0) + (street.Line.End == i ? 1 : 0));
            Assert.That(arms, Is.GreaterThan(1), $"Junction {i}");
        }
    }

    [Test]
    public void MostStreetsAreCurved()
    {
        var straight = streets.Streets.ToArray().Count(street =>
        {
            var samples = street.Road.Samples;
            var chord = (samples[^1].Center - samples[0].Center).Length();

            return samples[^1].Distance - samples[0].Distance < chord * 1.002f;
        });

        TestContext.Out.WriteLine($"{straight} of {streets.Streets.Length} are straight");
        Assert.That(straight, Is.LessThan(streets.Streets.Length / 3f));
    }

    [Test]
    public void TheCanyonLeadsStraightIntoTheFirstStreet()
    {
        ref readonly var end = ref canyon.Samples[^1];
        ref readonly var start = ref streets.Streets[0].Road.Samples[0];

        Assert.That((start.Center - end.Center).Length(), Is.LessThan(0.02f));
        Assert.That(Vector3.Dot(start.Right, end.Right), Is.GreaterThan(0.9999f));
    }

    [Test]
    public void TheRailsBetweenCanyonAndCityDoNotCatchCars(
        [Values(20f, 60f)] float speed,
        [Values(-1f, 1f)] float side,
        [Values] bool isReversed,
        [Values] bool isAtSummit)
    {
        // The first touch costs up to two thirds of this in a step, the end of a rail costs many times more.
        const float maxLoss = 1.6f;
        var junction = isAtSummit ? streets.FindJunction(canyon.Samples[0].Center) : 0;
        var cityRoad = Array.Find(streets.Streets.ToArray(), street => street.Line.Start == junction)!.Road;
        var end = isAtSummit ? canyon.Samples[25] : canyon.Samples[^25];
        var start = cityRoad.Samples[25];
        (start, end) = isReversed ? (start, end) : (end, start);
        var direction = Vector3.Normalize(end.Center - start.Center);
        var pose = start.GetPose(Vehicle.RecoveryHeight);
        var isBackwards = Vector3.Dot(start.Forward, direction) < 0f;
        var turn = isBackwards ? Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI) : Quaternion.Identity;
        var barrier = start.GetSide(isLeft: side < 0f);
        var offset = side * (start.Width / 2f + barrier.ShoulderWidth - TestData.CarSettings.BodyWidth / 2f - 0.2f);
        var world = new GameWorld(
            [],
            [new VehicleStart(
                TestData.CarSettings,
                new Pose(pose.Position + start.Right * offset, pose.Orientation * turn),
                direction * speed)],
            [],
            [RoadProfile.CreateCollision(canyon), streets.CreateCollision()],
            terrain);
        var car = world.Vehicles[0];
        var hasTouched = false;

        for (var i = 0; i < 50f / speed * StepsPerSecond; i++)
        {
            var before = Vector3.Dot(car.Body.LinearVelocity, direction);

            // Steers against the rail all the time.
            car.Input = new VehicleInput(Throttle: 0.5f, Brake: 0f, Steering: 0.05f * side * (isBackwards ? -1f : 1f));
            world.Step();
            hasTouched |= car.TryGetHardestContact(out _);

            Assert.That(
                Vector3.Dot(car.Body.LinearVelocity, direction),
                Is.GreaterThan(before - maxLoss),
                $"At {car.Body.Pose.Position}");
        }

        Assert.That(hasTouched, "The car never came close to the rail.");
        Assert.That((car.Body.Pose.Position - end.Center).Length(), Is.LessThan(12f));
    }

    [Test]
    public void NoStreetIsBuriedFloatingOrTooSteep()
    {
        foreach (var street in streets.Streets)
        {
            var name = $"Street from {street.Line.Start} to {street.Line.End}";

            foreach (ref readonly var sample in street.Road.Samples)
            {
                Assert.That(MathF.Abs(sample.Forward.Y), Is.LessThan(0.16f), name);

                foreach (var across in (ReadOnlySpan<float>)[-0.5f, 0f, 0.5f])
                {
                    var position = sample.Center + sample.Right * (sample.Width * across);
                    Assert.That(terrain.TryGetHeight(position.X, position.Z, out var height), name);
                    Assert.That(height, Is.InRange(position.Y - 1, position.Y), $"{name} at {sample.Distance:F0} m");
                    Assert.That(position.Y, Is.GreaterThan(1.5), name);
                }
            }
        }
    }

    [Test]
    public void EveryStreetCanBeDrivenOnAllWheels()
    {
        // Every thread needs its own mesh, because it remembers what a query has visited.
        Parallel.For(0, streets.Streets.Length, streets.CreateCollision, (i, _, mesh) =>
        {
            var street = streets.Streets[i];
            var samples = street.Road.Samples;
            var pose = samples[0].GetPose(Vehicle.RecoveryHeight);
            var world = new GameWorld(
                [], [new VehicleStart(TestData.CarSettings, pose, Vector3.Zero)], [], [mesh], terrain);
            var car = world.Vehicles[0];
            var closest = 0;
            var steps = 0;
            var maxSteps = (60f + samples[^1].Distance / 8f) * StepsPerSecond;

            // Simple steering towards a point ahead, slow enough for the sharp bends of the old town.
            while (closest < samples.Length - 8 && steps++ < maxSteps)
            {
                var body = car.Body;

                while (closest < samples.Length - 1 &&
                       (samples[closest + 1].Center - body.Pose.Position).Length() <
                       (samples[closest].Center - body.Pose.Position).Length())
                {
                    closest++;
                }

                var target = samples[Math.Min(closest + 8, samples.Length - 1)].Center - body.Pose.Position;
                var right = Vector3.Transform(Vector3.UnitX, body.Pose.Orientation);
                var steering = Math.Clamp(Vector3.Dot(Vector3.Normalize(target), right) * 4f, -1f, 1f);
                var throttle = body.LinearVelocity.Length() < 12f ? 0.6f : 0f;
                car.Input = new VehicleInput(throttle, Brake: 0f, steering);
                world.Step();
            }

            var place = car.Body.Pose.Position;
            var offset = place - samples[Math.Min(closest, samples.Length - 1)].Center;
            Assert.That(closest, Is.GreaterThanOrEqualTo(samples.Length - 8), $"Street {i} is blocked at {place}.");
            Assert.That(offset.Length(), Is.LessThan(street.Line.Width / 2f + 1f), $"Street {i} was left at {place}.");

            return mesh;
        }, _ => { });
    }

    [Test]
    public void ACarWithTopSpeedDoesNotFallThroughACrossing()
    {
        // Every thread needs its own mesh, because it remembers what a query has visited.
        Parallel.For(0, streets.Streets.Length, streets.CreateCollision, (i, _, mesh) =>
        {
            var samples = streets.Streets[i].Road.Samples;
            var start = samples[^Math.Min(40, samples.Length)];
            var world = new GameWorld(
                [],
                [new VehicleStart(
                    TestData.CarSettings, start.GetPose(Vehicle.RecoveryHeight), start.Forward * (300f / 3.6f))],
                [],
                [mesh],
                terrain);

            for (var step = 0; step < StepsPerSecond; step++)
            {
                world.Vehicles[0].Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
                world.Step();
                var position = world.Vehicles[0].Body.Pose.Position;
                Assert.That(terrain.TryGetHeight(position.X, position.Z, out var height));
                Assert.That(position.Y, Is.InRange(height, height + 10), $"Street {i} after {step} steps.");
            }

            Assert.That((world.Vehicles[0].Body.Pose.Position - start.Center).Length(), Is.GreaterThan(60f));

            return mesh;
        }, _ => { });
    }
}
