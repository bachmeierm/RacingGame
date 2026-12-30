namespace RacingGame.Rendering;

/// <summary>The kind and age of the surface of a street.</summary>
/// <remarks>Must match Asphalt.hlsli.</remarks>
public enum StreetAsphalt : uint
{
    /// <summary>Nearly black and without damage.</summary>
    Fresh,

    /// <summary>Gray with a few patches.</summary>
    Common,

    /// <summary>Bright, with cracks, many patches and worn paint.</summary>
    Old,

    /// <summary>Slabs with joints, for heavy trucks.</summary>
    Concrete
}
