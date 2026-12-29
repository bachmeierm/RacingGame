using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame.Editor;

/// <param name="Camera">The position and orientation of the camera.</param>
/// <param name="Ray">What the mouse points at.</param>
/// <param name="MousePosition">The mouse in pixels.</param>
/// <param name="IsPressed">True while the left mouse button is held and does not belong to a window.</param>
/// <param name="IsShiftPressed">Changes heights, selects several points and turns objects.</param>
/// <param name="IsOverWindow">True while the mouse is over a window.</param>
internal readonly record struct EditorInput(
    Pose Camera,
    MouseRay Ray,
    Vector2 MousePosition,
    bool IsPressed,
    bool IsShiftPressed,
    bool IsOverWindow)
{
    /// <param name="start">What the mouse pointed at when the drag began.</param>
    /// <param name="handle">Where the dragged handle was.</param>
    /// <param name="isVertical">Whether only the height changes. Otherwise it never does.</param>
    /// <returns>How far the handle has moved, zero while the mouse points beyond the horizon.</returns>
    public Vector3 GetDragOffset(MouseRay start, WorldPosition handle, bool isVertical)
    {
        // The upright plane that faces the camera.
        var right = Vector3.Transform(Vector3.UnitX, Camera.Orientation);
        var normal = isVertical ? Vector3.Normalize(Vector3.Cross(right, Vector3.UnitY)) : Vector3.UnitY;

        if (!start.TryHitPlane(handle, normal, out var from) || !Ray.TryHitPlane(handle, normal, out var to))
        {
            return Vector3.Zero;
        }

        var offset = to - from;
        return isVertical ? new Vector3(0f, offset.Y, 0f) : offset with { Y = 0f };
    }
}
