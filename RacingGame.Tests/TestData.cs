using RacingGame.Simulation.Vehicles;
using RacingGame.Tuning;

namespace RacingGame.Tests;

/// <summary>The settings of the game. Tests use the real files, so they notice tuning that breaks the driving.</summary>
internal static class TestData
{
    public static VehicleSettings CarSettings { get; } =
        new SettingsFile<VehicleSettings>(DataFolder.GetPath("test-car.json")).Load();

    public static ChaseCameraSettings CameraSettings { get; } =
        new SettingsFile<ChaseCameraSettings>(DataFolder.GetPath("chase-camera.json")).Load();
}
