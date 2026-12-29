using System.Numerics;
using RacingGame.Rendering;

namespace RacingGame.Hud;

/// <summary>
/// The menu while the game stands still, with a page for the options. Does not allocate while drawing.
/// </summary>
internal sealed class PauseMenu
{
    private const float VolumeStep = 0.1f;
    private const float Left = 70f;
    private const float Top = 120f;
    private const float Height = 800f;
    private const float Padding = 40f;

    private static readonly PauseCommand[] Commands =
    [
        PauseCommand.Resume,
        PauseCommand.OpenMap,
        PauseCommand.RestartRace,
        PauseCommand.GiveUpRace,
        PauseCommand.None,
        PauseCommand.Quit
    ];

    private static readonly int OptionsLine = Array.IndexOf(Commands, PauseCommand.None);
    private static readonly int QuitLine = Array.IndexOf(Commands, PauseCommand.Quit);
    private static readonly int QualityCount = Enum.GetValues<GraphicsQuality>().Length;

    private readonly MenuList list = new(GetPosition(330f), width: 780f);
    private readonly MenuEntry[] mainPage = new MenuEntry[Commands.Length];
    private readonly MenuEntry[] optionsPage = new MenuEntry[(int)OptionsEntry.Count];
    private bool showsOptions;
    private bool losesRespect;

    private MenuEntry[] Page => showsOptions ? optionsPage : mainPage;

    /// <summary>Shows the first page.</summary>
    public void Open()
    {
        showsOptions = false;
        list.Open();
    }

    /// <param name="input">What the player does.</param>
    /// <param name="scene">Decides what is possible.</param>
    /// <param name="options">Receives what the player changes. A change allocates memory.</param>
    /// <param name="windowSize">The size of the window in pixels.</param>
    public PauseCommand Update(in MenuInput input, GameScene scene, ref PlayerOptions options, Vector2 windowSize)
    {
        UpdateEntries(scene, options);

        if (input.GoesBack)
        {
            return GoBack();
        }

        var direction = list.Update(input, Page, windowSize.Y / HudCanvas.Height);

        if (direction == 0)
        {
            return PauseCommand.None;
        }

        if (showsOptions)
        {
            return ChangeOption((OptionsEntry)list.Selected, direction, ref options);
        }

        if (list.Selected == OptionsLine)
        {
            showsOptions = true;
            list.Open();
            return PauseCommand.None;
        }

        return Commands[list.Selected];
    }

    /// <param name="canvas">Where to draw.</param>
    public void Draw(HudCanvas canvas)
    {
        canvas.FillRectangle(Vector2.Zero, new Vector2(canvas.Width, HudCanvas.Height), 0xA0100804);
        canvas.DrawPanel(new Vector2(Left, Top), new Vector2(880f, Height), HudColors.Cyan);
        canvas.DrawText(
            GetPosition(160f),
            showsOptions ? "EINSTELLUNGEN" : "PAUSE",
            size: 110f,
            HudColors.White,
            glow: 0.7f);
        list.Draw(canvas, Page);

        var hint = !showsOptions && list.Selected == QuitLine && losesRespect
            ? "UNGESICHERTER RESPEKT GEHT VERLOREN"
            : "ENTER / A  WÄHLEN     ESC / B  ZURÜCK";
        canvas.DrawText(GetPosition(850f), hint, size: 26f, HudColors.Gray);
    }

    /// <returns>The place at this height next to the leaning edge.</returns>
    private static Vector2 GetPosition(float y) =>
        new(Left + Padding + (Top + Height - y) * HudCanvas.Lean, y);

    private PauseCommand GoBack()
    {
        if (!showsOptions)
        {
            return PauseCommand.Resume;
        }

        showsOptions = false;
        list.Open(OptionsLine);

        return PauseCommand.None;
    }

    private PauseCommand ChangeOption(OptionsEntry entry, int direction, ref PlayerOptions options)
    {
        switch (entry)
        {
            case OptionsEntry.Quality:
                var quality = ((int)options.Quality + direction + QualityCount) % QualityCount;
                options = options with { Quality = (GraphicsQuality)quality };
                break;

            case OptionsEntry.Volume:
                var volume = MathF.Round(options.Volume / VolumeStep + direction) * VolumeStep;
                options = options with { Volume = Math.Clamp(volume, 0f, 1f) };
                break;

            case OptionsEntry.Fullscreen:
                options = options with { IsFullscreen = !options.IsFullscreen };
                break;

            default:
                return GoBack();
        }

        return PauseCommand.None;
    }

    private void UpdateEntries(GameScene scene, PlayerOptions options)
    {
        losesRespect = scene.Night is { Career.Money.Tonight: > 0 };

        mainPage[0] = new MenuEntry("WEITER");
        mainPage[1] = new MenuEntry("KARTE", IsEnabled: scene.Location != null);
        mainPage[2] = new MenuEntry("RENNEN NEU STARTEN", IsEnabled: scene.CanRestartRace);
        mainPage[3] = new MenuEntry("RENNEN ABBRECHEN", IsEnabled: scene.IsInRace);
        mainPage[4] = new MenuEntry("EINSTELLUNGEN");
        mainPage[5] = new MenuEntry("BEENDEN");

        optionsPage[(int)OptionsEntry.Quality] = new MenuEntry("GRAFIK", GetName(options.Quality));
        optionsPage[(int)OptionsEntry.Volume] = new MenuEntry("LAUTSTÄRKE", Share: options.Volume);
        optionsPage[(int)OptionsEntry.Fullscreen] = new MenuEntry("VOLLBILD", options.IsFullscreen ? "AN" : "AUS");
        optionsPage[(int)OptionsEntry.Back] = new MenuEntry("ZURÜCK");
    }

    private static string GetName(GraphicsQuality quality) => quality switch
    {
        GraphicsQuality.Low => "NIEDRIG",
        GraphicsQuality.Medium => "MITTEL",
        GraphicsQuality.High => "HOCH",
        GraphicsQuality.Ultra => "ULTRA",
        _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, message: null)
    };

    private enum OptionsEntry
    {
        Quality,
        Volume,
        Fullscreen,
        Back,
        Count
    }
}
