using System.Numerics;
using ImGuiNET;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Tuning;

namespace RacingGame.Tests.Editor;

/// <summary>Uses the editor like a player with a mouse, on copies of the shipped files.</summary>
public sealed class TrackEditorTests : GpuFixture
{
    private const float FieldOfView = 1f;

    private static readonly Vector2 WindowSize = new(1600f, 900f);

    private string folder = null!;
    private TrackFiles files = null!;
    private Renderer renderer = null!;
    private TrackEditor editor = null!;

    [SetUp]
    public void SetUp()
    {
        folder = Directory.CreateTempSubdirectory("nightshift").FullName;
        files = new TrackFiles(
            Path.Combine(folder, "road.json"),
            Path.Combine(folder, "terrain.bin"),
            Path.Combine(folder, "roadside.json"),
            Path.Combine(folder, "nature.bin"));
        File.Copy(DataFolder.GetPath("test-road.json"), files.RoadPath);
        File.Copy(DataFolder.GetPath("test-terrain.bin"), files.TerrainPath);
        File.Copy(DataFolder.GetPath("test-roadside.json"), files.RoadsidePath);
        File.Copy(DataFolder.GetPath("test-nature.bin"), files.NaturePath);

        ImGui.CreateContext();
        renderer = new Renderer(
            Device,
            (uint)Window.FramebufferSize.X,
            (uint)Window.FramebufferSize.Y,
            TestData.GraphicsSettings.Quality,
            TestData.GraphicsSettings.GetPostProcessing(),
            TestData.AtmosphereSettings.GetAtmosphere(),
            ImGui.GetIO().Fonts);
        editor = new TrackEditor(
            files,
            files.Load(),
            new SceneMeshes(renderer),
            new NatureView(renderer),
            TestData.BuildingSettings);
    }

    [TearDown]
    public void TearDown()
    {
        renderer.Dispose();
        ImGui.DestroyContext();
        Directory.Delete(folder, recursive: true);
    }

    [Test]
    public void DraggingMovesAPointHorizontally()
    {
        var before = editor.Points[10];
        Drag(before, before with { X = before.X + 6, Z = before.Z - 4 }, isShiftPressed: false);
        var after = editor.Points[10];

        Assert.That(after.X, Is.EqualTo(before.X + 6).Within(0.05));
        Assert.That(after.Z, Is.EqualTo(before.Z - 4).Within(0.05));
        Assert.That(after.Y, Is.EqualTo(before.Y));
        Assert.That(editor.Selection, Is.EqualTo(new PointSelection(10, 1)));
        Assert.That(IsOnRoad(after));

        editor.Undo();
        Assert.That(editor.Points[10], Is.EqualTo(before));
    }

    [Test]
    public void DraggingWithShiftOnlyChangesTheHeight()
    {
        var before = editor.Points[10];
        Drag(before, before with { Y = before.Y + 3 }, isShiftPressed: true);
        var after = editor.Points[10];

        Assert.That(after.Y, Is.EqualTo(before.Y + 3).Within(0.05));
        Assert.That((after.X, after.Z), Is.EqualTo((before.X, before.Z)));
    }

    [Test]
    public void ClicksWithShiftSelectAPartThatChangesTogether()
    {
        Click(editor.Points[9], isShiftPressed: false);
        Click(editor.Points[12], isShiftPressed: true);
        Assert.That(editor.Selection, Is.EqualTo(new PointSelection(9, 4)));

        var before = editor.Points;
        editor.ChangeSelection(point => point with { Width = 12f });
        editor.FinishChange();

        for (var i = 0; i < before.Length; i++)
        {
            Assert.That(editor.Points[i].Width, Is.EqualTo(i is >= 9 and <= 12 ? 12f : before[i].Width));
        }
    }

