using System.Numerics;

namespace RacingGame;

/// <summary>What the player does on the big map in one frame.</summary>
/// <param name="Move">The direction to look, X to the right and Y upwards, each from -1 to 1.</param>
/// <param name="Zoom">From -1 for more streets to 1 for more details.</param>
/// <param name="Pointer">The place of the mouse in the window in pixels, or null while another device is used.</param>
/// <param name="Drag">How far the map was dragged since the last frame in pixels.</param>
/// <param name="Wheel">How far the mouse wheel was turned.</param>
/// <param name="SetsTarget">Whether the place under the pointer becomes the target.</param>
/// <param name="ClearsTarget">Whether the target is removed.</param>
internal readonly record struct MapInput(
    Vector2 Move = default,
    float Zoom = 0f,
    Vector2? Pointer = null,
    Vector2 Drag = default,
    float Wheel = 0f,
    bool SetsTarget = false,
    bool ClearsTarget = false);
