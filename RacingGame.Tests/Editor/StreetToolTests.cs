using System.Numerics;
using ImGuiNET;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;

namespace RacingGame.Tests.Editor;

public sealed class StreetToolTests : GpuFixture
{
    private const float FieldOfView = 1f;

    private static readonly Vector2 WindowSize = new(1600f, 900f);

    private string folder = null!;
    private TrackFiles files = null!;
    private Renderer renderer = null!;
    private TrackEditor editor = null!;

    private StreetPlan Plan => editor.StreetPlan!;

    [SetUp]
    public void SetUp()
    {
        folder = Directory.CreateTempSubdirectory("nightshift").FullName;
        files = new TrackFiles(
            Path.Combine(folder, "road.json"),
            Path.Combine(folder, "terrain.bin"),
            Path.Combine(folder, "roadside.json"),
            Path.Combine(folder, "nature.bin"),
            Path.Combine(folder, "streets.json"));

        var side = new RoadSide(RoadShoulder.Hatched, 1f, RoadBarrier.None, SlopeWidth: 5f);
        RoadPoint[] road = [new(0, 5, 100, 10f, 0f, side, side), new(0, 5, 0, 10f, 0f, side, side)];
        StreetPoint[] junctions = [new(0, 5, 0), new(0, 5, -80), new(120, 5, -80), new(60, 5, -200)];
        var line = new StreetLine(0, 1, 10f, 2f, []);
        StreetLine[] streets =
        [
            line, line with { Start = 1, End = 2 }, line with { Start = 2, End = 3 }, line with { Start = 3, End = 1 }
        ];
        RoadFile.Save(files.RoadPath, road);
        TerrainFile.Save(files.TerrainPath, new HeightField(-200, -300, 251, 251, new float[251 * 251]));
        RoadsideFile.Save(files.RoadsidePath, []);
        NatureFile.Save(files.NaturePath, []);
        StreetFile.Save(files.StreetsPath!, new StreetPlan(junctions, streets, []));

        ImGui.CreateContext();
        OpenEditor(files.Load());
    }

    [TearDown]
    public void TearDown()
    {
        renderer.Dispose();
        ImGui.DestroyContext();
        Directory.Delete(folder, recursive: true);
    }

    [Test]
    public void DraggingMovesAJunctionWithItsStreetsButNotTheEndOfTheRoad()
    {
        var before = GetHandle(2);
        Drag(before, before + new Vector3(10f, 0f, 5f));

        Assert.That(Plan.Junctions[2].X, Is.EqualTo(130).Within(0.05));
        Assert.That(Plan.Junctions[2].Z, Is.EqualTo(-75).Within(0.05));
        Assert.That(Plan.Junctions[2].Y, Is.EqualTo(5));
        Assert.That(editor.Streets!.Junctions[2].Center.X, Is.EqualTo(130f).Within(0.05f));

        var plan = Plan;
        Drag(GetHandle(0), GetHandle(0) + new Vector3(10f, 0f, 0f));
        Assert.That(Plan, Is.SameAs(plan));

        editor.Undo();
        Assert.That(Plan.Junctions[2].X, Is.EqualTo(120));
    }

    [Test]
    public void StreetsAreAddedConnectedAndRemoved()
    {
        Click(GetHandle(2));
        Point(new WorldPosition(180, 0, -10));
        editor.Insert();
        Assert.That(Plan.Junctions, Has.Length.EqualTo(5));
        Assert.That((Plan.Streets[^1].Start, Plan.Streets[^1].End), Is.EqualTo((2, 4)));
        Assert.That(Plan.Junctions[4].X, Is.EqualTo(180).Within(0.5));

        // The new junction is selected and gets a second street.
        Click(GetHandle(1), isShiftPressed: true);
        Assert.That(Plan.Streets, Has.Length.EqualTo(6));
        Click(GetHandle(4), isShiftPressed: true);
        Assert.That(Plan.Streets, Has.Length.EqualTo(6), "They are already connected.");

        editor.RemoveSelection();
        Assert.That(Plan.Junctions, Has.Length.EqualTo(4));
        Assert.That(Plan.Streets, Has.Length.EqualTo(4));
    }

