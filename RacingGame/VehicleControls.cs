using System.Numerics;
using Silk.NET.GLFW;
using Silk.NET.Input;

namespace RacingGame;

using VehicleInput = Simulation.Vehicles.VehicleInput;

/// <summary>Reads the controls of the player from the first gamepad and the keyboard.</summary>
internal sealed class VehicleControls(IKeyboard keyboard)
{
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

        if (Gamepad.TryRead(out var gamepad))
        {
            input = ReadGamepad(gamepad);
            look = Gamepad.GetRightStick(gamepad);
            isRecoverDown = Gamepad.IsPressed(gamepad, GamepadButton.Y);
            isStartDown = Gamepad.IsPressed(gamepad, GamepadButton.Start);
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

    internal static VehicleInput ReadGamepad(in GamepadState state) => new(
        Gamepad.GetRightTrigger(state),
        Gamepad.GetLeftTrigger(state),
        Gamepad.GetLeftStick(state).X,
        Handbrake: Gamepad.IsPressed(state, GamepadButton.A),
        Boost: Gamepad.IsPressed(state, GamepadButton.B));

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
}
