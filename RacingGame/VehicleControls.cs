using System.Numerics;
using Silk.NET.GLFW;
using Silk.NET.Input;

namespace RacingGame;

using VehicleInput = Simulation.Vehicles.VehicleInput;

/// <summary>
/// Reads the controls of the player from the first gamepad and the keyboard. Asks GLFW directly for the gamepad, which
/// does not allocate and notices a gamepad that is connected later.
/// </summary>
internal sealed class VehicleControls(IKeyboard keyboard)
{
    private const int MaxGamepads = 16;
    private const float StickDeadZone = 0.12f;

    private readonly Glfw glfw = GlfwProvider.GLFW.Value;
    private ButtonPress recoverButton;
    private ButtonPress startButton;

    public VehicleInput Input { get; private set; }

    /// <summary>Looks around, X to the right and Y upwards, each from -1 to 1.</summary>
    public Vector2 Look { get; private set; }

    /// <summary>True for one update after the button to recover the vehicle was pressed.</summary>
    public bool WantsRecovery { get; private set; }

    /// <summary>True for one update after the button to start or continue a race was pressed.</summary>
    public bool WantsRace { get; private set; }

    /// <param name="usesKeyboard">False while the keyboard controls something else.</param>
    public void Update(bool usesKeyboard)
    {
        var input = default(VehicleInput);
        var look = Vector2.Zero;
        var isRecoverDown = false;
        var isStartDown = false;

        if (TryGetGamepad(out var gamepad))
        {
            input = ReadGamepad(gamepad);
            look = ReadLook(gamepad);
            isRecoverDown = IsPressed(gamepad, GamepadButton.Y);
            isStartDown = IsPressed(gamepad, GamepadButton.Start);
        }

        if (usesKeyboard)
        {
            input = AddKeyboard(input);
            isRecoverDown |= keyboard.IsKeyPressed(Key.R);
            isStartDown |= keyboard.IsKeyPressed(Key.Enter);
        }

        Input = input;
        Look = look;
        WantsRecovery = recoverButton.Update(isRecoverDown);
        WantsRace = startButton.Update(isStartDown);
    }

    internal static unsafe VehicleInput ReadGamepad(in GamepadState state) => new(
        ConvertTrigger(state.Axes[(int)GamepadAxis.RightTrigger]),
        ConvertTrigger(state.Axes[(int)GamepadAxis.LeftTrigger]),
        ConvertStick(state.Axes[(int)GamepadAxis.LeftX]),
        Handbrake: IsPressed(state, GamepadButton.A),
        Boost: IsPressed(state, GamepadButton.B));

    /// <summary>GLFW reports a stick that is pushed up as negative.</summary>
    internal static unsafe Vector2 ReadLook(in GamepadState state) => new(
        ConvertStick(state.Axes[(int)GamepadAxis.RightX]),
        -ConvertStick(state.Axes[(int)GamepadAxis.RightY]));

    /// <summary>Triggers report -1 when released and 1 when pressed.</summary>
    private static float ConvertTrigger(float value) => Math.Clamp((value + 1f) / 2f, 0f, 1f);

    /// <summary>Ignores small movements around the center and still uses the full range.</summary>
    private static float ConvertStick(float value)
    {
        var amount = Math.Clamp((MathF.Abs(value) - StickDeadZone) / (1f - StickDeadZone), 0f, 1f);
        return MathF.CopySign(amount, value);
    }

    private static unsafe bool IsPressed(in GamepadState state, GamepadButton button) =>
        state.Buttons[(int)button] != 0;

    private bool TryGetGamepad(out GamepadState state)
    {
        for (var i = 0; i < MaxGamepads; i++)
        {
            if (glfw.GetGamepadState(i, out state))
            {
                return true;
            }
        }

        state = default;
        return false;
    }

    private VehicleInput AddKeyboard(in VehicleInput input)
    {
        var steering = (keyboard.IsKeyPressed(Key.D) ? 1f : 0f) - (keyboard.IsKeyPressed(Key.A) ? 1f : 0f);

        return new VehicleInput(
            keyboard.IsKeyPressed(Key.W) ? 1f : input.Throttle,
            keyboard.IsKeyPressed(Key.S) ? 1f : input.Brake,
            steering != 0f ? steering : input.Steering,
            input.Handbrake || keyboard.IsKeyPressed(Key.Space),
            input.Boost || keyboard.IsKeyPressed(Key.ShiftLeft));
    }

    private enum GamepadAxis
    {
        LeftX = 0,
        RightX = 2,
        RightY = 3,
        LeftTrigger = 4,
        RightTrigger = 5
    }

    private enum GamepadButton
    {
        A = 0,
        B = 1,
        Y = 3,
        Start = 7
    }
}
