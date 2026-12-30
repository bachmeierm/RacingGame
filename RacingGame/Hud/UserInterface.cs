using System.Numerics;
using ImGuiNET;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Vehicles;
using RacingGame.Tuning;
using Silk.NET.Input;

namespace RacingGame.Hud;

/// <summary>
/// Shows the speedometer, the duel, risky driving, pursuits, money, races, Mara, debug information and the editor with
/// Dear ImGui. F1 opens and closes the debug information. Only debug information and editor may allocate.
/// </summary>
internal sealed class UserInterface : IDisposable
{
    private const float FontSize = 13f;
    private const float WindowMargin = 16f;

    private readonly IMouse mouse;
    private readonly TuningWindow tuningWindow;
    private readonly WorkshopScreen? workshop;
    private readonly HudCanvas canvas;
    private readonly DuelDisplay duelDisplay = new();
    private readonly RiskDisplay riskDisplay = new();
    private readonly PursuitDisplay pursuitDisplay = new();
    private readonly CrashDisplay crashDisplay = new();
    private readonly TakedownDisplay takedownDisplay = new();
    private readonly ProgressDisplay progressDisplay = new();
    private readonly StreetRaceDisplay streetRaceDisplay = new();
    private readonly BossDisplay bossDisplay = new();
    private readonly StreetDisplay streetDisplay = new();
    private Minimap? minimap;
    private MapScreen? mapScreen;
    private readonly PauseMenu pauseMenu = new();
    private bool showsMap;
    private bool showsMenu;
    private readonly Fade fade = new();
    private readonly Speedometer speedometer = new();
    private readonly float scale;
    private bool isOpen = true;
    private EditorWindow? editorWindow;

    /// <param name="keyboard">Opens and closes the overlay.</param>
    /// <param name="mouse">Controls the overlay.</param>
    /// <param name="scale">Enlarges the debug windows and the editor on displays with a high resolution.</param>
    /// <param name="displayHeight">The height of the display in pixels, up to which the other text is sharp.</param>
    /// <param name="tuningWindow">Opens together with the overlay.</param>
    /// <param name="workshop">Is visible while the car stands in the workshop, or null without one.</param>
    public UserInterface(
        IKeyboard keyboard,
        IMouse mouse,
        float scale,
        float displayHeight,
        TuningWindow tuningWindow,
        WorkshopScreen? workshop)
    {
        this.mouse = mouse;
        this.tuningWindow = tuningWindow;
        this.workshop = workshop;
        this.scale = scale;

        ImGui.CreateContext();
        var io = ImGui.GetIO();
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
        DisableSettingsFile(io);
        AddFont(io.Fonts, MathF.Round(FontSize * scale));
        canvas = new HudCanvas(io.Fonts, displayHeight);
        ImGui.GetStyle().ScaleAllSizes(scale);

        ImGuiKeyboard.Connect(keyboard, isActive: () => HasWindows);
        keyboard.KeyDown += OnKeyDown;
        mouse.Scroll += OnScroll;
    }

    public ImFontAtlasPtr Fonts => ImGui.GetIO().Fonts;

    /// <summary>Whether the camera shows a car that the player has wrecked instead of their own.</summary>
    public bool IsWatchingTakedown { get; set; }

    /// <summary>True while the keyboard types into a field.</summary>
    public bool UsesKeyboard => HasWindows && ImGui.GetIO().WantTextInput;

    /// <summary>True while the mouse is over a window or drags something in it.</summary>
    public bool UsesMouse => HasWindows && ImGui.GetIO().WantCaptureMouse;

    private bool HasWindows => isOpen || editorWindow != null;

    /// <param name="window">The window of the editor, or null to hide it.</param>
    public void ShowEditor(EditorWindow? window)
    {
        editorWindow = window;

        // Keys that are released while nothing is visible would stay pressed.
        ImGui.GetIO().ClearInputKeys();
    }

