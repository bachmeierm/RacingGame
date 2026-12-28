using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tuning;

/// <summary>Changes the values of the car and the camera while driving.</summary>
internal sealed class TuningWindow(TuningPanel<VehicleSettings> car, TuningPanel<ChaseCameraSettings> camera)
{
    private static readonly Vector2 Position = new(16f, 250f);
    private static readonly Vector2 Size = new(420f, 480f);

    /// <param name="scale">Enlarges the window on displays with a high resolution.</param>
    public void Draw(float scale)
    {
        ImGui.SetNextWindowPos(Position * scale, ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowSize(Size * scale, ImGuiCond.FirstUseEver);

        if (ImGui.Begin("Tuning (F1)") && ImGui.BeginTabBar("Settings"))
        {
            car.Draw();
            camera.Draw();
            ImGui.EndTabBar();
        }

        ImGui.End();
    }
}