    [Test]
    public void ABendCanBecomeAJunction()
    {
        Click(new WorldPosition(60, 5, -80));
        Assert.That(editor.StreetTool.Selection, Is.EqualTo(new StreetSelection(StreetPart.Street, 1)));

        editor.StreetTool.ChangeStreet(street => street with { Width = 14f });
        editor.FinishChange();
        Point(new WorldPosition(60, 5, -70));
        editor.Insert();
        Assert.That(Plan.Streets[1].Points, Has.Length.EqualTo(1));
        Assert.That(Plan.Streets[1].Width, Is.EqualTo(14f));

        editor.StreetTool.SplitStreet();
        Update();
        Assert.That(Plan.Streets, Has.Length.EqualTo(5));
        Assert.That(editor.Streets!.Streets[4].Line.Width, Is.EqualTo(14f));
        Assert.That(editor.IsValid, editor.Message);
    }

    [Test]
    public void BlocksKeepTheirStyleInTheFile()
    {
        Click(new WorldPosition(60, 0, -120));
        Assert.That(editor.StreetTool.Selection.Part, Is.EqualTo(StreetPart.Block));

        editor.StreetTool.SetBlockStyle(editor.Streets!, BlockStyle.Villas);
        Update();
        editor.StreetTool.SetBlockStyle(editor.Streets!, BlockStyle.Harbor);
        Update();
        Assert.That(editor.Buildings, Is.Not.Empty);

        editor.Save();
        var saved = files.Load().Streets!;
        Assert.That(saved.Blocks.Single().Style, Is.EqualTo(BlockStyle.Harbor));
        Assert.That(new StreetNetwork(saved).Blocks[0].Point, Is.EqualTo(0));

        editor.StreetTool.SetBlockStyle(editor.Streets!, null);
        Assert.That(Plan.Blocks, Is.Empty);
    }

    [Test]
    public void ImpossibleStreetsAreReportedAndNotSaved()
    {
        var savedFile = File.ReadAllText(files.StreetsPath!);
        var visible = editor.Streets;
        Drag(GetHandle(2), GetHandle(1) + new Vector3(8f, 0f, 2f));

        Assert.That(editor.IsValid, Is.False);
        Assert.That(editor.Message, Is.Not.Empty);
        Assert.That(editor.Streets, Is.Not.Null);
        editor.Save();
        Assert.That(File.ReadAllText(files.StreetsPath!), Is.EqualTo(savedFile));

        editor.Undo();
        Update();
        Assert.That(editor.IsValid);
        Assert.That(visible, Is.Not.Null);
    }

    [Test]
    public void TheStreetsFollowTheEndOfTheRoad()
    {
        editor.Mode = EditorMode.Road;
        Click(RoadTool.GetHandle(editor.Points[1]));
        editor.ChangeSelection(point => point with { X = 3, Y = 6 });
        editor.FinishChange();
        Update();

        Assert.That(Plan.Junctions[0], Is.EqualTo(new StreetPoint(3, 6, 0)));
        Assert.That(editor.Streets!.Origin, Is.EqualTo(new WorldPosition(3, 6, 0)));
    }

    [Test]
    public void ABridgeIsBuiltAboveAnotherStreet()
    {
        var side = new RoadSide(RoadShoulder.Hatched, 1f, RoadBarrier.Guardrail, SlopeWidth: 5f);
        var ground = new CountryProfile(BankDegrees: 0f, side, side);
        renderer.Dispose();
        OpenEditor(files.Load() with
        {
            Streets = new StreetPlan(
                [new(0, 5, 0), new(0, 5, -160), new(-120, 14, -80), new(120, 14, -80)],
                [
                    new StreetLine(0, 1, 10f, 2f, []),
                    new StreetLine(2, 3, 10f, 1f, [new(-60, 14, -80, ground), new(60, 14, -80, ground)])
                ],
                [])
        });

        // The first bend carries the street up to the second one.
        var window = new EditorWindow(editor);
        Draw(window);
        OpenTab(window);
        Click(StreetTool.GetHandle(Plan.Streets[1].Points[0]));
        Assert.That(editor.StreetTool.Selection, Is.EqualTo(new StreetSelection(StreetPart.Bend, 1, 0)));
        Draw(window);
        editor.StreetTool.ChangeBend(bend => bend with
        {
            Country = bend.Country!.Value with { Structure = RoadStructure.Bridge }
        });
        editor.FinishChange();
        Update();
        Assert.That(editor.Structures.Pillars, Is.Not.Empty);

        // The mouse finds the bridge and not the street below it.
        Click(new WorldPosition(1, 14, -80));
        Assert.That(editor.StreetTool.Selection, Is.EqualTo(new StreetSelection(StreetPart.Street, 1)));
        editor.Insert();
        var added = Plan.Streets[1].Points[1];
        Assert.That(added.Y, Is.EqualTo(14).Within(0.1));
        Assert.That(added.Country!.Value.Structure, Is.EqualTo(RoadStructure.Bridge));

        editor.Save();
        Assert.That(files.Load().Streets!.Streets[1].Points[1], Is.EqualTo(added));
    }

