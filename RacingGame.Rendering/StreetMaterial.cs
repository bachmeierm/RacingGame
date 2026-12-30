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
    Sidewalk,

    /// <summary>The dry lanes of a country road.</summary>
    CountryLanes,

    /// <summary>The same with a continuous line in the middle.</summary>
    CountryCurve,

    /// <summary>The dry shoulder of a country road with diagonal lines.</summary>
    CountryHatching
}
