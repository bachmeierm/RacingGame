using System.Diagnostics;
using System.Numerics;
using RacingGame.Audio;
using RacingGame.Cars;
using RacingGame.Editor;
using RacingGame.Hud;
using RacingGame.Effects;
using RacingGame.Rendering;
using RacingGame.RHI.Vulkan;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;
using RacingGame.Sound;
using RacingGame.Tuning;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.Windowing;

namespace RacingGame;

internal sealed class Game : IDisposable
{
    // Limits the steps of the simulation and the movement of the camera after a pause, for example while the window is
    // dragged. The game runs slower than real time below 10 frames per second.
    private const float MaxDeltaTime = 0.1f;

    // Leave some road behind the car.
    private const int PlayerStartSample = 10;
    private const int StartMargin = 5;

    // In seconds of the game.
    private const float MinTakedownPause = 5f;

    private readonly SceneObjects objects;
    private readonly TrackPlaces places;
    private readonly string roadName;
    private readonly bool hasOpponent;
    private readonly bool hasBoss;
    private readonly bool hasCareer;
    private readonly VehicleSettings maraCar;
    private readonly TrafficSettings trafficSettings;
    private readonly PoliceSettings policeSettings;
    private readonly StreetRaceSettings streetRaceSettings;
    private readonly StreetRacePlan[] streetRacePlans;
    private readonly IWindow window;
    private readonly IInputContext input;
    private readonly UserInterface userInterface;
    private readonly VulkanDevice device;
    private readonly Renderer renderer;

    private readonly VehicleControls vehicleControls;
    private readonly MenuControls menuControls;
    private readonly PauseScreens pauseScreens;
    private readonly ChaseCamera chaseCamera;
    private readonly WorkshopCamera workshopCamera = new();
    private readonly SlowMotion slowMotion;
    private readonly ActionCamera crashCamera = new(distance: 6.5f, fieldOfView: 46f * MathF.PI / 180f);
    private readonly ParticleSystem particles = new();
    private readonly CrashEffects crashEffects;
    private readonly WreckEffects wreckEffects;
    private readonly FreeCamera freeCamera = new(default);
    private readonly FreeCameraControls freeCameraControls;

    // Null if the computer cannot play sounds.
    private readonly GameSounds? sounds;

    private readonly SceneMeshes meshes;
    private readonly NatureView natureView;
    private readonly CarView carView;
    private readonly LampView lampView;
    private readonly WetGround wetGround = new();
    private readonly TrackEditor editor;
    private readonly EditorWindow editorWindow;
    private readonly EditorControls editorControls;
    private readonly FrameClock frameClock = new();
    private readonly FixedTimeStep simulationTime = new(PhysicsWorld.TimeStep);

    private readonly SaveFile saveFile = new(SaveFile.DefaultPath);
    private readonly Career career;
    private readonly CarTuning tuning;
    private readonly CarStyling styling;
    private readonly WorkshopVisit workshopVisit;
    private int savedChangeCount;

    private GameScene scene;
    private TireEffects tireEffects;
    private BushEffects bushEffects;
    private BarrierSettings barrierSettings;
    private DriverSettings opponentSettings;
    private DuelSettings duelSettings;
    private CrashSettings crashSettings;
    private readonly RivalSettings rivalSettings;
    private readonly SlowMotionSettings takedownSlowMotion;
    private readonly TakedownShot takedownShot;
    private float timeSinceTakedown = float.PositiveInfinity;
    private SlowMotionSettings crashSlowMotion;
    private AtmosphereSettings atmosphereSettings;
    private TorchSettings torchSettings;
    private TireEffectSettings tireEffectSettings;
    private ExhaustSettings exhaustSettings;
    private StandingObject[]? previewedRoadside;
    private bool usesFreeCamera;
    private bool isEditing;
    private Pose cameraPose;
    private float cameraFieldOfView;
    private long allocatedBytes;
    private double playedTime;
    private PlayerOptions options;

