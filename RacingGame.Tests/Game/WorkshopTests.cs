using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

/// <summary>Drives into and out of the workshop of the shipped city.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class WorkshopTests
{
    private const int StepsPerSecond = 240;

    private static readonly TrackData Track = RacingGame.Track.CreateCanyon().Files.Load();
    private static readonly StreetNetwork Streets = new(Track.Streets!);
    private static readonly HeightField Terrain = TerrainFitting.Fit(Track.Terrain, new Road(Track.Points), Streets);
    private static readonly Building[] Buildings =
    [
        .. BuildingPlanner.Place(Streets, Track.Streets!.Blocks, Terrain, TestData.BuildingSettings)
            .SelectMany(block => block)
    ];

    [Test]
    public void ACarDrivesOutAndBackInWithoutCrashing()
    {
        var garage = new Garage();
        garage.Player.Reset(garage.Hideout.StartPose, Vector3.Zero);
        garage.Run(seconds: 1f, throttle: 0f);
        Assert.That(garage.Hideout.IsOccupied, Is.False, "Whoever starts here wants to drive.");
        Assert.That(garage.Hideout.GateOpening, Is.EqualTo(1f));

        garage.Run(seconds: 2f, throttle: 1f);
        Assert.That(garage.GetDistanceToGate(), Is.LessThan(-4f), "The car is still inside.");
        Assert.That(garage.HasCrashed, Is.False);

        garage.PlaceOutside(speed: 14f);
        garage.Run(seconds: 2.5f, throttle: 0.3f);
        Assert.That(garage.EntryCount, Is.EqualTo(1));
        Assert.That(garage.HasCrashed, Is.False);
        Assert.That(garage.Hideout.IsOccupied);
        Assert.That(garage.Hideout.GateOpening, Is.Zero);
        Assert.That((garage.Player.Body.Pose.Position - garage.Hideout.Pose.Position).Length(), Is.LessThan(1f));

        garage.Hideout.Leave();
        garage.Run(seconds: 1f, throttle: 0f);
        Assert.That(garage.Hideout.IsOccupied, Is.False, "The car was locked in again.");
        Assert.That(garage.Hideout.GateOpening, Is.EqualTo(1f));
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    public void TheGateStaysClosedForHuntedPlayersAndRacers(bool isHunted, bool isRacing)
    {
        var garage = new Garage();
        garage.PlaceOutside(speed: 8f);
        garage.Run(seconds: 3f, throttle: 0.3f, isHunted, isRacing);

        Assert.That(garage.EntryCount, Is.Zero);
        Assert.That(garage.GetDistanceToGate(), Is.LessThan(0f), "The car drove through the gate.");
        Assert.That(garage.Hideout.IsLocked, Is.EqualTo(isHunted));
    }

    [Test]
    public void WhoHidesInsideCannotCloseTheGate()
    {
        var garage = new Garage();
        garage.Player.Reset(garage.Hideout.StartPose, Vector3.Zero);
        garage.Run(seconds: 1f, throttle: 0f);
        garage.Run(seconds: 2f, throttle: 0f, isHunted: true);

        Assert.That(garage.Hideout.GateOpening, Is.EqualTo(1f));
        Assert.That(garage.Hideout.IsOccupied, Is.False);
    }

    [Test]
    public void TheFloorIsNearlyAtTheHeightOfTheDriveway()
    {
        const float maxStep = 0.35f;
        var floor = Workshop.Find(Buildings)!.Floor;

        for (var z = -Workshop.HalfDepth; z <= Workshop.HalfDepth; z += 1f)
        {
            for (var x = -Workshop.HalfWidth; x <= Workshop.HalfWidth; x += 1f)
            {
                var place = floor.Position + Vector3.Transform(new Vector3(x, 0f, z), floor.Orientation);
                Assert.That(Terrain.TryGetHeight(place.X, place.Z, out var height));
                Assert.That(floor.Position.Y - height, Is.InRange(0.01, maxStep));
            }
        }
    }

    [Test]
    public void TheCameraStaysInsideAndEndsBehindTheCar()
    {
        const float frameTime = 1f / 60f;
        var floor = Workshop.Find(Buildings)!.Floor;
        var car = floor with { Position = floor.Position + Vector3.UnitY * Vehicle.RecoveryHeight };
        var chase = new Pose(
            car.Position + Vector3.Transform(new Vector3(0f, 1.6f, 5.5f), car.Orientation),
            car.Orientation * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -0.15f));
        var camera = new WorkshopCamera();
        var random = new Random(1);

        for (var i = 0; i < 6000; i++)
        {
            var look = i < 300 ? Vector2.Zero : new Vector2(random.NextSingle(), random.NextSingle()) * 2f - Vector2.One;

            // Often before the camera has arrived.
            if (i > 600 && i % 23 == 0)
            {
                camera.Part = random.Next(8) == 0 ? null : TuningCatalog.Parts[random.Next(TuningCatalog.Parts.Length)];
            }

            camera.Update(isOccupied: true, car, look, chase, chaseFieldOfView: 1f, frameTime);
            var place = Vector3.Transform(
                camera.Pose.Position - floor.Position, Quaternion.Conjugate(floor.Orientation));

            Assert.That(camera.IsActive);
            Assert.That(MathF.Abs(place.X), Is.LessThan(Workshop.HalfWidth - Workshop.WallThickness - 0.3f));
            Assert.That(MathF.Abs(place.Z), Is.LessThan(Workshop.HalfDepth - Workshop.WallThickness - 0.3f));
            Assert.That(place.Y, Is.InRange(0.25f, Workshop.CeilingHeight - 0.5f));
            Assert.That(
                MathF.Abs(place.X) > TestData.CarSettings.BodyWidth / 2f + 0.15f ||
                MathF.Abs(place.Z) > TestData.CarSettings.BodyLength / 2f + 0.15f,
                "The camera must not get into the car.");
        }

        var last = camera.Pose;

        while (camera.IsActive)
        {
            last = camera.Pose;
            camera.Update(isOccupied: false, car, Vector2.Zero, chase, chaseFieldOfView: 1f, frameTime);
        }

        Assert.That((last.Position - chase.Position).Length(), Is.LessThan(0.3f));
    }

    [Test]
    public void TheCameraArrivesQuickly()
    {
        const float frameTime = 1f / 60f;
        var car = Workshop.Find(Buildings)!.Floor;
        var camera = new WorkshopCamera { Part = TuningPart.Engine };
        Run(seconds: 2f);
        var front = camera.Pose.Position;
        camera.Part = TuningPart.Boost;
        Run(seconds: 0.45f);
        var early = camera.Pose.Position;
        Run(seconds: 1f);
        var rear = camera.Pose.Position;

        Assert.That((rear - front).Length(), Is.GreaterThan(5f));
        Assert.That((early - rear).Length(), Is.LessThan(0.7f));

        void Run(float seconds)
        {
            for (var i = 0; i < seconds / frameTime; i++)
            {
                camera.Update(isOccupied: true, car, Vector2.Zero, car, chaseFieldOfView: 1f, frameTime);
            }
        }
    }

    /// <summary>A car in front of the workshop or in it.</summary>
    private sealed class Garage
    {
        private readonly GameWorld world;

        // Every test needs its own meshes, because their queries are not thread-safe.
        public Garage()
        {
            var workshop = Workshop.Find(Buildings)!;
            var gate = workshop.CreateGate();
            world = new GameWorld(
                [],
                [new VehicleStart(TestData.CarSettings, Streets.GetStartPose(), Vector3.Zero)],
                [],
                [Streets.CreateCollision(), BuildingCollision.Create(Buildings)!, gate],
                Terrain);
            Hideout = new Hideout(workshop, gate, Player);
        }

        public Hideout Hideout { get; }

        public Vehicle Player => world.Vehicles[0];

        public int EntryCount { get; private set; }

        public bool HasCrashed { get; private set; }

        public void PlaceOutside(float speed)
        {
            var pose = Hideout.StartPose;
            var outwards = Vector3.Transform(-Vector3.UnitZ, pose.Orientation);
            var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI);
            var place = pose.Position + outwards * (Workshop.HalfDepth + 12f);
            Assert.That(Streets.TryFindSurface(place, maxDistance: 5f, out var lane));
            Player.Reset(
                new Pose(place with { Y = lane.Center.Y + Vehicle.RecoveryHeight }, turn * pose.Orientation),
                -outwards * speed);
            Hideout.Step(isHunted: false, isRacing: true);
        }

        /// <returns>How far the car is behind the gate, negative in front of it.</returns>
        public float GetDistanceToGate()
        {
            var place = Vector3.Transform(
                Player.Body.Pose.Position - Hideout.Pose.Position, Quaternion.Conjugate(Hideout.Pose.Orientation));

            return place.Z + Workshop.HalfDepth;
        }

        public void Run(float seconds, float throttle, bool isHunted = false, bool isRacing = false)
        {
            for (var i = 0; i < seconds * StepsPerSecond; i++)
            {
                Player.Input = new VehicleInput(throttle, Brake: 0f, Steering: 0f, Handbrake: Hideout.IsOccupied);
                var before = Player.Body.LinearVelocity;
                world.Step();

                // The nose may scrape over the curb.
                HasCrashed |= ((Player.Body.LinearVelocity - before) with { Y = 0f }).Length() > 1.5f;
                EntryCount += Hideout.Step(isHunted, isRacing) ? 1 : 0;
            }
        }
    }
}
