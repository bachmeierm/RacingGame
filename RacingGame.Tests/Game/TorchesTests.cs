using System.Numerics;
using NUnit.Framework;
using RacingGame.Effects;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;

namespace RacingGame.Tests.Game;

/// <summary>Uses the shipped canyon, because start and finish must have room for the torches there.</summary>
public sealed class TorchesTests
{
    private const int StepsPerSecond = 240;

    private readonly SpotLight[] lights = new SpotLight[Torches.Count];

    private Road road = null!;
    private Race race = null!;
    private Torches torches = null!;
    private GameScene scene = null!;

    [SetUp]
    public void SetUp()
    {
        var track = Track.CreateCanyon().Files.Load();
        road = new Road(track.Points);
        var streets = new StreetNetwork(track.Streets!);
        var terrain = TerrainFitting.Fit(track.Terrain, road, streets);
        scene = new GameScene(
            TestData.CarSettings,
            TestData.BarrierSettings,
            road,
            terrain,
            new SceneObjects(),
            StandingObject.Place(track.Roadside, road, terrain),
            PlacedNature.Place(track.Nature, new RoadClearance(road, terrain, streets), terrain),
            streets,
            buildings: [],
            road.Samples[10].GetPose(height: 0.5f),
            TestData.ExhaustSettings,
            TestData.DriverSettings,
            TestData.DuelSettings,
            TestData.TorchSettings);
        race = scene.Race!;
        torches = scene.Torches!;
    }

    [TestCase(false)]
    [TestCase(true)]
    public void TorchesStandBetweenTheLanesAndTheBarriers(bool isAtFinish)
    {
        var line = isAtFinish ? race.FinishSample : race.StartLineSample;
        var origin = road.Samples[line].Center;
        var boxes = new BoxInstance[Torches.Count];
        torches.WriteInstances(origin, boxes);

        var gate = boxes.Where(box => box.Position.Length() < 50f).ToArray();
        Assert.That(gate, Has.Length.EqualTo(Torches.Count / 2));

        foreach (var box in gate)
        {
            var position = origin + box.Position;
            ref readonly var sample = ref road.Samples[road.FindClosestSample(position)];
            var across = Vector3.Dot(position - sample.Center, sample.Right);
            var isLeft = across < 0f;
            var distance = MathF.Abs(across);

            Assert.That(distance, Is.GreaterThan(sample.Width / 2f));
            Assert.That(distance, Is.LessThan(sample.Width / 2f + sample.GetSide(isLeft).ShoulderWidth));
        }
    }

    [Test]
    public void TheFinishTorchesStandWhereARoundEnds()
    {
        // A distance along the ideal line, which is a little shorter than the road.
        var fromEnd = road.Samples[^1].Distance - road.Samples[race.FinishSample].Distance;

        Assert.That(fromEnd, Is.EqualTo(TestData.DuelSettings.FinishBeforeEnd).Within(5f));
    }

    [Test]
    public void OnlyTheCloseGateBurns()
    {
        var particles = new ParticleSystem();
        var start = road.Samples[race.StartLineSample].Center;
        Step(particles, start, seconds: 0.5f);

        Assert.That(torches.WriteLights(start, lights), Is.EqualTo(Torches.Count / 2));

        foreach (ref readonly var particle in particles.CreateInstances(start))
        {
            Assert.That(particle.Position.Length(), Is.LessThan(30f));
        }
    }

    [Test]
    public void TheStartTorchesSurgeOnlyWhenARoundBegins()
    {
        var start = road.Samples[race.StartLineSample].Center;
        var normal = CountSparks(start);

        race.Continue();
        Assert.That(CountSparks(start), Is.EqualTo(normal).Within(normal * 0.15f), "during the countdown");

        while (race.Duel!.Phase == DuelPhase.Countdown)
        {
            scene.Step();
        }

        Assert.That(CountSparks(start), Is.GreaterThan(normal * 1.4f), "after the countdown");
    }

    [Test]
    public void ASurgeFitsIntoTheParticlesWithoutAllocating()
    {
        var particles = new ParticleSystem();
        var start = road.Samples[race.StartLineSample].Center;

        // The longest life of the sparks and the smoke, at the strongest surge that can be set.
        torches.Settings = TestData.TorchSettings with { SurgeFactor = 2f, SurgeDuration = 10f };
        race.Continue();

        while (race.Duel!.Phase == DuelPhase.Countdown)
        {
            scene.Step();
        }

        Step(particles, start, seconds: 1f);
        var before = Allocations.StartMeasuring();
        Step(particles, start, seconds: 3f);
        torches.WriteLights(start, lights);
        var count = particles.CreateInstances(start).Length;

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);

        // Leaves room for the sparks of a crash.
        Assert.That(count, Is.LessThan(ParticleSystem.Capacity / 2));
    }

    /// <returns>How many particles are created in a quarter of a second, when none has disappeared yet.</returns>
    private int CountSparks(WorldPosition cameraPosition)
    {
        var particles = new ParticleSystem();
        Step(particles, cameraPosition, seconds: 0.25f);
        return particles.CreateInstances(cameraPosition).Length;
    }

    private void Step(ParticleSystem particles, WorldPosition cameraPosition, float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            torches.Step(particles, cameraPosition);
            particles.Update(1f / StepsPerSecond);
        }
    }
}