    /// <param name="track">Where to drive.</param>
    /// <param name="onValidationMessage">Receives messages of the Vulkan validation, which is off if this is null.</param>
    /// <param name="validateShaders">Also checks on the GPU what the shaders access, which is very slow.</param>
    public Game(Track track, Action<string>? onValidationMessage, bool validateShaders)
    {
        var carFile = new SettingsFile<VehicleSettings>(DataFolder.GetPath("test-car.json"));
        var cameraFile = new SettingsFile<ChaseCameraSettings>(DataFolder.GetPath("chase-camera.json"));
        var barrierFile = new SettingsFile<BarrierSettings>(DataFolder.GetPath("barriers.json"));
        var opponentFile = new SettingsFile<DriverSettings>(
            DataFolder.GetPath(track.StartsInCity ? "mara.json" : "driver.json"));
        var duelFile = new SettingsFile<DuelSettings>(DataFolder.GetPath("duel.json"));
        var graphicsFile = new SettingsFile<GraphicsSettings>(DataFolder.GetPath("graphics.json"));
        var atmosphereFile = new SettingsFile<AtmosphereSettings>(DataFolder.GetPath("atmosphere.json"));
        var torchFile = new SettingsFile<TorchSettings>(DataFolder.GetPath("torches.json"));
        var tireEffectFile = new SettingsFile<TireEffectSettings>(DataFolder.GetPath("tires.json"));
        var exhaustFile = new SettingsFile<ExhaustSettings>(DataFolder.GetPath("exhaust.json"));
        var slowMotionFile = new SettingsFile<SlowMotionSettings>(DataFolder.GetPath("slow-motion.json"));
        var crashFile = new SettingsFile<CrashSettings>(DataFolder.GetPath("crash.json"));
        var crashSlowMotionFile = new SettingsFile<SlowMotionSettings>(
            DataFolder.GetPath("crash-slow-motion.json"));
        var soundFile = new SettingsFile<SoundSettings>(DataFolder.GetPath("sound.json"));
        var carSettings = carFile.Load();
        var cameraSettings = cameraFile.Load();
        barrierSettings = barrierFile.Load();
        opponentSettings = opponentFile.Load();
        crashSettings = crashFile.Load();
        crashSlowMotion = crashSlowMotionFile.Load();
        rivalSettings = new SettingsFile<RivalSettings>(DataFolder.GetPath("rivals.json")).Load();
        takedownSlowMotion = new SettingsFile<SlowMotionSettings>(
            DataFolder.GetPath("takedown-slow-motion.json")).Load();
        takedownShot = new TakedownShot(takedownSlowMotion);
        duelSettings = duelFile.Load();
        var graphicsSettings = graphicsFile.Load();
        atmosphereSettings = atmosphereFile.Load();
        torchSettings = torchFile.Load();
        tireEffectSettings = tireEffectFile.Load();
        exhaustSettings = exhaustFile.Load();
        var soundSettings = soundFile.Load();

        var trackData = track.Files.Load();
        objects = track.Objects;
        hasOpponent = track.HasOpponent;
        hasBoss = track.StartsInCity;
        hasCareer = track.HasOpponent;
        roadName = track.RoadName;
        places = track.Places;
        trafficSettings = new SettingsFile<TrafficSettings>(DataFolder.GetPath("traffic.json")).Load();
        policeSettings = new SettingsFile<PoliceSettings>(DataFolder.GetPath("police.json")).Load();
        streetRaceSettings = new SettingsFile<StreetRaceSettings>(DataFolder.GetPath("street-races.json")).Load();
        streetRacePlans = JsonFile.Load<StreetRacePlan[]>(DataFolder.GetPath("street-race-events.json"));
        var storedGame = saveFile.Load();
        career = new Career(
            new SettingsFile<ProgressSettings>(DataFolder.GetPath("progress.json")).Load(),
            streetRacePlans,
            storedGame.Respect,
            storedGame.Money,
            storedGame.WonRaces,
            storedGame.HasBeatenMara);
        var catalog = new TuningCatalog(
            JsonFile.Load<Dictionary<TuningPart, TuningStage[]>>(DataFolder.GetPath("tuning.json")));
        maraCar = catalog.Apply(
            carSettings, JsonFile.Load<Dictionary<TuningPart, int>>(DataFolder.GetPath("mara-car.json")));
        tuning = new CarTuning(
            catalog,
            career,
            carSettings,
            storedGame.Parts);
        var styles = JsonFile.Load<StyleCatalog>(DataFolder.GetPath("styles.json"));
        styles.Validate();
        styling = new CarStyling(styles, career, storedGame.Style ?? CarStyle.Stock, storedGame.StyleParts);
        chaseCamera = new ChaseCamera(cameraSettings);
        crashEffects = new CrashEffects(particles);
        wreckEffects = new WreckEffects(particles);
        slowMotion = new SlowMotion(slowMotionFile.Load());

        window = Window.Create(WindowOptions.DefaultVulkan with
        {
            Title = "Nightshift",
            Size = new Vector2D<int>(1280, 720)
        });
        window.Initialize();

        input = window.CreateInput();
        var keyboard = input.Keyboards[0];
        var mouse = input.Mice[0];

        vehicleControls = new VehicleControls(keyboard);
        freeCameraControls = new FreeCameraControls(keyboard, mouse);
        var tuningWindow = new TuningWindow(
            new TuningPanel<VehicleSettings>(
                "Car",
                carFile,
                carSettings,
                copy: values => values with { },
                ApplyCarSettings),
            new TuningPanel<ChaseCameraSettings>(
                "Camera",
                cameraFile,
                cameraSettings,
                copy: values => values with { },
                values => chaseCamera.Settings = values),
            new TuningPanel<BarrierSettings>(
                "Guardrails",
                barrierFile,
                barrierSettings,
                copy: values => values with { },
                ApplyBarrierSettings),
            new TuningPanel<DriverSettings>(
                "Opponent",
                opponentFile,
                opponentSettings,
                copy: values => values with { },
                ApplyOpponentSettings),
            new TuningPanel<DuelSettings>(
                "Duel",
                duelFile,
                duelSettings,
                copy: values => values with { },
                ApplyDuelSettings),
            new TuningPanel<GraphicsSettings>(
                "Graphics",
                graphicsFile,
                graphicsSettings,
                copy: values => values with { },
                ApplyGraphicsSettings),
            new TuningPanel<AtmosphereSettings>(
                "Atmosphere",
                atmosphereFile,
                atmosphereSettings,
                copy: values => values with { },
                ApplyAtmosphereSettings),
            new TuningPanel<TorchSettings>(
                "Torches",
                torchFile,
                torchSettings,
                copy: values => values with { },
                ApplyTorchSettings),
            new TuningPanel<TireEffectSettings>(
                "Tires",
                tireEffectFile,
                tireEffectSettings,
                copy: values => values with { },
                ApplyTireEffectSettings),
            new TuningPanel<ExhaustSettings>(
                "Exhaust",
                exhaustFile,
                exhaustSettings,
                copy: values => values with { },
                ApplyExhaustSettings),
            new TuningPanel<SlowMotionSettings>(
                "Slow motion",
                slowMotionFile,
                slowMotion.Settings,
                copy: values => values with { },
                values => slowMotion.Settings = values),
            new TuningPanel<CrashSettings>(
                "Crash",
                crashFile,
                crashSettings,
                copy: values => values with { },
                ApplyCrashSettings),
            new TuningPanel<SlowMotionSettings>(
                "Crash slow motion",
                crashSlowMotionFile,
                crashSlowMotion,
                copy: values => values with { },
                values => crashSlowMotion = values),
            new TuningPanel<SoundSettings>(
                "Sound",
                soundFile,
                soundSettings,
                copy: values => values with { },
                ApplySoundSettings));
        var workshopScreen = new WorkshopScreen(tuning, styling, career);
        userInterface = new UserInterface(
            keyboard,
            mouse,
            WindowScale.Get(window),
            displayHeight: window.Monitor?.Bounds.Size.Y ?? window.FramebufferSize.Y,
            tuningWindow,
            workshopScreen);
        menuControls = new MenuControls(keyboard, mouse);
        workshopVisit = new WorkshopVisit(tuning, styling, workshopScreen, workshopCamera);
        pauseScreens = new PauseScreens(userInterface, new MapControls(keyboard, mouse), menuControls);
        keyboard.KeyDown += OnKeyDown;

        options = PlayerOptions.Load(PlayerOptions.DefaultPath, graphicsSettings.Quality);
        graphicsSettings = graphicsSettings with { Quality = options.Quality };
        ShowFullscreen(options.IsFullscreen);

        var size = window.FramebufferSize;
        device = new VulkanDevice(window.VkSurface!, onValidationMessage, validateShaders);
        renderer = new Renderer(
            device,
            (uint)size.X,
            (uint)size.Y,
            graphicsSettings.Quality,
            graphicsSettings.GetPostProcessing(),
            atmosphereSettings.GetAtmosphere(),
            userInterface.Fonts);

        if (track.HasCoast)
        {
            renderer.ShowCoast(CityLights.Create());
        }

        meshes = new SceneMeshes(renderer);
        natureView = new NatureView(renderer);
        editor = new TrackEditor(
            track.Files,
            trackData,
            meshes,
            natureView,
            JsonFile.Load<BuildingSettings>(DataFolder.GetPath("buildings.json")));
        lampView = new LampView(renderer);
        lampView.Show(editor.StandingObjects, editor.Buildings, atmosphereSettings);
        editorWindow = new EditorWindow(editor);
        editorControls = new EditorControls(keyboard, mouse, editor);

        scene = CreateScene(editor.Road.Samples[PlayerStartSample].GetPose(Vehicle.RecoveryHeight));

        if (track.StartsInCity && scene.Night != null)
        {
            scene.Player.Reset(scene.Night.Hideout.StartPose, Vector3.Zero);
        }

        carView = new CarView(renderer, scene.World.Vehicles.Length);
        tireEffects = CreateTireEffects();
        bushEffects = new BushEffects(particles, editor.Nature);

        foreach (var mesh in objects.Meshes)
        {
            meshes.Add(mesh);
        }

        // Last, because the sound starts at once.
        if (AudioDevice.TryOpen() is { } audioDevice)
        {
            sounds = new GameSounds(audioDevice, soundSettings, scene) { PlayerVolume = options.Volume };
        }
        else
        {
            Console.Error.WriteLine("The game is silent, because there is no working audio output.");
        }
    }

