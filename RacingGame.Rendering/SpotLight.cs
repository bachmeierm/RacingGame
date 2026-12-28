using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>A lamp that shines into a cone.</summary>
/// <param name="Position">The position relative to the camera.</param>
/// <param name="Direction">The normalized direction of the middle of the cone.</param>
/// <param name="Color">The linear RGB color, multiplied by the brightness.</param>
/// <param name="Range">The distance in meters at which the light has faded completely.</param>
/// <param name="OuterCosine">The cosine of the angle between the direction and the edge of the cone.</param>
/// <param name="InnerCosine">The cosine of the angle up to which the light has its full brightness.</param>
/// <remarks>Must match View.hlsli.</remarks>
public readonly record struct SpotLight(
    Vector3 Position,
    Vector3 Direction,
    Vector3 Color,
    float Range,
    float OuterCosine,
    float InnerCosine);
