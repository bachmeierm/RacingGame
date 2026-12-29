using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>Neighboring plants or rocks with the same shape, which are drawn together or not at all.</summary>
/// <param name="Shape">The number returned by <see cref="Renderer.AddNatureShape"/>.</param>
/// <param name="FirstInstance">The first one in the instances of <see cref="Renderer.ShowNature"/>.</param>
/// <param name="InstanceCount">The number of plants or rocks.</param>
/// <param name="Position">The origin of the instances relative to the camera.</param>
/// <param name="Radius">The radius of a sphere around the origin that contains everything.</param>
public readonly record struct NatureBatch(
    int Shape,
    uint FirstInstance,
    uint InstanceCount,
    Vector3 Position,
    float Radius);