    public void Run()
    {
        var lastFrame = Stopwatch.GetTimestamp();

        // Polls instead of using IsEventDriven, which sometimes misses the close request of an idle window.
        while (!ShouldClose())
        {
            var now = Stopwatch.GetTimestamp();
            var deltaTime = (float)Stopwatch.GetElapsedTime(lastFrame, now).TotalSeconds;
            lastFrame = now;

            if (!RunFrame(frameClock.Advance(Math.Min(deltaTime, MaxDeltaTime))))
            {
                // Presenting paces the loop. Without it, a minimized window would occupy a CPU core.
                Thread.Sleep(millisecondsTimeout: 5);
            }
        }
    }

    public void Dispose()
    {
        sounds?.Dispose();
        renderer.Dispose();
        device.Dispose();
        userInterface.Dispose();
        input.Dispose();
        window.Dispose();
    }

    private void OnKeyDown(IKeyboard source, Key key, int scancode)
    {
        switch (key)
        {
            case Key.F2 when !isEditing:
                usesFreeCamera = !usesFreeCamera;
                freeCamera.Place(cameraPose);
                chaseCamera.Reset();
                break;

            case Key.F3 when isEditing:
                StartTestDrive();
                break;

            case Key.F3:
                OpenEditor();
                break;

            case Key.F4 when !isEditing && scene.Race is { Duel: null } race:
                race.SwitchOrder();
                RecoverPlayer();
                break;

            case Key.F11:
                ApplyOptions(options with { IsFullscreen = window.WindowState != WindowState.Fullscreen });
                break;

            default:
                if (isEditing && !userInterface.UsesKeyboard)
                {
                    editorControls.OnKeyDown(key, scancode);
                }

                break;
        }
    }

