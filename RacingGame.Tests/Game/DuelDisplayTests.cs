using ImGuiNET;
using NUnit.Framework;
using RacingGame.Hud;
using RacingGame.Simulation.Races;

namespace RacingGame.Tests.Game;

public sealed class DuelDisplayTests : HudFixture
{
    private readonly DuelDisplay display = new();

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
        Begin();
        display.Draw(Canvas, duel, remainingDistance: 1234f, isForQuarter: true);
        ImGui.Render();
    }
}
