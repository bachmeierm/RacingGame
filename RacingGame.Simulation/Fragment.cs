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
/// The index in <see cref="GameWorld.RailParts"/> or <see cref="GameWorld.Roadside"/>, or a part of a car, see
/// <see cref="CarDebris"/>.
/// </param>
public readonly record struct Fragment(FragmentKind Kind, int Index)
{
    // The generated comparison allocates its comparers at the first use, long after loading.
    public bool Equals(Fragment other) => Kind == other.Kind && Index == other.Index;

    public override int GetHashCode() => HashCode.Combine((int)Kind, Index);
}
