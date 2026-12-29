namespace RacingGame.Simulation;

public enum FragmentKind
{
    RailPart,
    RoadsideObject
}

/// <summary>What a loose body was before.</summary>
/// <param name="Kind">Where it comes from.</param>
/// <param name="Index">The index in <see cref="GameWorld.RailParts"/> or <see cref="GameWorld.Roadside"/>.</param>
public readonly record struct Fragment(FragmentKind Kind, int Index);
