using System.Numerics;

namespace RacingGame.Rendering;

/// <param name="Position">The position relative to the origin of the mesh.</param>
/// <param name="Normal">The normalized direction that the surface faces.</param>
/// <param name="Across">The distance to the right of the center line in meters. Like the rest, only for lanes.</param>
/// <param name="Along">The distance from the start of the street in meters.</param>
/// <param name="Width">The width of all lanes in meters.</param>
/// <param name="Length">The length of the street in meters.</param>
/// <param name="Material">What the surface consists of.</param>
/// <param name="Asphalt">The kind of asphalt, for lanes and junctions.</param>
/// <param name="Arrows">The arrows on the lanes.</param>
/// <remarks>Must match Street.hlsl.</remarks>
public readonly record struct StreetVertex(
    Vector3 Position,
    Vector3 Normal,
    float Across,
    float Along,
    float Width,
    float Length,
    StreetMaterial Material,
    StreetAsphalt Asphalt,
    StreetArrows Arrows) : IMeshVertex;
