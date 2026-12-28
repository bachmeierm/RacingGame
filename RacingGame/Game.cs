using System.Diagnostics;
using System.Numerics;
using RacingGame.Rendering;
using RacingGame.RHI.Vulkan;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.Windowing;

namespace RacingGame;

internal sealed class Game : IDisposable
{
    // Limits the steps of the simulation and the movement of the camera after a pause, for example while the window is
    // dragged. The game runs slower than real time below 10 frames per second.
    private const float MaxDeltaTime = 0.1f;

    private readonly IWindow window;
    private readonly IInputContext input;
    private readonly DebugOverlay debugOverlay;
    private readonly VulkanDevice device;
    private readonly Renderer renderer;

    private readonly FreeCamera camera = new(new WorldPosition(0, 3, 0));
    private readonly FreeCameraControls cameraControls;
    private readonly TestScene scene = new();
    private readonly FixedTimeStep simulationTime = new(PhysicsWorld.TimeStep);

    private long allocatedBytes;

    /// <param name="onValidationMessage">Receives messages of the Vulkan validation, which is off if this is null.</param>
    public Game(Action<string>? onValidationMessage)
    {
        window = Window.Create(WindowOptions.DefaultVulkan with
        {
            Title = "Nightshift",
            Size = new Vector2D<int>(1280, 720)
        });
        window.Initialize();

        input = window.CreateInput();
        var keyboard = input.Keyboards[0];
        var mouse = input.Mice[0];

        cameraControls = new FreeCameraControls(keyboard, mouse);
        debugOverlay = new DebugOverlay(keyboard, mouse, WindowScale.Get(window));
        keyboard.KeyDown += OnKeyDown;

        var size = window.FramebufferSize;
        device = new VulkanDevice(window.VkSurface!, onValidationMessage);
        renderer = new Renderer(device, (uint)size.X, (uint)size.Y, debugOverlay.Fonts);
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
        if (key == Key.R)
        {
            scene.Reset();
        }
    }

    /// <returns>False if nothing was drawn.</returns>
    private bool RunFrame(float deltaTime)
    {
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        window.DoEvents();
        camera.Update(cameraControls.Read(), deltaTime);

        for (var steps = simulationTime.Advance(deltaTime); steps > 0; steps--)
        {
            scene.World.Step();
        }

        var view = camera.CreateView();
        var boxes = scene.CreateInstances(camera.Position, simulationTime.InterpolationAmount);
        var size = window.FramebufferSize;

        var overlayBefore = GC.GetAllocatedBytesForCurrentThread();
        var userInterface = debugOverlay.Update(new Vector2(size.X, size.Y), deltaTime, camera.Position, allocatedBytes);
        var overlayBytes = GC.GetAllocatedBytesForCurrentThread() - overlayBefore;

        var hasRendered = renderer.Render((uint)size.X, (uint)size.Y, view, boxes, userInterface);
        allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore - overlayBytes;

        return hasRendered;
    }
}
