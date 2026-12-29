namespace RacingGame.Simulation;

public enum FragmentKind
{
    RailPart,
    RoadsideObject,
    CarPart
}

/// <summary>What a loose body was before.</summary>
/// <param name="Kind">Where it comes from.</param>
/// <param name="Index">
/// The index in <see cref="GameWorld.RailParts"/> or <see cref="GameWorld.Roadside"/>, or the number of the car part in
/// <see cref="CarDebris"/>.
/// </param>
public readonly record struct Fragment(FragmentKind Kind, int Index);