    [Test]
    public void ClicksOnWindowsDoNothing()
    {
        Click(editor.Points[9], isShiftPressed: false);
        var other = editor.Points[12];
        editor.Update(CreateInput(other, other, false, isPressed: false, isOverWindow: true), 0.01f);

        Assert.That(editor.Selection, Is.EqualTo(new PointSelection(9, 1)));
    }

    [Test]
    public void InvalidRoadsAreReportedAndNotSaved()
    {
        var savedFile = File.ReadAllText(files.RoadPath);
        Click(editor.Points[10], isShiftPressed: false);
        editor.ChangeSelection(point => point with { Y = 500 });
        editor.FinishChange();
        Update();

        Assert.That(editor.IsRoadValid, Is.False);
        Assert.That(editor.Message, Does.Contain("steep"));

        editor.Save();
        Assert.That(File.ReadAllText(files.RoadPath), Is.EqualTo(savedFile));

        editor.Undo();
        Update();
        Assert.That(editor.IsRoadValid);
        Assert.That(editor.Message, Is.Empty);
    }

    [Test]
    public void SavedTracksLoadAgainWithoutChanges()
    {
        Click(editor.Points[10], isShiftPressed: false);
        editor.Insert();
        editor.Mode = EditorMode.Terrain;
        Paint(seconds: 0.5f);
        editor.Save();

        Assert.That(editor.HasUnsavedChanges, Is.False);

        var loaded = files.Load();
        Assert.That(loaded.Points, Is.EqualTo(editor.Points));
        Assert.That(
            TerrainFitting.Fit(loaded.Terrain, editor.Road).Heights.SequenceEqual(editor.Terrain.Heights));
        Assert.That(
            loaded.Terrain.Heights.SequenceEqual(TerrainFile.Load(DataFolder.GetPath("test-terrain.bin")).Heights),
            Is.False);

        editor.Undo();
        Assert.That(editor.HasUnsavedChanges);
    }

    [Test]
    public void OneStrokeOfTheBrushIsOneStep()
    {
        editor.Mode = EditorMode.Terrain;
        var before = editor.Terrain.Heights.ToArray();
        Paint(seconds: 0.5f);
        Assert.That(editor.Terrain.Heights.SequenceEqual(before), Is.False);

        editor.Undo();
        Update();
        Assert.That(editor.Terrain.Heights.SequenceEqual(before));
        Assert.That(editor.CanUndo, Is.False);
    }

    [Test]
    public void ClosingWithUnsavedChangesNeedsASecondAttempt()
    {
        Assert.That(editor.ConfirmsClosing());

        Click(editor.Points[10], isShiftPressed: false);
        editor.RemoveSelection();
        Assert.That(editor.ConfirmsClosing(), Is.False);
        Assert.That(editor.Message, Does.Contain("unsaved"));
        Assert.That(editor.ConfirmsClosing());
    }

    /// <summary>ImGui ends the whole process if it is used in a wrong way.</summary>
    [Test]
    public void TheWindowShowsEverySelection()
    {
        var window = new EditorWindow(editor);
        Draw(window);

        Click(editor.Points[10], isShiftPressed: false);
        Draw(window);

        Click(editor.Points[12], isShiftPressed: true);
        Draw(window);

        editor.ChangeSelection(point => point with { Y = 500 });
        Update();
        Draw(window);

        Assert.That(editor.Selection, Is.EqualTo(new PointSelection(10, 3)));
        Assert.That(editor.CanUndo, "The window must finish changes.");
    }

    [Test]
    public void ObjectsArePlacedBelowTheMouseAndTurnedTowardsTheDrivers()
    {
        var before = editor.Objects;
        PlaceObject(RoadsideKind.RightCurveSign, editor.Points[10]);

        Assert.That(editor.Objects, Has.Length.EqualTo(before.Length + 1));
        Assert.That(editor.RoadsideTool.Selection, Is.EqualTo(before.Length));

        var item = editor.Objects[^1];
        var position = new WorldPosition(item.X, editor.Points[10].Y, item.Z);
        var sample = editor.Road.Samples[editor.Road.FindClosestSample(position)];
        var front = Vector3.Transform(Vector3.UnitZ, editor.Roadside[^1].Pose.Orientation);
        Assert.That((position - editor.Points[10].GetPosition()).Length(), Is.LessThan(1f));
        Assert.That(Vector3.Dot(front, sample.Forward), Is.LessThan(-0.98f));

        editor.Undo();
        Assert.That(editor.Objects, Is.SameAs(before));
    }

