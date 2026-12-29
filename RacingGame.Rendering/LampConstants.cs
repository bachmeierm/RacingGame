using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>Where shaders find the lamps that never move.</summary>
/// <param name="Origin">The origin of the lamps relative to the camera.</param>
/// <param name="GridOffset">The first corner of the <see cref="LampGrid"/> relative to this origin.</param>
/// <param name="Columns">The number of cells along X, 0 without lamps.</param>
/// <param name="Rows">The number of cells along Z.</param>
/// <param name="LampBuffer">The buffer with <see cref="SpotLight"/>.</param>
/// <param name="CellBuffer">The buffer with <see cref="LampCell"/>.</param>
/// <param name="IndexBuffer">The buffer with the numbers of the lamps.</param>
/// <param name="BrokenBuffer">The buffer with a bit for each lamp that is off.</param>
/// <param name="FirstBroken">The first element in this buffer.</param>
/// <remarks>Must match View.hlsli.</remarks>
internal readonly record struct LampConstants(
    Vector3 Origin,
    Vector2 GridOffset,
    uint Columns,
    uint Rows,
    uint LampBuffer,
    uint CellBuffer,
    uint IndexBuffer,
    uint BrokenBuffer,
    uint FirstBroken);