    /// <summary>Uses and stores what the player has chosen.</summary>
    private void ApplyOptions(PlayerOptions values)
    {
        options = values;
        renderer.Quality = values.Quality;
        ShowFullscreen(values.IsFullscreen);

        if (sounds != null)
        {
            sounds.PlayerVolume = values.Volume;
        }

        UserFolder.TrySave(PlayerOptions.DefaultPath, values);
    }

    private void ShowFullscreen(bool isFullscreen)
    {
        if (isFullscreen != (window.WindowState == WindowState.Fullscreen))
        {
            window.WindowState = isFullscreen ? WindowState.Fullscreen : WindowState.Normal;
        }
    }

    private void ApplyCarSettings(VehicleSettings values)
    {
        tuning.StockCar = values;
        scene.Player.ApplySettings(tuning.Car);
    }

    private void ApplyBarrierSettings(BarrierSettings values)
    {
        barrierSettings = values;
        scene.World.BarrierSettings = values;
    }

    private void ApplyOpponentSettings(DriverSettings values)
    {
        opponentSettings = values;
        scene.Race?.Apply(values);
    }

    private void ApplyDuelSettings(DuelSettings values)
    {
        duelSettings = values;
        scene.Race?.Apply(values);
    }

    private void ApplyCrashSettings(CrashSettings values)
    {
        crashSettings = values;
        scene.Crash!.Settings = values;
    }