    [Test]
    public void DraggingMovesAnObjectAndWithShiftTurnsIt()
    {
        PlaceObject(RoadsideKind.WarningBoard, editor.Points[10]);
        var terrain = editor.Terrain;
        var start = editor.Objects[^1];
        var handle = RoadsideTool.GetHandle(editor.Roadside[^1]);

        Drag(handle, handle with { X = handle.X + 2, Z = handle.Z - 1 }, isShiftPressed: false);
        var moved = editor.Objects[^1];
        Assert.That(moved.X, Is.EqualTo(start.X + 2).Within(0.05));
        Assert.That(moved.Z, Is.EqualTo(start.Z - 1).Within(0.05));
        Assert.That(moved.YawDegrees, Is.EqualTo(start.YawDegrees));

        handle = RoadsideTool.GetHandle(editor.Roadside[^1]);
        Drag(handle, handle with { X = handle.X + 2 }, isShiftPressed: true);
        var turned = editor.Objects[^1];
        Assert.That((turned.X, turned.Z), Is.EqualTo((moved.X, moved.Z)));
        Assert.That(turned.YawDegrees, Is.Not.EqualTo(moved.YawDegrees));
        Assert.That(turned.YawDegrees, Is.InRange(0f, 360f));

        // Fitting the terrain again would take too long for every movement of the mouse.
        Assert.That(editor.Terrain, Is.SameAs(terrain));

        editor.Undo();
        Assert.That(editor.Objects[^1], Is.EqualTo(moved));
        editor.Undo();
        Assert.That(editor.Objects[^1], Is.EqualTo(start));
    }

    [Test]
    public void ObjectsCanBeRemovedSavedAndLoaded()
    {
        PlaceObject(RoadsideKind.Lantern, editor.Points[10]);
        PlaceObject(RoadsideKind.WarningBoard, editor.Points[12]);
        editor.RemoveSelection();
        Assert.That(editor.Objects[^1].Kind, Is.EqualTo(RoadsideKind.Lantern));
        Assert.That(editor.RoadsideTool.Selection, Is.Null);

        var savedRoad = File.GetLastWriteTimeUtc(files.RoadPath);
        editor.Save();

        Assert.That(editor.HasUnsavedChanges, Is.False);
        Assert.That(files.Load().Roadside, Is.EqualTo(editor.Objects));
        Assert.That(File.GetLastWriteTimeUtc(files.RoadPath), Is.EqualTo(savedRoad));
    }

    [Test]
    public void ObjectsFollowTheHeightOfTheRoad()
    {
        PlaceObject(RoadsideKind.Lantern, editor.Points[10]);
        var before = editor.Roadside[^1].Pose.Position.Y;

        editor.Mode = EditorMode.Road;
        Click(editor.Points[10], isShiftPressed: false);
        editor.ChangeSelection(point => point with { Y = point.Y + 1 });
        editor.FinishChange();
        Update();

        Assert.That(editor.Roadside[^1].Pose.Position.Y, Is.EqualTo(before + 1).Within(0.1));
    }

    [Test]
    public void TheWindowShowsTheSelectedObject()
    {
        var window = new EditorWindow(editor);
        Draw(window);
        OpenTab(window, EditorMode.Roadside);
        Draw(window);

        PlaceObject(RoadsideKind.Lantern, editor.Points[10]);
        Draw(window);

        editor.Undo();
        Update();
        Draw(window);
        Assert.That(editor.Mode, Is.EqualTo(EditorMode.Roadside));
        Assert.That(editor.RoadsideTool.Selection, Is.Null);
    }

