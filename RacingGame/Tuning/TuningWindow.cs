using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Vehicles;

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
    TuningPanel<SlowMotionSettings> slowMotion)
{
    private static readonly Vector2 Position = new(16f, 266f);
    private static readonly Vector2 Size = new(580f, 440f);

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
            slowMotion.Draw();
            ImGui.EndTabBar();
        }

        ImGui.End();
    }
}
