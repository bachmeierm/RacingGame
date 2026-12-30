using System.Numerics;
using ImGuiNET;
using NUnit.Framework;
using RacingGame.Hud;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class WorkshopVisitTests : HudFixture
{
    private readonly GameScene scene = TestData.CreateScene();

    private Career career = null!;
    private CarTuning tuning = null!;
    private CarStyling styling = null!;
    private WorkshopScreen screen = null!;
    private WorkshopCamera camera = null!;
    private WorkshopVisit visit = null!;
    private Hideout hideout = null!;

    [SetUp]
    public void Enter()
    {
        career = new Career(TestData.ProgressSettings, TestData.StreetRacePlans, money: 5000);
        tuning = new CarTuning(TestData.TuningCatalog, career, TestData.CarSettings);
        scene.Player.ApplySettings(tuning.Car);
        styling = new CarStyling(TestData.StyleCatalog, career, CarStyle.Stock);
        screen = new WorkshopScreen(tuning, styling, career);
        camera = new WorkshopCamera();
        visit = new WorkshopVisit(tuning, styling, screen, camera);
        var workshop = Workshop.Find(
        [
            new Building(
                BuildingKind.Workshop,
                default,
                Vector3.UnitZ,
                Workshop.HalfWidth,
                Workshop.HalfDepth,
                Workshop.RoofHeight,
                Foundation: 0f,
                Seed: 0)
        ])!;
        hideout = new Hideout(workshop, workshop.CreateGate(), scene.Player);
        visit.Open();
    }

    [Test]
    public void ANewPartIsPaidMountedAndTriedOut()
    {
        Select(TuningPart.Tires);
        Assert.That(camera.View, Is.EqualTo(WorkshopView.Tires));
        Assert.That(visit.CarInput.Burnout, Is.False);

        var price = tuning.GetPrice(TuningPart.Tires);
        Update(new MenuInput(Confirms: true));
        Assert.That(career.Money.Saved, Is.EqualTo(5000 - price));
        Assert.That(scene.Player.Settings, Is.SameAs(tuning.Car));
        Assert.That(scene.Player.Settings.RearGrip, Is.GreaterThan(TestData.CarSettings.RearGrip));
        Assert.That(visit.CarInput.Burnout);

        for (var i = 0; i < 120; i++)
        {
            Update(default);
        }

        Assert.That(visit.CarInput.Burnout, Is.False);
        Assert.That(visit.CarInput.Handbrake);
    }

    [Test]
    public void ALockedPartChangesNothing()
    {
        Select(TuningPart.Turbo);
        Update(new MenuInput(Confirms: true));

        Assert.That(career.Money.Saved, Is.EqualTo(5000));
        Assert.That(tuning.GetStage(TuningPart.Turbo), Is.Zero);
        Assert.That(visit.CarInput.Burnout, Is.False);
    }

    [Test]
    public void BothWaysLeadOut([Values] bool usesLastLine)
    {
        Assert.That(visit.IsOpen);

        if (usesLastLine)
        {
            Update(new MenuInput(Vertical: -1));
        }

        Update(new MenuInput(Confirms: usesLastLine, GoesBack: !usesLastLine));
        Assert.That(visit.IsOpen, Is.False);
        Assert.That(career.Money.Saved, Is.EqualTo(5000));
    }

    [Test]
    public void APartIsVisibleBeforeItIsPaidAndGoneWithoutPaying()
    {
        OpenPage(line: 2);
        Update(new MenuInput(Vertical: 1));
        Assert.That(camera.View, Is.EqualTo(WorkshopView.Spoiler));

        Update(new MenuInput(Horizontal: -1));
        Assert.That(
            visit.UpdateLook(DeltaTime).Style.Spoiler,
            Is.EqualTo(TestData.StyleCatalog.GetVariantCount(StylePart.Spoiler) - 1));
        Assert.That(career.Money.Saved, Is.EqualTo(5000));

        Update(new MenuInput(GoesBack: true));
        Assert.That(visit.IsOpen);
        Assert.That(visit.UpdateLook(DeltaTime).Style, Is.EqualTo(CarStyle.Stock));

        OpenPage(line: 2);
        Update(new MenuInput(Vertical: 1));
        Update(new MenuInput(Horizontal: 1));
        Update(new MenuInput(Confirms: true));
        Update(new MenuInput(GoesBack: true));
        Assert.That(visit.UpdateLook(DeltaTime).Style.Spoiler, Is.EqualTo(1));
        Assert.That(career.Money.Saved, Is.LessThan(5000));
    }

    [Test]
    public void ThePaintIsMixedFirstAndPaidOnce()
    {
        OpenPage(line: 1);
        Update(new MenuInput(Horizontal: 1));
        Update(new MenuInput(Vertical: -1));
        Update(new MenuInput(Vertical: -1));
        Update(new MenuInput(Horizontal: 1));
        Assert.That(career.Money.Saved, Is.EqualTo(5000));

        Update(new MenuInput(Confirms: true));
        Update(new MenuInput(Confirms: true));
        Assert.That(career.Money.Saved, Is.EqualTo(5000 - TestData.StyleCatalog.Paint));
        Assert.That(styling.Mounted.IsMatte);
        Assert.That(styling.Mounted.Hue, Is.Not.EqualTo(CarStyle.Stock.Hue));
    }

    [Test]
    public void TheHoodIsOpenOnlyInFrontOfTheEngine()
    {
        Select(TuningPart.Engine);
        Assert.That(LookFor(seconds: 1f), Is.GreaterThan(0.95f));

        Select(TuningPart.Boost);
        Assert.That(LookFor(seconds: 2f), Is.Zero);

        Select(TuningPart.Turbo);
        Assert.That(LookFor(seconds: 1f), Is.GreaterThan(0.95f));

        Update(new MenuInput(GoesBack: true));
        Update(new MenuInput(GoesBack: true));
        Assert.That(visit.IsOpen, Is.False);
        Assert.That(LookFor(seconds: 2f), Is.Zero);

        float LookFor(float seconds)
        {
            for (var i = 0; i < seconds / DeltaTime; i++)
            {
                visit.UpdateLook(DeltaTime);
            }

            return visit.UpdateLook(DeltaTime).HoodOpening;
        }
    }

    [Test]
    public void LookingAtPartsDoesNotAllocate([Values(0, 1, 2)] int page)
    {
        const int count = 12;
        OpenPage(page);

        for (var i = 0; i < count; i++)
        {
            Frame();
        }

        var allocated = Allocations.StartMeasuring();

        for (var i = 0; i < count; i++)
        {
            Frame();
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);

        void Frame()
        {
            // The last line would leave the page.
            Update(new MenuInput(Vertical: 1));
            Update(new MenuInput(Horizontal: screen.View == WorkshopView.Overview ? 0 : 1));
            visit.UpdateLook(DeltaTime);
            Begin();
            screen.Draw(Canvas);
            ImGui.Render();
        }
    }

    /// <summary>Opens a page from the start of the menu.</summary>
    private void OpenPage(int line)
    {
        // The start remembers its last line.
        while (screen.SelectedLine != line)
        {
            Update(new MenuInput(Vertical: 1));
        }

        Update(new MenuInput(Confirms: true));
    }

    private void Select(TuningPart part)
    {
        if (screen.Part == null)
        {
            OpenPage(line: 0);
        }

        while (screen.Part != part)
        {
            Update(new MenuInput(Vertical: 1));
        }
    }

    private void Update(in MenuInput input) =>
        visit.Update(input, hideout, scene.Player, sounds: null, WindowSize, DeltaTime);
}
