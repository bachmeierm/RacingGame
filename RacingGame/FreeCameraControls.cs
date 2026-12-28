using System.Numerics;
using Silk.NET.Input;

namespace RacingGame;

/// <summary>
/// Reads the free camera from keyboard and mouse: W, A, S, D, Q and E move, Shift is faster, the right mouse button
/// looks around.
/// </summary>
internal sealed class FreeCameraControls(IKeyboard keyboard, IMouse mouse)
{
    private const float RadiansPerPixel = 0.0025f;

    private Vector2 lastMousePosition;
    private bool isLooking;

    /// <param name="canMove">False while the keyboard types into a field.</param>
    public FreeCameraInput Read(bool canMove)
    {
        // Shortcuts like Ctrl+S must not move the camera.
        var hasControl = keyboard.IsKeyPressed(Key.ControlLeft) || keyboard.IsKeyPressed(Key.ControlRight);
        var movement = hasControl || !canMove
            ? Vector3.Zero
            : new Vector3(
                ReadAxis(negative: Key.A, positive: Key.D),
                ReadAxis(negative: Key.Q, positive: Key.E),
                ReadAxis(negative: Key.W, positive: Key.S));

        // Diagonal movement must not be faster.
        if (movement != Vector3.Zero)
        {
            movement = Vector3.Normalize(movement);
        }

        return new FreeCameraInput(movement, ReadTurn(), keyboard.IsKeyPressed(Key.ShiftLeft));
    }

    private float ReadAxis(Key negative, Key positive) =>
        (keyboard.IsKeyPressed(positive) ? 1f : 0f) - (keyboard.IsKeyPressed(negative) ? 1f : 0f);

    private Vector2 ReadTurn()
    {
        var shouldLook = mouse.IsButtonPressed(MouseButton.Right);

        if (shouldLook != isLooking)
        {
            isLooking = shouldLook;

            // Hides the cursor and lets it move beyond the edges of the screen.
            mouse.Cursor.CursorMode = shouldLook ? CursorMode.Disabled : CursorMode.Normal;
            lastMousePosition = mouse.Position;
        }

        if (!isLooking)
        {
            return Vector2.Zero;
        }

        var position = mouse.Position;
        var movement = position - lastMousePosition;
        lastMousePosition = position;

        // Moving the mouse right or down turns right or down, both of which are negative angles.
        return -movement * RadiansPerPixel;
    }
}
