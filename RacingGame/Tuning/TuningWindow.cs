using System.Numerics;
using ImGuiNET;
using RacingGame.Effects;
using RacingGame.Simulation;
using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Vehicles;
using RacingGame.Sound;

namespace RacingGame.Tuning;

/// <summary>Changes the settings of the game while driving.</summary>
internal sealed class TuningWindow(
    TuningPanel<VehicleSettings> car,
    TuningPanel<ChaseCameraSettings> camera,
    TuningPanel<BarrierSettings> barriers,
    TuningPanel<DriverSettings> opponent,
    TuningPanel<DuelSettings> duel,
    TuningPanel<GraphicsSettings> graphics,
    TuningPanel<AtmosphereSettings> atmosphere,
    TuningPanel<TorchSettings> torches,
    TuningPanel<TireEffectSettings> tires,
    TuningPanel<ExhaustSettings> exhaust,
    TuningPanel<SlowMotionSettings> slowMotion,
    TuningPanel<CrashSettings> crash,
    TuningPanel<SlowMotionSettings> crashSlowMotion,
    TuningPanel<SoundSettings> sound)
{
    private static readonly Vector2 Position = new(16f, 266f);
    private static readonly Vector2 Size = new(650f, 440f);

    /// <param name="scale">Enlarges the window on displays with a high resolution.</param>
    public void Draw(float scale)
    {
        ImGui.SetNextWindowPos(Position * scale, ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowSize(Size * scale, ImGuiCond.FirstUseEver);

        if (ImGui.Begin("Tuning (F1)") && ImGui.BeginTabBar("Settings"))
        {
            car.Draw();
            camera.Draw();
            barriers.Draw();
            opponent.Draw();
            duel.Draw();
            graphics.Draw();
            atmosphere.Draw();
            torches.Draw();
            tires.Draw();
            exhaust.Draw();
            slowMotion.Draw();
            crash.Draw();
            crashSlowMotion.Draw();
            sound.Draw();
            ImGui.EndTabBar();
        }

        ImGui.End();
    }
}
