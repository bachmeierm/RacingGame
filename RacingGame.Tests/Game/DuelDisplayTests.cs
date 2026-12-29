using System.Numerics;
using ImGuiNET;
using NUnit.Framework;
using RacingGame.Simulation.Races;

namespace RacingGame.Tests.Game;

public sealed class DuelDisplayTests
{
    private static readonly Vector2 WindowSize = new(1280f, 720f);

    private DuelDisplay display = null!;

    [SetUp]
    public void SetUp()
    {
        ImGui.CreateContext();
        var io = ImGui.GetIO();
        io.DisplaySize = WindowSize;
        io.DeltaTime = 1f / 60f;
        display = new DuelDisplay(scale: 1f, _ => io.Fonts.AddFontDefault());
        io.Fonts.GetTexDataAsRGBA32(out IntPtr _, out _, out _);
    }

    [TearDown]
    public void TearDown()
    {
        ImGui.DestroyContext();
    }

    /// <summary>ImGui ends the whole process if it is used in a wrong way.</summary>
    [Test]
    public void EveryPhaseIsShownWithoutAllocations()
    {
        var settings = TestData.DuelSettings;
        var duel = new Duel(settings);
        AssertShown(duel, DuelPhase.Countdown);

        Run(duel, settings.CountdownTime + 0.1f, new DuelSituation(Lead: -30f, false, false, false));
        AssertShown(duel, DuelPhase.Racing);

        Run(duel, seconds: 1f, new DuelSituation(Lead: 5f, false, false, false));
        AssertShown(duel, DuelPhase.Racing);

        Run(duel, seconds: 1f, new DuelSituation(Lead: -settings.MaxDistance - 1f, false, false, false));
        AssertShown(duel, DuelPhase.Racing);

        Run(duel, seconds: 0.1f, new DuelSituation(Lead: -30f, HasFinished: true, false, false));
        AssertShown(duel, DuelPhase.Intermission);

        duel.StartSecondRound();
        Run(duel, settings.CountdownTime + 0.1f, new DuelSituation(Lead: 30f, false, false, HasOpponentFallen: true));
        AssertShown(duel, DuelPhase.Finished);
    }

    private static void Run(Duel duel, float seconds, in DuelSituation situation)
    {
        for (var i = 0; i < seconds * 240; i++)
        {
            duel.Step(situation);
        }
    }

    private void AssertShown(Duel duel, DuelPhase phase)
    {
        Assert.That(duel.Phase, Is.EqualTo(phase));

        // The first frame may allocate in the runtime.
        Draw(duel);
        var allocated = Allocations.StartMeasuring();
        Draw(duel);
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero, phase.ToString());

        Assert.That(ImGui.GetDrawData().TotalVtxCount, Is.GreaterThan(50));
    }

    private void Draw(Duel duel)
    {
        ImGui.NewFrame();
        display.Draw(WindowSize, duel, remainingDistance: 1234f, isForQuarter: true);
        ImGui.Render();
    }
}
