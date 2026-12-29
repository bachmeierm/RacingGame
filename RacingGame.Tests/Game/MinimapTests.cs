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

public sealed class MinimapTests : HudFixture
{
    private static readonly TrackData Files = Track.CreateCanyon().Files.Load();
    private static readonly Road Canyon = new(Files.Points);
    private static readonly StreetNetwork Streets = new(Files.Streets!);

    [Test]
    public void TheMapFollowsThePlayerWithoutAllocations()
    {
        var scene = CreateScene();
        var minimap = new Minimap(new MapPainter(new MapImage(Streets, Canyon), scene.Location!.Map));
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
        var painter = new MapPainter(new MapImage(Streets, Canyon), new RoadMap(Streets, Canyon));
        var center = new Vector2(300f, 300f);
        const float radius = 100f;
        Begin();

        foreach (var junction in Streets.Junctions)
        {
            painter.Begin(Canvas, center, radius, Streets.Origin + junction.Center, unitsPerMeter: 0.4f, Vector3.UnitX);
            painter.DrawStreets(minWidth: 3f);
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
        policeSettings: TestData.PoliceSettings);

    private void Draw(Minimap minimap, GameScene scene)
    {
        Begin();
        minimap.Draw(Canvas, scene);
        ImGui.Render();
    }
}