    /// <summary>ImGui ends the whole process if it is used in a wrong way.</summary>
    [Test]
    public void TheWindowShowsEverySelection()
    {
        var window = new EditorWindow(editor);
        Draw(window);
        OpenTab(window);

        foreach (var place in (WorldPosition[])[GetHandle(1), new(60, 5, -80), new(60, 0, -120), new(-150, 0, 50)])
        {
            Click(place);
            Draw(window);
            Assert.That(editor.Mode, Is.EqualTo(EditorMode.Streets));
            Assert.That(editor.CreateMarkers(default), Is.Not.Empty);
        }
    }

    private void OpenEditor(TrackData track)
    {
        renderer = new Renderer(
            Device,
            (uint)Window.FramebufferSize.X,
            (uint)Window.FramebufferSize.Y,
            TestData.GraphicsSettings.Quality,
            TestData.GraphicsSettings.GetPostProcessing(),
            TestData.AtmosphereSettings.GetAtmosphere(),
            ImGui.GetIO().Fonts);
        editor = new TrackEditor(
            files, track, new SceneMeshes(renderer), new NatureView(renderer), TestData.BuildingSettings)
        {
            Mode = EditorMode.Streets
        };
    }

    /// <summary>Clicks everywhere in the upper part of the window until the tab opens.</summary>
    private void OpenTab(EditorWindow window)
    {
        editor.Mode = EditorMode.Road;

        for (var y = 60f; y < 220f; y += 10f)
        {
            for (var x = 30f; x < 330f; x += 20f)
            {
                foreach (var isPressed in (ReadOnlySpan<bool>)[false, true, false])
                {
                    ImGui.GetIO().AddMousePosEvent(x, y);
                    ImGui.GetIO().AddMouseButtonEvent(0, isPressed);
                    Draw(window);
                }

                if (editor.Mode == EditorMode.Streets)
                {
                    return;
                }
            }
        }

        Assert.Fail("There is no tab for streets.");
    }

    private static EditorInput CreateInput(WorldPosition target, bool isPressed, bool isShiftPressed)
    {
        // From above, so that nothing is in the way.
        var camera = new Pose(
            target + new Vector3(0f, 60f, 40f),
            Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.Atan2(60f, 40f)));
        var mouse = GetMouse(camera, target);

        return new EditorInput(
            camera, MouseRay.Create(camera, FieldOfView, mouse, WindowSize), mouse, isPressed, isShiftPressed, false);
    }

    private static Vector2 GetMouse(in Pose camera, WorldPosition target)
    {
        var offset = Vector3.Transform(target - camera.Position, Quaternion.Inverse(camera.Orientation));
        var scale = WindowSize.Y / (2f * MathF.Tan(FieldOfView / 2f) * -offset.Z);

        return WindowSize / 2f + new Vector2(offset.X, -offset.Y) * scale;
    }

    private static void Draw(EditorWindow window)
    {
        ImGui.GetIO().DisplaySize = WindowSize;
        ImGui.NewFrame();
        window.Draw(scale: 1f);
        ImGui.Render();
    }

    private WorldPosition GetHandle(int junction) => StreetTool.GetHandle(Plan.Junctions[junction]);

    private void Update() => Point(new WorldPosition(-150, 0, 50));

    private void Point(WorldPosition target) => editor.Update(CreateInput(target, false, false), 0.01f);

    private void Click(WorldPosition target, bool isShiftPressed = false)
    {
        editor.Update(CreateInput(target, false, isShiftPressed), 0.01f);
        editor.Update(CreateInput(target, true, isShiftPressed), 0.01f);
        editor.Update(CreateInput(target, false, isShiftPressed), 0.01f);
    }

    private void Drag(WorldPosition from, WorldPosition to)
    {
        var start = CreateInput(from, true, false);
        var mouse = GetMouse(start.Camera, to);
        var end = start with
        {
            MousePosition = mouse, Ray = MouseRay.Create(start.Camera, FieldOfView, mouse, WindowSize)
        };
        editor.Update(start, 0.01f);
        editor.Update(end, 0.01f);
        editor.Update(end with { IsPressed = false }, 0.01f);
    }
}