    private void ApplyGraphicsSettings(GraphicsSettings values)
    {
        renderer.Quality = values.Quality;
        renderer.PostProcessing = values.GetPostProcessing();
    }

    private void ApplyAtmosphereSettings(AtmosphereSettings values)
    {
        atmosphereSettings = values;
        renderer.Atmosphere = values.GetAtmosphere();
    }

    private void ApplyTorchSettings(TorchSettings values)
    {
        torchSettings = values;

        if (scene.Torches != null)
        {
            scene.Torches.Settings = values;
        }
    }

    private void ApplyTireEffectSettings(TireEffectSettings values)
    {
        tireEffectSettings = values;
        tireEffects.Settings = values;
    }

    private void ApplyExhaustSettings(ExhaustSettings values)
    {
        exhaustSettings = values;
        scene.ExhaustSettings = values;
    }

    private void ApplySoundSettings(SoundSettings values)
    {
        if (sounds != null)
        {
            sounds.Settings = values;
        }
    }

    private TireEffects CreateTireEffects() => new(particles, tireEffectSettings, scene.World.Vehicles.Length);

    private GameScene CreateScene(Pose start)
    {
        var result = new GameScene(
            tuning.StockCar,
            barrierSettings,
            editor.Road,
            editor.Terrain,
            objects.With(editor.Structures).With(places, editor.Terrain),
            [.. editor.StandingObjects, .. places.CreateBreakers(editor.Terrain)],
            editor.Nature,
            editor.Streets,
            editor.Buildings,
            start,
            exhaustSettings,
            hasOpponent ? opponentSettings : null,
            duelSettings,
            torchSettings,
            trafficSettings,
            policeSettings,
            streetRaceSettings,
            streetRacePlans,
            hasCareer ? career : null,
            hasBoss ? maraCar : null,
            hasBoss,
            roadName,
            places.CreateHidingPlaces(editor.Terrain),
            crashSettings,
            rivalSettings);

        // All others drive the stock car.
        result.Player.ApplySettings(tuning.Car);
        pauseScreens.Close();
        userInterface.SetMap(
            editor.Streets == null ? null : new MapImage(editor.Streets, editor.Road, roadName),
            result.Location?.Map);

        return result;
    }

    private bool ShouldClose()
    {
        if (window.IsClosing && !editor.ConfirmsClosing())
        {
            window.IsClosing = false;

            if (!isEditing)
            {
                OpenEditor();
            }
        }

        return window.IsClosing;
    }

    private void OpenEditor()
    {
        pauseScreens.Close();
        isEditing = true;
        usesFreeCamera = true;
        freeCamera.Place(cameraPose);
        userInterface.ShowEditor(editorWindow);
        previewedRoadside = null;
        sounds?.Mute();
        particles.Clear();
        tireEffects.Clear();
    }

    /// <summary>Puts the car on the edited road or street next to the camera.</summary>
    private void StartTestDrive()
    {
        if (!editor.IsValid)
        {
            return;
        }

        try
        {
            var road = editor.Streets?.FindClosestRoad(cameraPose.Position, editor.Road) ?? editor.Road;
            var last = road.Samples.Length - 1;
            var margin = Math.Min(StartMargin, last / 2);
            var closest = Math.Clamp(road.FindClosestSample(cameraPose.Position), margin, last - margin);
            scene = CreateScene(road.Samples[closest].GetPose(Vehicle.RecoveryHeight));
            tireEffects = CreateTireEffects();
            bushEffects = new BushEffects(particles, editor.Nature);
        }
        catch (ArgumentException exception)
        {
            editor.Report(exception.Message);
            return;
        }

        isEditing = false;
        usesFreeCamera = false;
        slowMotion.Stop();
        chaseCamera.Reset();
        userInterface.ShowEditor(null);
    }

