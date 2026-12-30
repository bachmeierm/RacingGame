using System.Numerics;
using RacingGame.Effects;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;
using RacingGame.Sound;
using RacingGame.Tuning;

namespace RacingGame.Tests;

/// <summary>The settings of the game. Tests use the real files, so they notice tuning that breaks the driving.</summary>
internal static class TestData
{
    public static VehicleSettings CarSettings { get; } =
        new SettingsFile<VehicleSettings>(DataFolder.GetPath("test-car.json")).Load();

    /// <returns>True for roadside objects that hang or lie higher than any car.</returns>
    public static bool IsAboveCars(RoadsideKind kind) => kind is RoadsideKind.TunnelLamp or RoadsideKind.BreakerRack or
        RoadsideKind.BreakerPipe;

    public static ChaseCameraSettings CameraSettings { get; } =
        new SettingsFile<ChaseCameraSettings>(DataFolder.GetPath("chase-camera.json")).Load();

    public static BuildingSettings BuildingSettings { get; } =
        JsonFile.Load<BuildingSettings>(DataFolder.GetPath("buildings.json"));

    public static BarrierSettings BarrierSettings { get; } =
        new SettingsFile<BarrierSettings>(DataFolder.GetPath("barriers.json")).Load();

    public static DriverSettings DriverSettings { get; } =
        new SettingsFile<DriverSettings>(DataFolder.GetPath("driver.json")).Load();

    public static DriverSettings MaraSettings { get; } =
        new SettingsFile<DriverSettings>(DataFolder.GetPath("mara.json")).Load();

    public static GraphicsSettings GraphicsSettings { get; } =
        new SettingsFile<GraphicsSettings>(DataFolder.GetPath("graphics.json")).Load();

    public static AtmosphereSettings AtmosphereSettings { get; } =
        new SettingsFile<AtmosphereSettings>(DataFolder.GetPath("atmosphere.json")).Load();

    public static DuelSettings DuelSettings { get; } =
        new SettingsFile<DuelSettings>(DataFolder.GetPath("duel.json")).Load();

    public static TorchSettings TorchSettings { get; } =
        new SettingsFile<TorchSettings>(DataFolder.GetPath("torches.json")).Load();

    public static TireEffectSettings TireEffectSettings { get; } =
        new SettingsFile<TireEffectSettings>(DataFolder.GetPath("tires.json")).Load();

    public static ExhaustSettings ExhaustSettings { get; } =
        new SettingsFile<ExhaustSettings>(DataFolder.GetPath("exhaust.json")).Load();

    public static CrashSettings CrashSettings { get; } =
        new SettingsFile<CrashSettings>(DataFolder.GetPath("crash.json")).Load();

    public static RivalSettings RivalSettings { get; } =
        new SettingsFile<RivalSettings>(DataFolder.GetPath("rivals.json")).Load();

    public static TrafficSettings TrafficSettings { get; } =
        new SettingsFile<TrafficSettings>(DataFolder.GetPath("traffic.json")).Load();

    public static PoliceSettings PoliceSettings { get; } =
        new SettingsFile<PoliceSettings>(DataFolder.GetPath("police.json")).Load();

    public static ProgressSettings ProgressSettings { get; } =
        new SettingsFile<ProgressSettings>(DataFolder.GetPath("progress.json")).Load();

    public static StreetRaceSettings StreetRaceSettings { get; } =
        new SettingsFile<StreetRaceSettings>(DataFolder.GetPath("street-races.json")).Load();

    public static TuningCatalog TuningCatalog { get; } =
        new(JsonFile.Load<Dictionary<TuningPart, TuningStage[]>>(DataFolder.GetPath("tuning.json")));

    public static VehicleSettings MaraCar { get; } = TuningCatalog.Apply(
        CarSettings, JsonFile.Load<Dictionary<TuningPart, int>>(DataFolder.GetPath("mara-car.json")));

    public static StyleCatalog StyleCatalog { get; } =
        JsonFile.Load<StyleCatalog>(DataFolder.GetPath("styles.json"));

    public static StreetRacePlan[] StreetRacePlans { get; } =
        JsonFile.Load<StreetRacePlan[]>(DataFolder.GetPath("street-race-events.json"));

    public static SoundSettings SoundSettings { get; } =
        new SettingsFile<SoundSettings>(DataFolder.GetPath("sound.json")).Load();

    public static Road Road { get; } = new(RoadFile.Load(DataFolder.GetPath("test-road.json")));

    /// <returns>The longest part of a street of the city.</returns>
    public static Road GetStreet(StreetNetwork streets, string name) =>
        streets.Streets.ToArray()
            .Where(street => street.Line.Name == name)
            .MaxBy(street => street.Road.Samples.Length)!.Road;

    /// <summary>The terrain with the road cut into it.</summary>
    public static HeightField Terrain { get; } =
        TerrainFitting.Fit(TerrainFile.Load(DataFolder.GetPath("test-terrain.bin")), Road);

    /// <summary>Creates the test track with the player in front of the bumps.</summary>
    public static GameScene CreateScene() => new(
        CarSettings,
        BarrierSettings,
        Road,
        Terrain,
        TestArea.Create(),
        roadside: [],
        nature: [],
        streets: null,
        buildings: [],
        new Pose(new WorldPosition(0, 0.5, 0), Quaternion.Identity),
        ExhaustSettings);
}
