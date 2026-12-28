using System.Diagnostics;
using System.Numerics;
using RacingGame.Rendering;
using RacingGame.RHI.Vulkan;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;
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

    // Leaves some road behind the car.
    private const int PlayerStartSample = 10;

    private readonly IWindow window;
    private readonly IInputContext input;
    private readonly DebugOverlay debugOverlay;
    private readonly VulkanDevice device;
    private readonly Renderer renderer;

    private readonly VehicleControls vehicleControls;
    private readonly ChaseCamera chaseCamera;
    private readonly FreeCamera freeCamera = new(default);
    private readonly FreeCameraControls freeCameraControls;
    private readonly TestScene scene;
    private readonly SceneMeshes meshes;
    private readonly FixedTimeStep simulationTime = new(PhysicsWorld.TimeStep);

    private bool usesFreeCamera;
    private Pose cameraPose;
    private float cameraFieldOfView;
    private long allocatedBytes;

    /// <param name="onValidationMessage">Receives messages of the Vulkan validation, which is off if this is null.</param>
    public Game(Action<string>? onValidationMessage)
    {
        var carFile = new SettingsFile<VehicleSettings>(DataFolder.GetPath("test-car.json"));
        var cameraFile = new SettingsFile<ChaseCameraSettings>(DataFolder.GetPath("chase-camera.json"));
        var carSettings = carFile.Load();
        var cameraSettings = cameraFile.Load();

        var road = new Road(RoadFile.Load(DataFolder.GetPath("test-road.json")));
        var terrain = TerrainFitting.Fit(TerrainFile.Load(DataFolder.GetPath("test-terrain.bin")), road);
        var playerStart = road.Samples[PlayerStartSample].GetPose(height: 0.5f);
        scene = new TestScene(carSettings, road, terrain, playerStart);
        chaseCamera = new ChaseCamera(cameraSettings);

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
                "Car", carFile, carSettings, copy: values => values with { }, scene.Player.ApplySettings),
            new TuningPanel<ChaseCameraSettings>(
                "Camera",
                cameraFile,
                cameraSettings,
                copy: values => values with { },
                values => chaseCamera.Settings = values));
        debugOverlay = new DebugOverlay(keyboard, mouse, WindowScale.Get(window), tuningWindow);
        keyboard.KeyDown += OnKeyDown;

        var size = window.FramebufferSize;
        device = new VulkanDevice(window.VkSurface!, onValidationMessage);
        renderer = new Renderer(device, (uint)size.X, (uint)size.Y, debugOverlay.Fonts);

        meshes = new SceneMeshes(renderer);
        meshes.Add(scene.Hills);
        meshes.ShowRoad(road);
        meshes.ShowTerrain(terrain);
    }

    public void Run()
    {
        var lastFrame = Stopwatch.GetTimestamp();

        // Polls instead of using IsEventDriven, which sometimes misses the close request of an idle window.
        while (!window.IsClosing)
        {
            var now = Stopwatch.GetTimestamp();
            var deltaTime = (float)Stopwatch.GetElapsedTime(lastFrame, now).TotalSeconds;
            lastFrame = now;

            if (!RunFrame(Math.Min(deltaTime, MaxDeltaTime)))
            {
                // Presenting paces the loop. Without it, a minimized window would occupy a CPU core.
                Thread.Sleep(millisecondsTimeout: 5);
            }
        }
    }

    public void Dispose()
    {
        renderer.Dispose();
        device.Dispose();
        debugOverlay.Dispose();
        input.Dispose();
        window.Dispose();
    }

    private void OnKeyDown(IKeyboard source, Key key, int scancode)
    {
        switch (key)
        {
            case Key.F2:
                usesFreeCamera = !usesFreeCamera;
                freeCamera.Place(cameraPose);
                chaseCamera.Reset();
                break;

            case Key.F11:
                window.WindowState = window.WindowState == WindowState.Fullscreen
                    ? WindowState.Normal
                    : WindowState.Fullscreen;
                break;
        }
    }

    /// <returns>False if nothing was drawn.</returns>
    private bool RunFrame(float deltaTime)
    {
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        window.DoEvents();
        Simulate(deltaTime);
        UpdateCamera(deltaTime);

        var view = SceneCamera.CreateView(cameraPose, cameraFieldOfView);
        var boxes = scene.CreateInstances(cameraPose.Position, simulationTime.InterpolationAmount);
        var meshInstances = meshes.CreateInstances(cameraPose.Position);
        var size = window.FramebufferSize;

        var statistics = new FrameStatistics(
            allocatedBytes,
            renderer.GetGpuTime(RenderPass.Scene),
            renderer.GetGpuTime(RenderPass.UserInterface));

        var overlayBefore = GC.GetAllocatedBytesForCurrentThread();
        var userInterface = debugOverlay.Update(
            new Vector2(size.X, size.Y), deltaTime, scene.Player, statistics);
        var overlayBytes = GC.GetAllocatedBytesForCurrentThread() - overlayBefore;

        var hasRendered = renderer.Render((uint)size.X, (uint)size.Y, view, boxes, meshInstances, userInterface);
        allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore - overlayBytes;

        return hasRendered;
    }

    private void Simulate(float deltaTime)
    {
        vehicleControls.Update(usesKeyboard: !usesFreeCamera && !debugOverlay.UsesKeyboard);
        scene.Player.Input = vehicleControls.Input;

        if (vehicleControls.WantsRecovery)
        {
            scene.Player.Recover();
        }

        for (var steps = simulationTime.Advance(deltaTime); steps > 0; steps--)
        {
            scene.World.Step();
        }
    }

    private void UpdateCamera(float deltaTime)
    {
        if (usesFreeCamera)
        {
            freeCamera.Update(freeCameraControls.Read(), deltaTime);
            cameraPose = freeCamera.Pose;
            cameraFieldOfView = FreeCamera.FieldOfView;
        }
        else
        {
            var player = scene.Player;
            var playerPose = player.GetInterpolatedPose(simulationTime.InterpolationAmount);
            chaseCamera.Update(
                playerPose, player.Body.LinearVelocity, player.IsBoosting, vehicleControls.Look, deltaTime);

            cameraPose = chaseCamera.Pose;
            cameraFieldOfView = chaseCamera.FieldOfView;
        }
    }
}
