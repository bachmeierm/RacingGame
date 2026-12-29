namespace RacingGame.Rendering;

/// <summary>What a part of a street consists of.</summary>
/// <remarks>Must match Street.hlsl.</remarks>
public enum StreetMaterial : uint
{
    /// <summary>The lanes of a street with their markings.</summary>
    Lanes,

    /// <summary>The area of a junction, which has no markings.</summary>
    Junction,
    Curb,
    Sidewalk
}