    /// <returns>False if nothing was drawn.</returns>
    private bool RunFrame(float deltaTime)
    {
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        window.DoEvents();

        var gameTime = 0f;

        if (!isEditing)
        {
            var usesKeyboard = !usesFreeCamera && !userInterface.UsesKeyboard;

            // Also while the game stands still, so that a button that closes a menu does nothing else.
            vehicleControls.Update(usesKeyboard);
            menuControls.Update(deltaTime, usesKeyboard, canUseMouse: !userInterface.UsesMouse);

            if (scene.IsInWorkshop)
            {
                UpdateWorkshop(deltaTime);
            }
            else
            {
                UpdateScreens(deltaTime, usesKeyboard);
            }
        }

        var isRunning = !isEditing && !pauseScreens.IsOpen;

        if (isRunning)
        {
            gameTime = slowMotion.Advance(deltaTime);
            takedownShot.Advance(deltaTime);

            if (!takedownShot.IsActive)
            {
                scene.Autopilot?.Stop();
            }

            playedTime += gameTime;
            Simulate(gameTime);
            particles.Update(gameTime);
        }

        if (scene.Crash is not { IsActive: true })
        {
            crashCamera.Stop();
        }

        UpdateCamera(deltaTime, gameTime);

        if (isRunning)
        {
            sounds?.Update(
                scene,
                tireEffectSettings,
                simulationTime.InterpolationAmount,
                cameraPose,
                deltaTime,
                gameTime);
        }

        // Every change of the track places the objects again.
        if (isEditing && previewedRoadside != editor.StandingObjects)
        {
            previewedRoadside = editor.StandingObjects;
            scene.PreviewTrack(editor.Road, previewedRoadside);
        }

        lampView.Show(editor.StandingObjects, editor.Buildings, atmosphereSettings);

        var boxes = scene.CreateInstances(cameraPose.Position, simulationTime.InterpolationAmount);
        var size = window.FramebufferSize;

        if (isEditing && size.X > 0 && size.Y > 0)
        {
            boxes = UpdateEditor(new Vector2(size.X, size.Y), deltaTime, boxes);
        }

        scene.PlayerLook = workshopVisit.UpdateLook(deltaTime);

        var content = new SceneContent
        {
            Camera = SceneCamera.CreateView(cameraPose, cameraFieldOfView),
            Time = playedTime,
            Boxes = boxes,
            RailBeams = scene.CreateRailBeams(cameraPose.Position, simulationTime.InterpolationAmount),
            Cars = carView.CreateInstances(scene, cameraPose.Position, simulationTime.InterpolationAmount),
            Meshes = meshes.CreateInstances(cameraPose.Position),
            Streets = meshes.CreateStreetInstances(cameraPose.Position),
            Buildings = meshes.CreateBuildingInstances(cameraPose.Position),
            Nature = natureView.CreateBatches(
                cameraPose.Position, isEditing ? null : scene, simulationTime.InterpolationAmount),
            SkidMarks = tireEffects.CreateSkidMarks(cameraPose.Position),
            Particles = particles.CreateInstances(cameraPose.Position),
            Flames = scene.CreateFlames(cameraPose.Position, simulationTime.InterpolationAmount),
            Lights = scene.CreateLights(
                atmosphereSettings,
                renderer.Quality,
                cameraPose.Position,
                simulationTime.InterpolationAmount),
            WetGround = wetGround.Update(editor.Streets, cameraPose.Position, deltaTime),
            LampOrigin = lampView.GetOrigin(cameraPose.Position),
            BrokenLamps = isEditing ? default : lampView.GetBrokenLamps(scene.World)
        };

        var statistics = new FrameStatistics(
            allocatedBytes,
            renderer.GetGpuTime(RenderPass.Shadows),
            renderer.GetGpuTime(RenderPass.Fog),
            renderer.GetGpuTime(RenderPass.Reflection),
            renderer.GetGpuTime(RenderPass.Scene),
            renderer.GetGpuTime(RenderPass.Bloom),
            renderer.GetGpuTime(RenderPass.ToneMapping),
            renderer.GetGpuTime(RenderPass.UserInterface));

        userInterface.IsWatchingTakedown = takedownShot.IsActive;
        var overlayBefore = GC.GetAllocatedBytesForCurrentThread();
        var drawData = userInterface.Update(
            new Vector2(size.X, size.Y), deltaTime, scene, statistics);
        var overlayBytes = GC.GetAllocatedBytesForCurrentThread() - overlayBefore;

        var hasRendered = renderer.Render((uint)size.X, (uint)size.Y, content, drawData);
        allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore - overlayBytes;

        return hasRendered;
    }

    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="deltaTime">The time since the last frame in seconds.</param>
    /// <param name="boxes">The boxes of the scene.</param>
    /// <returns>The boxes of the scene and the markers of the editor.</returns>
    private BoxInstance[] UpdateEditor(
        Vector2 windowSize,
        float deltaTime,
        ReadOnlySpan<BoxInstance> boxes)
    {
        editor.Update(
            editorControls.Read(cameraPose, cameraFieldOfView, windowSize, userInterface.UsesMouse), deltaTime);

        return [.. boxes, .. editor.CreateMarkers(cameraPose.Position)];
    }

