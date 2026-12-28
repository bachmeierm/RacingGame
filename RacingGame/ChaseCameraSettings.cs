using RacingGame.Simulation;

namespace RacingGame;

/// <summary>
/// The values that define how the camera follows a vehicle. Rates state how quickly it catches up: after 1 / rate
/// seconds, 63 % of the difference is gone.
/// </summary>
internal sealed record ChaseCameraSettings
{
    /// <summary>The distance to the vehicle while it stands.</summary>
    [ValueRange(3f, 15f, "m")]
    public required float Distance { get; init; }

    /// <summary>The distance that is added at full speed.</summary>
    [ValueRange(0f, 5f, "m")]
    public required float ExtraDistance { get; init; }

    [ValueRange(30f, 90f, "°")]
    public required float FieldOfViewDegrees { get; init; }

    /// <summary>The angle that is added to the field of view at full speed.</summary>
    [ValueRange(0f, 40f, "°")]
    public required float ExtraFieldOfViewDegrees { get; init; }

    /// <summary>The speed at which distance and field of view reach their maximum.</summary>
    [ValueRange(50f, 450f, "km/h")]
    public required float FullSpeedKmh { get; init; }

    /// <summary>The height of the point that the camera looks at, above the center of mass.</summary>
    [ValueRange(0.5f, 3f, "m")]
    public required float TargetHeight { get; init; }

    /// <summary>The angle at which the camera looks down.</summary>
    [ValueRange(0f, 30f, "°")]
    public required float PitchDegrees { get; init; }

    /// <summary>How quickly the camera turns to the direction of movement.</summary>
    [ValueRange(1f, 20f, "1/s")]
    public required float TurnRate { get; init; }

    /// <summary>How quickly the camera follows changes of the height.</summary>
    [ValueRange(1f, 30f, "1/s")]
    public required float HeightRate { get; init; }

    /// <summary>How quickly distance and field of view follow the speed.</summary>
    [ValueRange(0.5f, 20f, "1/s")]
    public required float SpeedRate { get; init; }

    /// <summary>How quickly the camera follows the stick that looks around.</summary>
    [ValueRange(1f, 30f, "1/s")]
    public required float LookRate { get; init; }

    /// <summary>The distance that the boost adds.</summary>
    [ValueRange(0f, 5f, "m")]
    public required float BoostDistance { get; init; }

    /// <summary>The angle that the boost adds to the field of view.</summary>
    [ValueRange(0f, 30f, "°")]
    public required float BoostFieldOfViewDegrees { get; init; }

    /// <summary>How quickly the camera reacts to the boost.</summary>
    [ValueRange(0.5f, 20f, "1/s")]
    public required float BoostRate { get; init; }
}
