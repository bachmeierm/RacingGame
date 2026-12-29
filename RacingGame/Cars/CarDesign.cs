using System.Numerics;

namespace RacingGame.Cars;

/// <summary>
/// The lines that make up the look of a car. All of them refer to the center of a body with the size
/// <see cref="BodySize"/>, whose front is at -Z.
/// </summary>
internal sealed record CarDesign
{
    /// <summary>The body without the cabin. Cars with another size are stretched.</summary>
    public required Vector3 BodySize { get; init; }

    /// <summary>The height of hood, sill of the windows and trunk along the car.</summary>
    public required Curve Top { get; init; }

    /// <summary>Half of the width along the car, without the flares above the wheels.</summary>
    public required Curve Side { get; init; }

    /// <summary>The height of windshield, roof and rear window along the car.</summary>
    public required Curve Roof { get; init; }

    /// <summary>Half of the width of the cabin at the sill and at the roof.</summary>
    public required float SillWidth { get; init; }

    public required float RoofWidth { get; init; }

    /// <summary>Where the windshield ends and the rear window begins.</summary>
    public required float RoofStart { get; init; }

    public required float RoofEnd { get; init; }

    /// <summary>How far the wheels are from the center of the body, and how high above it.</summary>
    public required float AxleDistance { get; init; }

    public required float AxleHeight { get; init; }

    /// <summary>The radius of the openings for the wheels.</summary>
    public required float ArchRadius { get; init; }

    /// <summary>How far the flares stick out.</summary>
    public required float FlareWidth { get; init; }

    /// <summary>The height of a wing on the trunk, or 0 for none.</summary>
    public required float WingHeight { get; init; }

    /// <summary>Whether a single taillamp reaches from one side to the other.</summary>
    public required bool HasTaillampBar { get; init; }

    /// <summary>Whether the lamps of the police are on the roof.</summary>
    public required bool HasLightBar { get; init; }
}
