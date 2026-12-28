using System.Numerics;
using ImGuiNET;
using NUnit.Framework;
using RacingGame.Simulation.Vehicles;
using RacingGame.Tuning;

namespace RacingGame.Tests.Game;

/// <summary>Operates the panel with a simulated mouse. Needs no window and no GPU.</summary>
public sealed class TuningPanelTests
{
    private static readonly Vector2 WindowSize = new(600f, 400f);

    private string path = null!;
    private SettingsFile<VehicleSettings> file = null!;
    private TuningPanel<VehicleSettings> panel = null!;
    private VehicleSettings current = null!;

    [SetUp]
    public void SetUp()
    {
        path = Path.GetTempFileName();
        file = new SettingsFile<VehicleSettings>(path);
        file.Save(TestData.CarSettings);
        current = TestData.CarSettings;
        panel = new TuningPanel<VehicleSettings>(
            "Car", file, current, copy: values => values with { }, onChanged: values => current = values);

        ImGui.CreateContext();
        var io = ImGui.GetIO();
        io.DisplaySize = WindowSize;
        io.DeltaTime = 0.01f;
        io.Fonts.GetTexDataAsRGBA32(out nint _, out _, out _);
        DrawFrame();
        DrawFrame();
    }

    [TearDown]
    public void TearDown()
    {
        ImGui.DestroyContext();
        File.Delete(path);
    }

    [Test]
    public void SliderChangesOnlyItsOwnValueAndSaveStoresIt()
    {
        DragFirstSlider();
        var changed = current;

        Assert.That(changed.Mass, Is.Not.EqualTo(TestData.CarSettings.Mass));
        Assert.That(changed with { Mass = TestData.CarSettings.Mass }, Is.EqualTo(TestData.CarSettings));
        Assert.That(file.Load(), Is.EqualTo(TestData.CarSettings), "Nothing is saved before the button is clicked.");

        ClickButton("Save");
        Assert.That(file.Load(), Is.EqualTo(changed));
    }

    [Test]
    public void LoadRestoresTheSavedValues()
    {
        DragFirstSlider();
        ClickButton("Load saved values");

        Assert.That(current, Is.EqualTo(TestData.CarSettings));
    }

    [Test]
    public void InvalidFileKeepsTheCurrentValues()
    {
        DragFirstSlider();
        var changed = current;
        File.WriteAllText(path, "{ broken");

        ClickButton("Load saved values");

        Assert.That(current, Is.EqualTo(changed));
    }

    private void DrawFrame()
    {
        ImGui.NewFrame();
        ImGui.SetNextWindowPos(Vector2.Zero);
        ImGui.SetNextWindowSize(WindowSize);
        ImGui.Begin("Test", ImGuiWindowFlags.NoSavedSettings);
        ImGui.BeginTabBar("Tabs");
        panel.Draw();
        ImGui.EndTabBar();
        ImGui.End();
        ImGui.Render();
    }

    /// <summary>Drags to the right in ever lower rows until a slider reacts.</summary>
    private void DragFirstSlider()
    {
        var initial = current;

        for (var y = 80f; y < WindowSize.Y && current == initial; y += 6f)
        {
            Drag(new Vector2(60f, y), new Vector2(200f, y));
        }

        Assert.That(current, Is.Not.EqualTo(initial), "No slider was found.");
    }

    private void ClickButton(string label)
    {
        // The buttons are in the row below the title and the tabs.
        var style = ImGui.GetStyle();
        var row = ImGui.GetFontSize() + style.FramePadding.Y * 2f;
        var y = row + style.WindowPadding.Y + row + style.ItemSpacing.Y * 1.5f + row / 2f;
        var saveWidth = ImGui.CalcTextSize("Save").X + style.FramePadding.X * 2f;
        var x = style.WindowPadding.X + (label == "Save" ? 0f : saveWidth + style.ItemSpacing.X) + 10f;

        Drag(new Vector2(x, y), new Vector2(x, y));
    }

    private void Drag(Vector2 from, Vector2 to)
    {
        var io = ImGui.GetIO();
        io.AddMousePosEvent(from.X, from.Y);
        DrawFrame();
        io.AddMouseButtonEvent(0, true);
        DrawFrame();
        io.AddMousePosEvent(to.X, to.Y);
        DrawFrame();
        io.AddMouseButtonEvent(0, false);
        DrawFrame();
    }
}
