using System.Numerics;

namespace RacingGame.Simulation.Vehicles;

/// <summary>The values that define how a vehicle drives.</summary>
public sealed record VehicleSettings
{
    /// <summary>The mass in kg.</summary>
    public required float Mass { get; init; }

    /// <summary>The edge lengths of the body without wheels. Its center is the center of mass.</summary>
    public required Vector3 BodySize { get; init; }

    /// <summary>The friction coefficient of the body when it touches the world.</summary>
    public required float BodyFriction { get; init; }

    /// <summary>The distance between the front and the rear axle.</summary>
    public required float Wheelbase { get; init; }

    /// <summary>The distance between the left and the right wheels.</summary>
    public required float TrackWidth { get; init; }

    public required float WheelRadius { get; init; }

    /// <summary>The height of the upper end of the springs above the center of mass.</summary>
    public required float SuspensionMountHeight { get; init; }

    /// <summary>The distance from the upper end of a relaxed spring to the center of the wheel.</summary>
    public required float SuspensionLength { get; init; }

    /// <summary>The stiffness of the spring of one wheel in N/m.</summary>
    public required float SpringStiffness { get; init; }

    /// <summary>The damping of one wheel in Ns/m.</summary>
    public required float SpringDamping { get; init; }
}