    [Test]
    public void PlantingKeepsItsDistanceAndIsOneStep()
    {
        var terrain = editor.Terrain;
        PaintNature(frames: 60, isShiftPressed: false);

        var objects = editor.Nature;

        // The places are random. Fewer than six circles of the distance cannot cover the area of the brush.
        Assert.That(objects, Has.Length.GreaterThan(5));
        Assert.That(objects.All(item => item.Kind == NatureKind.DeadTree));
        Assert.That(editor.Terrain, Is.SameAs(terrain));

        for (var i = 1; i < objects.Length; i++)
        {
            var closest = objects.Take(i).Min(item => (item.Position - objects[i].Position).Length());
            Assert.That(closest, Is.GreaterThan(editor.NaturePaint.Distance * 0.99f));
        }

        editor.Undo();
        Update();
        Assert.That(editor.Nature, Is.Empty);
        Assert.That(editor.CanUndo, Is.False);
    }

    [Test]
    public void ShiftErasesNatureAndOnlyChangedFilesAreSaved()
    {
        PaintNature(frames: 60, isShiftPressed: false);
        var savedRoad = File.GetLastWriteTimeUtc(files.RoadPath);
        editor.Save();
        Assert.That(editor.Message, Is.Empty);
        Assert.That(files.Load().Nature, Has.Length.EqualTo(editor.Nature.Length));
        Assert.That(File.GetLastWriteTimeUtc(files.RoadPath), Is.EqualTo(savedRoad));

        PaintNature(frames: 1, isShiftPressed: true);
        Assert.That(editor.Nature, Is.Empty);
        Assert.That(editor.HasUnsavedChanges);
    }

    [Test]
    public void NothingCanBePlantedOnTheRoad()
    {
        editor.NaturePaint.Radius = 2f;
        PaintNature(frames: 30, isShiftPressed: false, editor.Points[10].GetPosition());

        Assert.That(editor.Nature, Is.Empty);
        Assert.That(editor.HasUnsavedChanges, Is.False);
    }

    [Test]
    public void TheWindowHasATabForNature()
    {
        var window = new EditorWindow(editor);
        Draw(window);
        OpenTab(window, EditorMode.Nature);
        Draw(window);

        Assert.That(editor.Mode, Is.EqualTo(EditorMode.Nature));
    }

    /// <summary>Holds the button for some frames.</summary>
    private void PaintNature(int frames, bool isShiftPressed, WorldPosition? target = null)
    {
        editor.Mode = EditorMode.Nature;
        editor.NaturePaint.Kind = NatureKind.DeadTree;
        editor.NaturePaint.Distance = 3f;

        // Between two parts of the road.
        var place = target ?? new WorldPosition(20, 40, 245);

        for (var i = 0; i < frames; i++)
        {
            editor.Update(CreateInput(place, place, isShiftPressed, isPressed: true), 0.01f);
        }

        editor.Update(CreateInput(place, place, isShiftPressed, isPressed: false), 0.01f);
    }

