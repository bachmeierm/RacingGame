using System.Numerics;
using RacingGame.Audio;
using RacingGame.Cars;
using RacingGame.Hud;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>What the player does in the workshop: look at parts, mount them and drive out again.</summary>
/// <param name="tuning">The parts of the car.</param>
/// <param name="styling">Its look.</param>
/// <param name="screen">The menu.</param>
/// <param name="camera">Shows the selected part.</param>
internal sealed class WorkshopVisit(
    CarTuning tuning, CarStyling styling, WorkshopScreen screen, WorkshopCamera camera)
{
    // How long the driver tries out a new part in seconds. New tires have to smoke.
    private const float RevTime = 0.55f;
    private const float BurnoutTime = 1.3f;

    private static readonly VehicleInput Parked = new(Throttle: 0f, Brake: 0f, Steering: 0f, Handbrake: true);

    // Only the engine and the wheels turn, the car does not move.
    private static readonly VehicleInput Rev = new(Throttle: 1f, Brake: 0f, Steering: 0f, Burnout: true);

    // How quickly the hood follows.
    private const float HoodRate = 6f;

    private float remainingRevTime;
    private float hoodOpening;

    /// <summary>Whether the player uses the menu.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>What the car does while the player uses the menu.</summary>
    public VehicleInput CarInput => remainingRevTime > 0f ? Rev : Parked;

    /// <summary>Must be called when the car has entered the workshop.</summary>
    public void Open()
    {
        IsOpen = true;
        remainingRevTime = 0f;
        screen.Open();
    }

    /// <summary>Must be called in every frame while the menu is open.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="hideout">The workshop.</param>
    /// <param name="player">The car, which gets the new parts at once.</param>
    /// <param name="sounds">Lets the menu be heard, or null without sound.</param>
    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="deltaTime">The time since the last frame in seconds.</param>
    public void Update(
        in MenuInput input,
        Hideout hideout,
        Vehicle player,
        WorkshopSynthesizer? sounds,
        Vector2 windowSize,
        float deltaTime)
    {
        remainingRevTime -= deltaTime;
        var command = screen.Update(input, windowSize);

        if (screen.View != camera.View || command == WorkshopCommand.ShowVariant)
        {
            sounds?.Move(GetArrival(screen.View));
        }

        camera.View = screen.View;

        switch (command)
        {
            case WorkshopCommand.DriveOut:
                IsOpen = false;
                hideout.Leave();
                break;

            case WorkshopCommand.MountPart:
                Mount(screen.Part!.Value, player, sounds);
                break;

            case WorkshopCommand.MountStyle:
                Mount(screen.StylePart!.Value, sounds);
                break;

            case WorkshopCommand.Paint:
                Finish(styling.TryPaint(), "NEUER LACK", sounds);
                break;
        }
    }

    /// <summary>Must be called in every frame, because the hood also closes after the car has left.</summary>
    /// <param name="deltaTime">The time since the last frame in seconds.</param>
    /// <returns>How the car looks now.</returns>
    public PlayerCarLook UpdateLook(float deltaTime)
    {
        var target = IsOpen && camera.View is WorkshopView.Engine or WorkshopView.Turbo ? 1f : 0f;
        hoodOpening += (target - hoodOpening) * (1f - MathF.Exp(-HoodRate * deltaTime));

        // The last bit is not visible, but the parts below the hood would still be drawn.
        hoodOpening = target == 0f && hoodOpening < 0.002f ? 0f : hoodOpening;

        return new PlayerCarLook(
            styling.Shown,
            hoodOpening,
            HasTunedEngine: tuning.GetStage(TuningPart.Engine) > 0,
            HasTurbo: tuning.GetStage(TuningPart.Turbo) > 0);
    }

    private static LatchSound GetArrival(WorkshopView view) => view switch
    {
        WorkshopView.Tires or WorkshopView.Brakes or WorkshopView.Suspension or WorkshopView.Rims => LatchSound.Air,
        WorkshopView.Turbo or WorkshopView.Boost or WorkshopView.Paint or WorkshopView.Underglow => LatchSound.Hiss,
        _ => LatchSound.Metal
    };

    private void Mount(StylePart part, WorkshopSynthesizer? sounds)
    {
        // The player confirms what is mounted already.
        if (!styling.IsMounted(part))
        {
            var isMounted = styling.TryMount(part);
            Finish(
                isMounted, $"{StyleNames.Get(part)} {StyleNames.Get(part, styling.Shown.Get(part))}", sounds);
        }
    }

    private void Finish(bool isDone, string purchase, WorkshopSynthesizer? sounds)
    {
        if (!isDone)
        {
            sounds?.Refuse();
            return;
        }

        screen.ShowPurchase(purchase);
        sounds?.Buy();
    }

    private void Mount(TuningPart part, Vehicle player, WorkshopSynthesizer? sounds)
    {
        var isDone = tuning.TryBuy(part);
        Finish(isDone, $"{TuningNames.Get(part)} STUFE {tuning.GetStage(part)}", sounds);

        if (!isDone)
        {
            return;
        }

        player.ApplySettings(tuning.Car);
        remainingRevTime = part switch
        {
            TuningPart.Tires => BurnoutTime,
            TuningPart.Brakes or TuningPart.Suspension => 0f,
            _ => RevTime
        };
    }
}
