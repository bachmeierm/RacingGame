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
        screen = new WorkshopScreen();
        camera = new WorkshopCamera();
        visit = new WorkshopVisit(tuning, career, screen, camera);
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
        Assert.That(camera.Part, Is.EqualTo(TuningPart.Tires));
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
            Assert.That(screen.Part, Is.Null);
        }

        Update(new MenuInput(Confirms: usesLastLine, GoesBack: !usesLastLine));
        Assert.That(visit.IsOpen, Is.False);
        Assert.That(career.Money.Saved, Is.EqualTo(5000));
    }

    [Test]
    public void LookingAtPartsDoesNotAllocate()
    {
        Update(new MenuInput(Confirms: true));

        for (var i = 0; i < TuningCatalog.Parts.Length + 2; i++)
        {
            Frame();
        }

        var allocated = Allocations.StartMeasuring();

        for (var i = 0; i < TuningCatalog.Parts.Length + 2; i++)
        {
            Frame();
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);

        void Frame()
        {
            Update(new MenuInput(Vertical: 1));
            Begin();
            screen.Draw(Canvas, tuning, career);
            ImGui.Render();
        }
    }

    private void Select(TuningPart part)
    {
        while (screen.Part != part)
        {
            Update(new MenuInput(Vertical: 1));
        }
    }

    private void Update(in MenuInput input) =>
        visit.Update(input, hideout, scene.Player, sounds: null, WindowSize, DeltaTime);
}
