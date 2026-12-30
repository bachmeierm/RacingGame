using System.Numerics;
using Silk.NET.Input;

namespace RacingGame;

/// <summary>Reads the controls of all menus from the first gamepad, the keyboard and the mouse.</summary>
internal sealed class MenuControls(IKeyboard keyboard, IMouse mouse)
{
    // A stick counts as pressed from here on.
    private const float StickThreshold = 0.5f;

    private RepeatedPress vertical;
    private RepeatedPress horizontal;
    private ButtonPress confirmButton;
    private ButtonPress backButton;
    private ButtonPress menuButton;
    private ButtonPress escapeKey;
    private ButtonPress mouseButton;
    private Vector2 lastPointer;
    private bool waitsForRelease;

    /// <summary>True for one update after a button that opens the menu was pressed.</summary>
    public bool WantsOpening { get; private set; }

    /// <summary>True for one update after the button that also closes the menu from every page was pressed.</summary>
    public bool WantsToggle { get; private set; }

    public MenuInput Input { get; private set; }

    /// <summary>
    /// Ignores everything until nothing is pressed anymore, because the player was still driving with the same buttons.
    /// </summary>
    public void WaitForRelease() => waitsForRelease = true;

    /// <summary>Must be called in every frame, also while no menu is open.</summary>
    /// <param name="deltaTime">The time since the last frame in seconds.</param>
    /// <param name="usesKeyboard">False while the keyboard controls something else.</param>
    /// <param name="canUseMouse">False while the mouse controls something else.</param>
    public void Update(float deltaTime, bool usesKeyboard, bool canUseMouse)
    {
        var direction = Vector2.Zero;
        var (isConfirmDown, isBackDown, isMenuDown, isEscapeDown) = (false, false, false, false);

        if (Gamepad.TryRead(out var gamepad))
        {
            var stick = Gamepad.GetLeftStick(gamepad);
            direction = new Vector2(
                GetStep(stick.X) + GetStep(
                    Gamepad.IsPressed(gamepad, GamepadButton.Right), Gamepad.IsPressed(gamepad, GamepadButton.Left)),
                -GetStep(stick.Y) + GetStep(
                    Gamepad.IsPressed(gamepad, GamepadButton.Down), Gamepad.IsPressed(gamepad, GamepadButton.Up)));
            isConfirmDown = Gamepad.IsPressed(gamepad, GamepadButton.A);
            isBackDown = Gamepad.IsPressed(gamepad, GamepadButton.B);
            isMenuDown = Gamepad.IsPressed(gamepad, GamepadButton.Start);
        }

        if (usesKeyboard)
        {
            direction += new Vector2(
                GetStep(IsDown(Key.Right, Key.D), IsDown(Key.Left, Key.A)),
                GetStep(IsDown(Key.Down, Key.S), IsDown(Key.Up, Key.W)));
            isConfirmDown |= IsDown(Key.Enter, Key.Space);
            isEscapeDown = keyboard.IsKeyPressed(Key.Escape);
        }

        var pointer = mouse.Position;
        var hasMoved = canUseMouse && pointer != lastPointer;
        lastPointer = pointer;
        var clicks = mouseButton.Update(canUseMouse && mouse.IsButtonPressed(MouseButton.Left));

        var hasPressedEscape = escapeKey.Update(isEscapeDown);
        WantsToggle = menuButton.Update(isMenuDown);
        WantsOpening = WantsToggle || hasPressedEscape;
        Input = new MenuInput(
            vertical.Update(Math.Sign(direction.Y), deltaTime),
            horizontal.Update(Math.Sign(direction.X), deltaTime),
            confirmButton.Update(isConfirmDown),
            backButton.Update(isBackDown) || hasPressedEscape,
            hasMoved || clicks ? pointer : null,
            clicks);

        waitsForRelease &= direction != Vector2.Zero || isConfirmDown || isBackDown;

        if (waitsForRelease)
        {
            Input = default;
        }
    }

    private static int GetStep(float axis) => MathF.Abs(axis) > StickThreshold ? Math.Sign(axis) : 0;

    private static int GetStep(bool isPositive, bool isNegative) => (isPositive ? 1 : 0) - (isNegative ? 1 : 0);

    private bool IsDown(Key key, Key alternative) =>
        keyboard.IsKeyPressed(key) || keyboard.IsKeyPressed(alternative);
}
