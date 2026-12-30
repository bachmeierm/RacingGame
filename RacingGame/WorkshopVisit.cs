using System.Numerics;
using RacingGame.Audio;
using RacingGame.Hud;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>What the player does in the workshop: look at parts, mount them and drive out again.</summary>
/// <param name="tuning">The parts of the car.</param>
/// <param name="career">Pays for them.</param>
/// <param name="screen">The menu.</param>
/// <param name="camera">Shows the selected part.</param>
internal sealed class WorkshopVisit(
    CarTuning tuning, Career career, WorkshopScreen screen, WorkshopCamera camera)
{
    // How long the driver tries out a new part in seconds. New tires have to smoke.
    private const float RevTime = 0.55f;
    private const float BurnoutTime = 1.3f;

    private static readonly VehicleInput Parked = new(Throttle: 0f, Brake: 0f, Steering: 0f, Handbrake: true);

    // Only the engine and the wheels turn, the car does not move.
    private static readonly VehicleInput Rev = new(Throttle: 1f, Brake: 0f, Steering: 0f, Burnout: true);

    private float remainingRevTime;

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
        var previousPart = screen.Part;
        var isUsed = screen.Update(input, tuning, career, windowSize);
        camera.Part = screen.Part;

        if (screen.Part != previousPart)
        {
            sounds?.Move(GetArrival(screen.Part));
        }

        if (input.GoesBack || (isUsed && screen.Part == null))
        {
            IsOpen = false;
            hideout.Leave();
        }
        else if (isUsed && screen.Part is { } part)
        {
            Mount(part, player, sounds);
        }
    }

    private static LatchSound GetArrival(TuningPart? part) => part switch
    {
        TuningPart.Tires or TuningPart.Brakes or TuningPart.Suspension => LatchSound.Air,
        TuningPart.Turbo or TuningPart.Boost => LatchSound.Hiss,
        _ => LatchSound.Metal
    };

    private void Mount(TuningPart part, Vehicle player, WorkshopSynthesizer? sounds)
    {
        if (!tuning.TryBuy(part))
        {
            sounds?.Refuse();
            return;
        }

        player.ApplySettings(tuning.Car);
        screen.ShowPurchase(part);
        sounds?.Buy();
        remainingRevTime = part switch
        {
            TuningPart.Tires => BurnoutTime,
            TuningPart.Brakes or TuningPart.Suspension => 0f,
            _ => RevTime
        };
    }
}
