namespace RacingGame;

/// <summary>
/// The values that define how the camera follows a vehicle. Rates state how quickly it catches up: after 1 / rate
/// seconds, 63 % of the difference is gone.
/// </summary>
internal sealed record ChaseCameraSettings
{
    public static ChaseCameraSettings Default { get; } = new()
    {
        Distance = 6.2f,
        ExtraDistance = 1.3f,
        FieldOfViewDegrees = 60f,
        ExtraFieldOfViewDegrees = 16f,
        FullSpeedKmh = 250f,
        TargetHeight = 1.2f,
        PitchDegrees = 9f,
        TurnRate = 6f,
        HeightRate = 8f,
        SpeedRate = 3f,
        LookRate = 10f
    };

    /// <summary>The distance to the vehicle while it stands.</summary>
    public required float Distance { get; init; }

    /// <summary>The distance that is added at full speed.</summary>
    public required float ExtraDistance { get; init; }

    public required float FieldOfViewDegrees { get; init; }

    /// <summary>The angle that is added to the field of view at full speed.</summary>
    public required float ExtraFieldOfViewDegrees { get; init; }

    /// <summary>The speed at which distance and field of view reach their maximum.</summary>
    public required float FullSpeedKmh { get; init; }

    /// <summary>The height of the point that the camera looks at, above the center of mass.</summary>
    public required float TargetHeight { get; init; }

    /// <summary>The angle at which the camera looks down.</summary>
    public required float PitchDegrees { get; init; }

    /// <summary>How quickly the camera turns to the direction of movement.</summary>
    public required float TurnRate { get; init; }

    /// <summary>How quickly the camera follows changes of the height.</summary>
    public required float HeightRate { get; init; }

    /// <summary>How quickly distance and field of view follow the speed.</summary>
    public required float SpeedRate { get; init; }

    /// <summary>How quickly the camera follows the stick that looks around.</summary>
    public required float LookRate { get; init; }
}
