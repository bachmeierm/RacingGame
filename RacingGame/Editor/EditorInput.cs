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
    System.Numerics.Vector2 MousePosition,
    bool IsPressed,
    bool IsShiftPressed,
    bool IsOverWindow);
