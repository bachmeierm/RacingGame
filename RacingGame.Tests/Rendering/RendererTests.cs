using System.Numerics;
using ImGuiNET;
using NUnit.Framework;
using RacingGame.Cars;
using RacingGame.Effects;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;
using RacingGame.Tuning;
using Silk.NET.Maths;
using Plane = System.Numerics.Plane;

namespace RacingGame.Tests.Rendering;

public sealed class RendererTests : GpuFixture
{
    private readonly GameScene scene = TestData.CreateScene();
    private readonly ParticleSystem particles = new();
    private readonly SkidMarks skidMarks = new(vehicleCount: 1);
    private readonly FreeCamera camera = new(new WorldPosition(0, 3, 0));

    private readonly uint[] brokenLamps = [0];

    private readonly StandingObject lantern = new(
        RoadsideKind.Lantern, new Pose(new WorldPosition(3, 2.75, -10), Quaternion.Identity));

    private readonly Building building = new(
        BuildingKind.Tower,
        new WorldPosition(0, 0, -30),
        Front: Vector3.UnitZ,
        HalfWidth: 10f,
        HalfDepth: 5f,
        Height: 30f,
        Foundation: 1f,
        Seed: 7);

    private Renderer renderer = null!;
    private SceneMeshes meshes = null!;
    private NatureView natureView = null!;
    private CarView carView = null!;
    private LampView lampView = null!;

    [SetUp]
    public void SetUp()
    {
        ImGui.CreateContext();
        renderer = new Renderer(
            Device,
            (uint)Window.FramebufferSize.X,
            (uint)Window.FramebufferSize.Y,
            TestData.GraphicsSettings.Quality,
            TestData.GraphicsSettings.GetPostProcessing(),
            TestData.AtmosphereSettings.GetAtmosphere(),
            ImGui.GetIO().Fonts);

        meshes = new SceneMeshes(renderer);
        meshes.Add(TestArea.Create().Meshes[0]);
        meshes.ShowRoad(TestData.Road);
        meshes.ShowTerrain(TestData.Terrain);
        meshes.ShowStreets(new StreetNetwork(new StreetPlan(
            [new StreetPoint(-40, 0, -30), new StreetPoint(40, 0, -30), new StreetPoint(0, 0, -90)],
            [new StreetLine(0, 1, 12f, 3f, []), new StreetLine(1, 2, 20f, 3f, []), new StreetLine(2, 0, 8f, 2f, [])],
            [])));

        carView = new CarView(renderer, scene.World.Vehicles.Length);
        natureView = new NatureView(renderer);
        natureView.Show(
        [
            .. Enum.GetValues<NatureKind>().Select((kind, index) => new PlacedNature(
                kind, Variant: 0, new WorldPosition(index * 3 - 5, 0, -12), Yaw: index, Scale: 1f))
        ]);

        meshes.ShowBuildings([[building]]);
        lampView = new LampView(renderer);
        lampView.Show([lantern], [building], TestData.AtmosphereSettings);

        // One of them is exactly at the camera and must not harm the others.
        particles.Add(ParticleKind.Spark, new WorldPosition(0, 2, -5), Vector3.UnitX, lifetime: 100f);
        particles.Add(ParticleKind.Dust, new WorldPosition(0, 3, -5), Vector3.Zero, lifetime: 100f);
        particles.Add(ParticleKind.Dust, camera.Position, Vector3.Zero, lifetime: 100f);

        for (var i = 0; i < 10; i++)
        {
            var position = new WorldPosition(0, 0, -i);
            skidMarks.Extend(
                tire: 0, new TireContact(position, Vector3.UnitY, Vector3.Zero, SlipSpeed: 10f, IsLoose: false), 1f);
        }
    }

    [TearDown]
    public void TearDown()
    {
        renderer.Dispose();
        ImGui.DestroyContext();
    }

    [TestCase(false)]
    [TestCase(true)]
    public void FramesDoNotAllocate(bool hasUserInterface)
    {
        const int warmUpFrames = 10;
        const int measuredFrames = 100;

        var userInterface = hasUserInterface ? CreateUserInterface() : default;
        RenderFrames(warmUpFrames, userInterface);

        var before = Allocations.StartMeasuring();
        var renderedFrames = RenderFrames(measuredFrames, userInterface);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.That(renderedFrames, Is.EqualTo(measuredFrames));
        Assert.That(allocated, Is.Zero);
    }

    [Test]
    public void FramesWithACoastDoNotAllocate()
    {
        renderer.ShowCoast(CityLights.Create());
        RenderFrames(10);

        var before = Allocations.StartMeasuring();
        var renderedFrames = RenderFrames(100);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.That(renderedFrames, Is.EqualTo(100));
        Assert.That(allocated, Is.Zero);
    }