    private void UpdateWorkshop(float deltaTime)
    {
        var size = window.FramebufferSize;

        if (size.X == 0 || size.Y == 0)
        {
            return;
        }

        var menuInput = menuControls.Input;

        if (!workshopVisit.IsOpen)
        {
            // The player has just been driving with the same buttons.
            menuControls.WaitForRelease();
            menuInput = default;
            workshopVisit.Open();
        }

        workshopVisit.Update(
            menuInput,
            scene.Night!.Hideout,
            scene.Player,
            sounds?.WorkshopMenu,
            new Vector2(size.X, size.Y),
            deltaTime);
    }

    /// <summary>Opens, uses and closes the big map and the menu.</summary>
    private void UpdateScreens(float deltaTime, bool usesKeyboard)
    {
        var size = window.FramebufferSize;

        if (size.X == 0 || size.Y == 0)
        {
            return;
        }

        var wasOpen = pauseScreens.IsOpen;
        var chosen = options;
        var command = pauseScreens.Update(
            scene, ref chosen, new Vector2(size.X, size.Y), deltaTime, usesKeyboard);

        if (pauseScreens.IsOpen && !wasOpen)
        {
            sounds?.Mute();
        }

        if (chosen != options)
        {
            ApplyOptions(chosen);
        }

        switch (command)
        {
            case PauseCommand.RestartRace:
                scene.RestartRace();
                OnPlayerMoved();
                userInterface.StartFade();
                break;

            case PauseCommand.GiveUpRace when scene.GiveUpRace():
                OnPlayerMoved();
                userInterface.StartFade();
                break;

            case PauseCommand.Quit:
                window.Close();
                break;
        }
    }

    private void Simulate(float deltaTime)
    {
        scene.Player.Input = scene.IsInWorkshop ? workshopVisit.CarInput : vehicleControls.Input;

        if (vehicleControls.WantsRecovery)
        {
            RecoverPlayer();
        }

        if (vehicleControls.WantsRace && scene.TryStartRace())
        {
            OnPlayerMoved();
            userInterface.StartFade();
        }

        for (var steps = simulationTime.Advance(deltaTime); steps > 0; steps--)
        {
            var crashCount = scene.Crash!.Count;
            var takedownCount = scene.Takedowns?.Count ?? 0;
            timeSinceTakedown += PhysicsWorld.TimeStep;

            if (scene.Step())
            {
                OnPlayerMoved();
                userInterface.StartFade();
            }

            if (scene.Crash.Count > crashCount)
            {
                WatchCrash(scene.Crash);
            }
            else if (scene.Takedowns is { } takedowns && takedowns.Count > takedownCount)
            {
                WatchTakedown(takedowns.Last);
            }

            crashEffects.Update(scene.World);
            wreckEffects.Update(scene.PoliceCars);
            wreckEffects.Update(scene.Player, scene.Crash.Damage);

            for (var i = 0; i < scene.StreetRaces?.Opponents.Length; i++)
            {
                wreckEffects.Update(scene.StreetRaces.Opponents[i], scene.StreetRaces.GetDamage(i));
            }
            tireEffects.Update(scene.World);
            bushEffects.Update(scene.World);
            scene.StepExhausts(particles);
            sounds?.Step(scene);
            scene.Torches?.Step(particles, cameraPose.Position);

            foreach (ref readonly var impact in scene.World.Breaks)
            {
                if (impact.BodyIndex == GameScene.PlayerIndex)
                {
                    slowMotion.Start();
                }
            }
        }

        if (career.ChangeCount != savedChangeCount)
        {
            // Happens only while the car stands in the hideout or after a won race, so the time for the disk does not
            // matter. A failure is reported once and tried again with the next save.
            savedChangeCount = career.ChangeCount;
            saveFile.TrySave(new SaveGame
            {
                Respect = career.Respect.Saved,
                Money = career.Money.Saved,
                WonRaces = [.. career.WonRaces],
                Parts = tuning.GetMounted(),
                Style = styling.Mounted,
                StyleParts = styling.GetOwned(),
                HasBeatenMara = career.HasBeatenMara
            });
        }
    }

