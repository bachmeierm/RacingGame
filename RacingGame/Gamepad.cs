using System.Numerics;
using Silk.NET.GLFW;

namespace RacingGame;

/// <summary>
/// Reads the first gamepad. Asks GLFW directly, which does not allocate and notices a gamepad that is connected later.
/// </summary>
internal static class Gamepad
{
    private const int MaxGamepads = 16;
    private const float StickDeadZone = 0.12f;

    private static readonly Glfw Glfw = GlfwProvider.GLFW.Value;

    /// <returns>False if no gamepad is connected.</returns>
    public static bool TryRead(out GamepadState state)
    {
        for (var i = 0; i < MaxGamepads; i++)
        {
            if (Glfw.GetGamepadState(i, out state))
            {
                return true;
            }
        }

        state = default;
        return false;
    }

    public static unsafe bool IsPressed(in GamepadState state, GamepadButton button) =>
        state.Buttons[(int)button] != 0;

    /// <returns>X to the right and Y upwards, each from -1 to 1.</returns>
    public static unsafe Vector2 GetLeftStick(in GamepadState state) =>
        ConvertStick(state.Axes[(int)GamepadAxis.LeftX], state.Axes[(int)GamepadAxis.LeftY]);

    /// <returns>X to the right and Y upwards, each from -1 to 1.</returns>
    public static unsafe Vector2 GetRightStick(in GamepadState state) =>
        ConvertStick(state.Axes[(int)GamepadAxis.RightX], state.Axes[(int)GamepadAxis.RightY]);

    /// <returns>From 0 to 1.</returns>
    public static unsafe float GetLeftTrigger(in GamepadState state) =>
        ConvertTrigger(state.Axes[(int)GamepadAxis.LeftTrigger]);

    /// <returns>From 0 to 1.</returns>
    public static unsafe float GetRightTrigger(in GamepadState state) =>
        ConvertTrigger(state.Axes[(int)GamepadAxis.RightTrigger]);

    /// <summary>GLFW reports a stick that is pushed up as negative.</summary>
    private static Vector2 ConvertStick(float x, float y) => new(ConvertAxis(x), -ConvertAxis(y));

    /// <summary>Ignores small movements around the center and still uses the full range.</summary>
    private static float ConvertAxis(float value)
    {
        var amount = Math.Clamp((MathF.Abs(value) - StickDeadZone) / (1f - StickDeadZone), 0f, 1f);
        return MathF.CopySign(amount, value);
    }

    /// <summary>Triggers report -1 when released and 1 when pressed.</summary>
    private static float ConvertTrigger(float value) => Math.Clamp((value + 1f) / 2f, 0f, 1f);

    private enum GamepadAxis
    {
        LeftX = 0,
        LeftY = 1,
        RightX = 2,
        RightY = 3,
        LeftTrigger = 4,
        RightTrigger = 5
    }
}