    /// <summary>Clicks everywhere in the upper part of the window until the tab opens.</summary>
    private void OpenTab(EditorWindow window, EditorMode mode)
    {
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

                if (editor.Mode == mode)
                {
                    return;
                }
            }
        }

        Assert.Fail($"There is no tab for {mode}.");
    }

    private void PlaceObject(RoadsideKind kind, RoadPoint point)
    {
        editor.Mode = EditorMode.Roadside;
        editor.RoadsideTool.NewKind = kind;
        var position = point.GetPosition();
        editor.Update(CreateInput(position, position, isShiftPressed: false, isPressed: false), 0.01f);
        editor.Insert();
        editor.Update(CreateInput(position, position, isShiftPressed: false, isPressed: false), 0.01f);
    }

    private static void Draw(EditorWindow window)
    {
        ImGui.GetIO().DisplaySize = WindowSize;

        // A new window only appears in its second frame.
        for (var i = 0; i < 3; i++)
        {
            ImGui.NewFrame();
            window.Draw(scale: 1f);
            ImGui.Render();
        }

        Assert.That(ImGui.GetDrawData().TotalVtxCount, Is.GreaterThan(0));
    }

    private bool IsOnRoad(RoadPoint point) =>
        editor.Road.Samples.ToArray().Any(sample => (sample.Center - point.GetPosition()).Length() < 0.01f);

    private void Click(RoadPoint point, bool isShiftPressed)
    {
        editor.Update(CreateInput(point, point, isShiftPressed, isPressed: true), 0.01f);
        editor.Update(CreateInput(point, point, isShiftPressed, isPressed: false), 0.01f);
    }

    private void Drag(RoadPoint start, RoadPoint end, bool isShiftPressed) =>
        Drag(RoadTool.GetHandle(start), RoadTool.GetHandle(end), isShiftPressed);

    private void Drag(WorldPosition start, WorldPosition end, bool isShiftPressed)
    {
        editor.Update(CreateInput(start, start, isShiftPressed, isPressed: true), 0.01f);

        for (var i = 1; i <= 5; i++)
        {
            var target = start with
            {
                X = double.Lerp(start.X, end.X, i / 5.0),
                Y = double.Lerp(start.Y, end.Y, i / 5.0),
                Z = double.Lerp(start.Z, end.Z, i / 5.0)
            };
            editor.Update(CreateInput(start, target, isShiftPressed, isPressed: true), 0.01f);
        }

        editor.Update(CreateInput(start, end, isShiftPressed, isPressed: false), 0.01f);
    }

    private void Paint(float seconds)
    {
        // Between two parts of the road.
        var target = new RoadPoint(20, 40, 245, 0f, 0f, default, default);

        for (var time = 0f; time < seconds; time += 0.05f)
        {
            editor.Update(CreateInput(target, target, false, isPressed: true), 0.05f);
        }

        Update();
    }

    private void Update()
    {
        var point = editor.Points[0];
        editor.Update(CreateInput(point, point, false, isPressed: false), 0.01f);
    }

    /// <param name="view">What the camera looks at.</param>
    /// <param name="target">The point whose handle is below the mouse.</param>
    /// <param name="isShiftPressed">Holds the Shift key.</param>
    /// <param name="isPressed">Holds the mouse button.</param>
    /// <param name="isOverWindow">Puts a window below the mouse.</param>
    private static EditorInput CreateInput(
        RoadPoint view,
        RoadPoint target,
        bool isShiftPressed,
        bool isPressed,
        bool isOverWindow = false) => CreateInput(
            RoadTool.GetHandle(view), RoadTool.GetHandle(target), isShiftPressed, isPressed, isOverWindow);

    private static EditorInput CreateInput(
        WorldPosition view,
        WorldPosition target,
        bool isShiftPressed,
        bool isPressed,
        bool isOverWindow = false)
    {
        var orientation = Quaternion.CreateFromYawPitchRoll(0.4f, -0.7f, 0f);
        var forward = Vector3.Transform(-Vector3.UnitZ, orientation);
        var camera = new Pose(view + forward * -30f, orientation);

        // The opposite of what the editor calculates.
        var offset = Vector3.Transform(
            target - camera.Position, Quaternion.Conjugate(orientation));
        var height = MathF.Tan(FieldOfView / 2f);
        var mouse = new Vector2(
            (offset.X / -offset.Z / (height * WindowSize.X / WindowSize.Y) + 1f) / 2f * WindowSize.X,
            (1f - offset.Y / -offset.Z / height) / 2f * WindowSize.Y);

        return new EditorInput(
            camera,
            MouseRay.Create(camera, FieldOfView, mouse, WindowSize),
            mouse,
            isPressed,
            isShiftPressed,
            isOverWindow);
    }
}
