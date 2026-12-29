using System.Numerics;

namespace RacingGame.Rendering;

/// <param name="Position">The position relative to the origin of the mesh.</param>
/// <param name="Normal">The normalized direction that the surface faces.</param>
/// <param name="Color">The linear RGB color of the walls.</param>
/// <param name="Place">The distance from the left edge of the wall and from the floor in meters.</param>
/// <param name="Size">The width and the height above the floor of the whole wall or sign in meters.</param>
/// <param name="Surface">What the wall consists of.</param>
/// <param name="Seed">Makes similar buildings look different.</param>
/// <remarks>Must match Building.hlsl.</remarks>
public readonly record struct BuildingVertex(
    Vector3 Position,
    Vector3 Normal,
    Vector3 Color,
    Vector2 Place,
    Vector2 Size,
    BuildingSurface Surface,
    uint Seed) : IMeshVertex;