    /// <summary>Must be called whenever the streets have changed. Allocates memory.</summary>
    /// <param name="image">The streets, or null without a city.</param>
    /// <param name="map">Knows the same streets.</param>
    public void SetMap(MapImage? image, RoadMap? map)
    {
        var painter = image == null || map == null ? null : new MapPainter(image, map);
        minimap = painter == null ? null : new Minimap(painter);
        mapScreen = painter == null ? null : new MapScreen(image!, painter);
    }

    /// <summary>Shows the big map instead of all other displays.</summary>
    /// <param name="center">The place in its middle.</param>
    /// <returns>The map, or null without a city.</returns>
    public MapScreen? OpenMap(WorldPosition center)
    {
        mapScreen?.Open(center);
        showsMap = mapScreen != null;

        return mapScreen;
    }

    /// <summary>Shows the pause menu on top of the displays.</summary>
    public PauseMenu OpenMenu()
    {
        pauseMenu.Open();
        showsMenu = true;

        return pauseMenu;
    }

    /// <summary>Hides the big map and the menu.</summary>
    public void CloseScreens()
    {
        showsMap = false;
        showsMenu = false;
    }

    /// <summary>Hides that the player was moved to another place.</summary>
    public void StartFade() => fade.Start();

    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="deltaTime">The time since the last frame in seconds.</param>
    /// <param name="scene">What to show.</param>
    /// <param name="statistics">The cost of the last frames.</param>
    /// <returns>The data to draw.</returns>
    public ImDrawDataPtr Update(Vector2 windowSize, float deltaTime, GameScene scene, in FrameStatistics statistics)
    {
        var io = ImGui.GetIO();
        io.DisplaySize = windowSize;
        io.DeltaTime = deltaTime;
        io.AddMousePosEvent(mouse.Position.X, mouse.Position.Y);
        io.AddMouseButtonEvent((int)ImGuiMouseButton.Left, mouse.IsButtonPressed(MouseButton.Left));

        ImGui.NewFrame();

        // The editor needs the space.
        if (editorWindow != null)
        {
            editorWindow.Draw(scale);
        }
        else
        {
            fade.Draw(windowSize, deltaTime);
            canvas.Begin(windowSize, deltaTime);

            if (showsMap)
            {
                mapScreen!.Draw(canvas, scene);
            }
            else if (showsMenu)
            {
                pauseMenu.Draw(canvas);
            }
            else
            {
                DrawDisplays(scene);
            }

            if (isOpen)
            {
                DrawDebugWindow(io, scene.Player, statistics);
                tuningWindow.Draw(scale);
            }
        }

        ImGui.Render();

        return ImGui.GetDrawData();
    }

    public void Dispose()
    {
        ImGui.DestroyContext();
    }

    private void DrawDisplays(GameScene scene)
    {
        if (scene.IsInWorkshop)
        {
            workshop!.Draw(canvas);
            return;
        }

        if (scene.IsInIntro)
        {
            StreetRaceDisplay.DrawIntro(canvas, scene.StreetRaces!.CurrentEvent!.Plan);
            return;
        }

        if (scene.Boss?.Entrance is { } entrance)
        {
            BossDisplay.DrawEntrance(canvas, entrance);
            return;
        }

        if (scene.Takedowns != null)
        {
            takedownDisplay.Draw(canvas, scene.Takedowns, IsWatchingTakedown);
        }

        if (IsWatchingTakedown)
        {
            return;
        }

        if (scene.Crash != null)
        {
            crashDisplay.Draw(canvas, scene.Crash);

            if (scene.Crash.IsActive)
            {
                return;
            }
        }

        speedometer.Draw(canvas, scene.Player);

        if (scene.Location != null)
        {
            minimap?.Draw(canvas, scene);
            streetDisplay.Draw(canvas, scene.Location);
        }

        if (scene.RiskyDriving != null)
        {
            riskDisplay.Draw(canvas, scene.RiskyDriving);
        }

        if (scene.Police != null)
        {
            pursuitDisplay.Draw(canvas, scene.Police);
        }

        if (scene.Night != null && scene.Race is not { Duel: not null })
        {
            progressDisplay.Draw(canvas, scene.Night, scene.Boss, scene.Player.Body.Pose);
        }

        var isHunted = scene.Police is { Pursuit.State: not PursuitState.None };

        if (scene.StreetRaces != null)
        {
            streetRaceDisplay.Draw(
                canvas, scene.StreetRaces, scene.Player.Body.Pose, canStart: !isHunted, scene.Night?.Career);
        }

        if (scene.Boss != null)
        {
            bossDisplay.Draw(canvas, scene.Boss, isHunted);
        }

        if (scene.Race != null)
        {
            duelDisplay.Draw(
                canvas, scene.Race.Duel, scene.Race.RemainingDistance, isForQuarter: scene.Boss != null);
        }
    }