    private void RecoverPlayer()
    {
        if (scene.Crash is { IsActive: true } crash)
        {
            crash.Skip();
            return;
        }

        if (scene.TryRecoverPlayer())
        {
            OnPlayerMoved();
        }
    }

    private void OnPlayerMoved()
    {
        chaseCamera.Reset();
        slowMotion.Stop();
        crashCamera.Stop();
        takedownShot.Stop();
        scene.Autopilot?.Stop();
    }

    private void WatchCrash(PlayerCrash crash)
    {
        crashEffects.AddWreckage(crash.Position, scene.Player.Body.LinearVelocity);
        slowMotion.Start(crashSlowMotion);
        crashCamera.Start(scene.World, crash.Position, crash.Direction);
    }

    /// <summary>
    /// Shows the wrecked car for a moment, while the car of the player drives on without them. Several takedowns in a
    /// row only show the first one, because the player wants to drive, too.
    /// </summary>
    private void WatchTakedown(in Takedown takedown)
    {
        var body = takedown.Victim.Body;
        crashEffects.AddBurst(body.Pose.Position, body.LinearVelocity);
        crashEffects.AddWreckage(body.Pose.Position, body.LinearVelocity);

        if (scene.Crash!.IsActive || timeSinceTakedown < MinTakedownPause)
        {
            return;
        }

        timeSinceTakedown = 0f;
        slowMotion.Start(takedownSlowMotion);
        takedownShot.Start(scene.World, takedown.Victim, cameraPose.Position);
        scene.Autopilot?.Start();
    }

    /// <param name="realTime">The time since the last frame, which moves the free camera.</param>
    /// <param name="gameTime">The time that has passed in the game.</param>
    private void UpdateCamera(float realTime, float gameTime)
    {
        if (usesFreeCamera)
        {
            freeCamera.Update(freeCameraControls.Read(canMove: !userInterface.UsesKeyboard), realTime);
            cameraPose = freeCamera.Pose;
            cameraFieldOfView = FreeCamera.FieldOfView;
        }
        else
        {
            var player = scene.Player;
            var playerPose = player.GetInterpolatedPose(simulationTime.InterpolationAmount);
            chaseCamera.Update(
                scene.World,
                playerPose,
                player.Body.LinearVelocity,
                player.IsBoosting,
                vehicleControls.Look,
                gameTime);

            cameraPose = chaseCamera.Pose;
            cameraFieldOfView = chaseCamera.FieldOfView;

            workshopCamera.Update(
                scene.IsInWorkshop, playerPose, vehicleControls.Look, cameraPose, cameraFieldOfView, realTime);

            if (workshopCamera.IsActive)
            {
                (cameraPose, cameraFieldOfView) = (workshopCamera.Pose, workshopCamera.FieldOfView);
            }
            else if (crashCamera.IsActive)
            {
                crashCamera.Update(scene.World, playerPose.Position, realTime, gameTime);
                (cameraPose, cameraFieldOfView) = crashCamera.View;
            }
            else if (takedownShot.IsActive)
            {
                (cameraPose, cameraFieldOfView) = takedownShot.Update(
                    scene.World,
                    simulationTime.InterpolationAmount,
                    (cameraPose, cameraFieldOfView),
                    realTime,
                    gameTime);
            }
            else if (scene.Boss?.Entrance is { } entrance)
            {
                (cameraPose, cameraFieldOfView) = BossEntranceCamera.Get(
                    entrance, player, scene.Opponent!, simulationTime.InterpolationAmount);
            }
            else if (scene.IsInIntro)
            {
                (cameraPose, cameraFieldOfView) = RaceIntroCamera.Get(
                    scene.StreetRaces!,
                    player,
                    simulationTime.InterpolationAmount,
                    chaseCamera.Pose,
                    chaseCamera.FieldOfView);
            }
        }
    }
}
