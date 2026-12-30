using System.Numerics;
using ImGuiNET;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Hud;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class MapTests : HudFixture
{
    private const float FrameTime = 1f / 60f;

    private static readonly TrackData Files = Track.CreateCanyon().Files.Load();
    private static readonly Road Canyon = new(Files.Points);
    private static readonly StreetNetwork Streets = new(Files.Streets!);

    [Test]
    public void TheMapFollowsThePlayerWithoutAllocations()
    {
        var scene = CreateScene();
        var minimap = new Minimap(new MapPainter(new MapImage(Streets, Canyon, "Canyon"), scene.Location!.Map));
        Draw(minimap, scene);
        scene.Player.Reset(Canyon.Samples[2000].GetPose(Vehicle.RecoveryHeight), Vector3.Zero);

        // The first frame may allocate in the runtime.
        Draw(minimap, scene);
        var allocated = Allocations.StartMeasuring();
        Draw(minimap, scene);
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
    }

    [Test]
    public void NothingIsDrawnOutsideOfTheCircle()
    {
        var painter = new MapPainter(new MapImage(Streets, Canyon, "Canyon"), new RoadMap(Streets, Canyon));
        var center = new Vector2(300f, 300f);
        const float radius = 100f;
        Begin();

        foreach (var junction in Streets.Junctions)
        {
            painter.Begin(Canvas, center, radius, Streets.Origin + junction.Center, unitsPerMeter: 0.4f, Vector3.UnitX);
            painter.DrawStreets(minWidth: 3f, HudColors.Gray, HudColors.White);
        }

        var vertices = ImGui.GetBackgroundDrawList().VtxBuffer;
        Assert.That(vertices.Size, Is.GreaterThan(1000));

        for (var i = 0; i < vertices.Size; i++)
        {
            // Half of the widest line may reach over the edge, where the rim covers it.
            var point = vertices[i].pos / (WindowSize.Y / HudCanvas.Height);
            Assert.That(Vector2.Distance(point, center), Is.LessThan(radius + 9f));
        }

        ImGui.Render();
    }

    [Test]
    public void TheBigMapDoesNotAllocate()
    {
        var scene = CreateScene();
        var screen = CreateScreen(scene);
        scene.SetTarget(Canyon.Samples[1000].Center);

        // From the whole quarter to a single junction.
        foreach (var zoom in new[] { -20f, 0f, 20f })
        {
            screen.Update(new MapInput(Zoom: zoom), WindowSize, deltaTime: 1f);
            Draw(screen, scene);
            var allocated = Allocations.StartMeasuring();
            screen.Update(new MapInput(Move: Vector2.One), WindowSize, FrameTime);
            Draw(screen, scene);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
        }
    }

    [Test]
    public void ZoomingKeepsThePlaceUnderTheMouse()
    {
        var scene = CreateScene();
        var screen = CreateScreen(scene);
        var pointer = WindowSize * new Vector2(0.8f, 0.3f);
        screen.Update(new MapInput(Pointer: pointer), WindowSize, FrameTime);
        var before = screen.GetCursorPlace();

        for (var i = 0; i < 60; i++)
        {
            screen.Update(new MapInput(Pointer: pointer, Wheel: i < 3 ? 1f : 0f), WindowSize, FrameTime);
        }

        Assert.That((screen.GetCursorPlace() - before).Length(), Is.LessThan(0.5f));
        Assert.That(before, Is.Not.EqualTo(scene.Player.Body.Pose.Position));
    }

    [Test]
    public void AChosenTargetShowsTheWayUntilThePlayerArrives()
    {
        var scene = CreateScene();
        var street = TestData.GetStreet(Streets, "Laternenstraße");
        var target = street.Samples[20].Center;

        // A click next to the street is enough.
        scene.SetTarget(target + new Vector3(3f, 0f, 3f));
        Assert.That(scene.Guide!.Target, Is.Not.Null);
        Assert.That((scene.Guide.Target!.Value - target).Length(), Is.LessThan(6f));
        Assert.That(scene.Guide.Route.Legs.Length, Is.GreaterThan(1));

        scene.Player.Reset(street.Samples[25].GetPose(Vehicle.RecoveryHeight), Vector3.Zero);

        for (var i = 0; i < 60; i++)
        {
            scene.Step();
        }

        Assert.That(scene.Guide.Target, Is.Null);
        Assert.That(scene.Guide.Route.Legs.Length, Is.Zero);
    }

    private static MapScreen CreateScreen(GameScene scene)
    {
        var image = new MapImage(Streets, Canyon, "Canyon");
        var screen = new MapScreen(image, new MapPainter(image, scene.Location!.Map));
        screen.Open(scene.Player.Body.Pose.Position);

        return screen;
    }

    private void Draw(MapScreen screen, GameScene scene)
    {
        Begin();
        screen.Draw(Canvas, scene);
        ImGui.Render();
    }

    private static GameScene CreateScene() => new(
        TestData.CarSettings,
        TestData.BarrierSettings,
        Canyon,
        TerrainFitting.Fit(Files.Terrain, Canyon, Streets),
        new SceneObjects(),
        [],
        [],
        Streets,
        [],
        Streets.GetStartPose(),
        TestData.ExhaustSettings,
        trafficSettings: TestData.TrafficSettings,
        policeSettings: TestData.PoliceSettings,
            rivalSettings: TestData.RivalSettings);

    private void Draw(Minimap minimap, GameScene scene)
    {
        Begin();
        minimap.Draw(Canvas, scene);
        ImGui.Render();
    }
}
