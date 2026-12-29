using System.Numerics;
using ImGuiNET;
using NUnit.Framework;
using RacingGame.Hud;
using RacingGame.Rendering;

namespace RacingGame.Tests.Game;

public sealed class MenuTests : HudFixture
{
    private static readonly GameScene Scene = TestData.CreateScene();

    private PlayerOptions options = null!;

    [SetUp]
    public void SetUpOptions() =>
        options = new PlayerOptions { Quality = GraphicsQuality.High, Volume = 1f, IsFullscreen = false };

    [Test]
    public void LinesThatCannotBeUsedAreSkipped()
    {
        var menu = CreateMenu();

        // The scene has neither a map nor a race, so the options come right after the first line, and quitting is last.
        Update(menu, new MenuInput(Vertical: 1));
        Assert.That(Update(menu, new MenuInput(Vertical: 1, Confirms: true)), Is.EqualTo(PauseCommand.Quit));
        Assert.That(Update(menu, new MenuInput(Vertical: 1, Confirms: true)), Is.EqualTo(PauseCommand.Resume));
    }

    [Test]
    public void OptionsChangeInSteps()
    {
        var menu = CreateMenu();
        Assert.That(Update(menu, new MenuInput(Vertical: 1, Confirms: true)), Is.EqualTo(PauseCommand.None));

        Update(menu, new MenuInput(Horizontal: 1));
        Assert.That(options.Quality, Is.EqualTo(GraphicsQuality.Ultra));
        Update(menu, new MenuInput(Horizontal: 1));
        Assert.That(options.Quality, Is.EqualTo(GraphicsQuality.Low));

        Update(menu, new MenuInput(Vertical: 1, Horizontal: 1));
        Assert.That(options.Volume, Is.EqualTo(1f));
        Update(menu, new MenuInput(Horizontal: -1));
        Assert.That(options.Volume, Is.EqualTo(0.9f).Within(0.001f));

        Update(menu, new MenuInput(Vertical: 1, Confirms: true));
        Assert.That(options.IsFullscreen);
    }

    [Test]
    public void GoingBackLeavesTheOptionsBeforeTheMenu()
    {
        var menu = CreateMenu();
        Update(menu, new MenuInput(Vertical: 1, Confirms: true));

        Assert.That(Update(menu, new MenuInput(GoesBack: true)), Is.EqualTo(PauseCommand.None));
        Assert.That(Update(menu, new MenuInput(GoesBack: true)), Is.EqualTo(PauseCommand.Resume));
    }

    [Test]
    public void TheMouseSelectsAndUsesALine()
    {
        var list = new MenuList(new Vector2(100f, 200f), width: 500f);
        MenuEntry[] entries = [new("A"), new("B", IsEnabled: false), new("C", Value: "1")];
        list.Open();

        Assert.That(Click(120f, 280f), Is.Zero);
        Assert.That(list.Selected, Is.Zero, "The line in the middle cannot be used.");
        Assert.That(Click(560f, 360f), Is.EqualTo(1), "The right arrow.");
        Assert.That(list.Selected, Is.EqualTo(2));
        Assert.That(Click(330f, 360f), Is.EqualTo(-1), "The left arrow.");

        int Click(float x, float y) =>
            list.Update(new MenuInput(Pointer: new Vector2(x, y), Clicks: true), entries, unit: 1f);
    }

    [Test]
    public void TheMenuDoesNotAllocate()
    {
        var menu = CreateMenu();
        Frame();
        var allocated = Allocations.StartMeasuring();
        Frame();
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);

        void Frame()
        {
            Update(menu, new MenuInput(Vertical: 1));
            Begin();
            menu.Draw(Canvas);
            ImGui.Render();
        }
    }

    [Test]
    public void AHeldDirectionRepeatsAfterAWhile()
    {
        var press = default(RepeatedPress);
        var steps = 0;

        for (var i = 0; i < 60; i++)
        {
            steps += press.Update(direction: 1, deltaTime: 1f / 60f);

            if (i == 15)
            {
                Assert.That(steps, Is.EqualTo(1), "A short press is one step.");
            }
        }

        Assert.That(steps, Is.InRange(5, 8));
        Assert.That(press.Update(direction: 0, deltaTime: 1f), Is.Zero);
    }

    private static PauseMenu CreateMenu()
    {
        var menu = new PauseMenu();
        menu.Open();

        return menu;
    }

    private PauseCommand Update(PauseMenu menu, in MenuInput input) =>
        menu.Update(input, Scene, ref options, WindowSize);
}