    [Test]
    public void EveryPlantNearTheCameraBelongsToOneBatch()
    {
        var objects = Enumerable.Range(0, 2000).Select(i => new PlacedNature(
            (NatureKind)(i % 4),
            i % PlacedNature.VariantCount,
            new WorldPosition(i * 7 % 201 - 100, 0, i * 13 % 197 - 100),
            Yaw: i,
            Scale: 1f)).ToArray();
        natureView.Show(objects);

        var near = natureView.CreateBatches(default, scene: null, interpolationAmount: 1f).ToArray();
        Assert.That(near.Sum(batch => batch.InstanceCount), Is.EqualTo(objects.Length));
        Assert.That(near.Select(batch => batch.Shape), Is.Ordered);
        var farAway = new WorldPosition(5000, 0, 0);
        Assert.That(natureView.CreateBatches(farAway, scene: null, interpolationAmount: 1f).IsEmpty);
        Assert.That(RenderFrames(3), Is.EqualTo(3));

        natureView.Show([]);
        Assert.That(natureView.CreateBatches(default, scene: null, interpolationAmount: 1f).IsEmpty);
        Assert.That(RenderFrames(3), Is.EqualTo(3));
    }

    [Test]
    public void RenderingContinuesAfterEveryResize()
    {
        for (var i = 1; i <= 10; i++)
        {
            Window.Size = new Vector2D<int>(320 + i * 16, 180 + i * 9);

            // The first frame may only notice the new size.
            RenderFrames(1);

            Assert.That(RenderFrames(5), Is.EqualTo(5));
        }
    }

    [Test]
    public void TheQualityCanChangeWhileMeshesAreLoaded()
    {
        renderer.ShowCoast(CityLights.Create());

        foreach (var quality in Enum.GetValues<GraphicsQuality>())
        {
            renderer.Quality = quality;
            Assert.That(RenderFrames(3), Is.EqualTo(3), quality.ToString());

            var before = Allocations.StartMeasuring();
            RenderFrames(20);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero, quality.ToString());
        }
    }

    [Test]
    public void ReplacingMeshesKeepsTheirNumber()
    {
        var points = RoadFile.Load(DataFolder.GetPath("test-road.json"));
        var count = meshes.CreateInstances(default).Length;

        for (var i = 1; i <= 20; i++)
        {
            points[4] = points[4] with { X = points[4].X + 0.1 };
            var road = new Road(points);
            meshes.ShowRoad(road);
            meshes.ShowTerrain(TerrainFitting.Fit(TestData.Terrain, road));

            Assert.That(RenderFrames(1), Is.EqualTo(1));
        }

        var numbers = meshes.CreateInstances(default).ToArray().Select(instance => instance.Mesh).ToArray();
        Assert.That(numbers, Has.Length.EqualTo(count).And.Unique);
        Assert.That(numbers, Is.All.LessThan(count));
    }

    [Test]
    public void EveryPassHasAGpuTime([Values] RenderPass pass)
    {
        RenderFrames(5, CreateUserInterface());

        // The time includes waiting for other programs on the GPU. The limit only has to reveal meaningless values.
        Assert.That(renderer.GetGpuTime(pass), Is.InRange(0.001f, 5000f));
    }

    private static ImDrawDataPtr CreateUserInterface()
    {
        ImGui.GetIO().DisplaySize = new Vector2(320f, 180f);

        // ImGui measures a new window in its first frame and shows it in the second.
        for (var i = 0; i < 2; i++)
        {
            ImGui.NewFrame();
            ImGui.SetNextWindowPos(Vector2.Zero);
            ImGui.Begin("Test");
            ImGui.Text("Text");
            ImGui.End();
            ImGui.Render();
        }

        var drawData = ImGui.GetDrawData();
        Assert.That(drawData.TotalVtxCount, Is.Positive);

        return drawData;
    }

    private int RenderFrames(int count, ImDrawDataPtr userInterface = default)
    {
        var rendered = 0;

        for (var i = 0; i < count; i++)
        {
            Window.DoEvents();
            camera.Update(new FreeCameraInput(-Vector3.UnitZ, Vector2.Zero, IsFast: false), deltaTime: 0.01f);

            var size = Window.FramebufferSize;
            var content = new SceneContent
            {
                Camera = SceneCamera.CreateView(camera.Pose, FreeCamera.FieldOfView),
                Time = i,
                Boxes = scene.CreateInstances(camera.Position, interpolationAmount: 0f),
                RailBeams = scene.CreateRailBeams(camera.Position, interpolationAmount: 0f),
                Cars = carView.CreateInstances(scene, camera.Position, interpolationAmount: 0f),
                Meshes = meshes.CreateInstances(camera.Position),
                Streets = meshes.CreateStreetInstances(camera.Position),
                Buildings = meshes.CreateBuildingInstances(camera.Position),
                Nature = natureView.CreateBatches(camera.Position, scene: null, interpolationAmount: 1f),
                SkidMarks = skidMarks.CreateInstances(camera.Position, lifetime: 100f),
                Particles = particles.CreateInstances(camera.Position),
                Flames = scene.CreateFlames(camera.Position, interpolationAmount: 0f),
                Lights = scene.CreateLights(
                    TestData.AtmosphereSettings, GraphicsQuality.High, camera.Position, interpolationAmount: 0f),
                WetGround = new Plane(Vector3.UnitY, (float)camera.Position.Y),
                LampOrigin = lampView.GetOrigin(camera.Position),
                BrokenLamps = brokenLamps
            };

            if (renderer.Render((uint)size.X, (uint)size.Y, content, userInterface))
            {
                rendered++;
            }
        }

        return rendered;
    }
}
