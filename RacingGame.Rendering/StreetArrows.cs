namespace RacingGame.Rendering;

/// <summary>Where the arrows on the lanes point, seen from a car that leaves the street.</summary>
/// <remarks>Must match Street.hlsl.</remarks>
[Flags]
public enum StreetArrows : uint
{
    None = 0,
    StartLeft = 1,
    StartAhead = 2,
    StartRight = 4,
    EndLeft = 8,
    EndAhead = 16,
    EndRight = 32
}