    private void DrawDebugWindow(ImGuiIOPtr io, Vehicle player, in FrameStatistics statistics)
    {
        ImGui.SetNextWindowPos(new Vector2(WindowMargin * scale), ImGuiCond.FirstUseEver);
        ImGui.Begin("Debug (F1)", ImGuiWindowFlags.AlwaysAutoResize);
        ImGui.Text($"{io.Framerate:F0} FPS, {1000f / io.Framerate:F2} ms");
        ImGui.Text($"GPU: shadows {statistics.ShadowTime:F2} ms, fog {statistics.FogTime:F2} ms");
        ImGui.Text($"     reflection {statistics.ReflectionTime:F2} ms, scene {statistics.SceneTime:F2} ms");
        ImGui.Text(
            $"     bloom {statistics.BloomTime:F2} ms, tone mapping {statistics.ToneMappingTime:F2} ms, " +
            $"interface {statistics.UserInterfaceTime:F2} ms");
        ImGui.Text($"Allocated per frame without this window: {statistics.AllocatedBytes} B");
        ImGui.Text($"Speed: {player.ForwardSpeed * 3.6f:F0} km/h");
        var driftAngle = player.IsDrifting ? float.RadiansToDegrees(MathF.Abs(player.SlideAngle)) : 0f;
        ImGui.Text($"Drift: {driftAngle:F0}°");
        ImGui.ProgressBar(
            player.BoostAmount, new Vector2(-1f, 0f), $"Boost {player.BoostAmount * 100f:F0} %");
        ImGui.Separator();
        ImGui.Text("Drive: gamepad or WASD. Back on the road: Y or R");
        ImGui.Text("Handbrake: A or Space. Boost: B or left Shift");
        ImGui.Text("Free camera: F2, then WASD, Q/E, Shift and right mouse button");
        ImGui.Text("Race and duel: Enter or X. Opponent ahead or behind: F4");
        ImGui.Text("Menu: Escape or Start. Map: M or Back. Editor: F3. Fullscreen: F11");
        ImGui.End();
    }

    /// <summary>
    /// Keeps ImGui from writing imgui.ini to the working directory. Only the native structure allows to remove the name.
    /// </summary>
    private static unsafe void DisableSettingsFile(ImGuiIOPtr io)
    {
        io.NativePtr->IniFilename = null;
    }

    private static unsafe ImFontPtr AddFont(ImFontAtlasPtr fonts, float size)
    {
        var configuration = new ImFontConfigPtr(ImGuiNative.ImFontConfig_ImFontConfig());
        configuration.SizePixels = size;
        var font = fonts.AddFontDefault(configuration);
        configuration.Destroy();

        return font;
    }

    private void OnScroll(IMouse source, ScrollWheel wheel)
    {
        if (HasWindows)
        {
            ImGui.GetIO().AddMouseWheelEvent(wheel.X, wheel.Y);
        }
    }

    private void OnKeyDown(IKeyboard source, Key key, int scancode)
    {
        if (key == Key.F1)
        {
            isOpen = !isOpen;

            // Keys that are released while the overlay is closed would stay pressed.
            ImGui.GetIO().ClearInputKeys();
        }
    }
}
