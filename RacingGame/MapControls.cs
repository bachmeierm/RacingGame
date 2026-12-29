using System.Numerics;
using Silk.NET.Input;

namespace RacingGame;

using MouseButton = Silk.NET.Input.MouseButton;

/// <summary>Reads the controls of the big map from the first gamepad, the keyboard and the mouse.</summary>
internal sealed class MapControls
{
    // A click may move the mouse by this many pixels before it counts as dragging.
    private const float ClickTolerance = 5f;

    private readonly IKeyboard keyboard;
    private readonly IMouse mouse;
    private ButtonPress openButton;
    private ButtonPress closeButton;
    private ButtonPress targetButton;
    private ButtonPress clearButton;
    private float wheel;
    private Vector2 lastPointer;
    private float draggedDistance;
    private bool isDragging;
    private bool usesMouse;

    public MapControls(IKeyboard keyboard, IMouse mouse)
    {
        this.keyboard = keyboard;
        this.mouse = mouse;
        mouse.Scroll += (_, turned) => wheel += turned.Y;
    }

    /// <summary>True for one update after the button that opens and closes the map was pressed.</summary>
    public bool WantsToggle { get; private set; }

    /// <summary>True for one update after a button that only closes the map was pressed.</summary>
    public bool WantsClosing { get; private set; }

    public MapInput Input { get; private set; }

    /// <summary>Must be called in every frame, also while the map is closed.</summary>
    /// <param name="usesKeyboard">False while the keyboard controls something else.</param>
    /// <param name="canUseMouse">False while the mouse controls something else.</param>
    public void Update(bool usesKeyboard, bool canUseMouse)
    {
        var move = Vector2.Zero;
        var zoom = 0f;
        var (isOpenDown, isCloseDown, isTargetDown, isClearDown) = (false, false, false, false);

        if (Gamepad.TryRead(out var gamepad))
        {
            move = Gamepad.GetLeftStick(gamepad);
            zoom = Gamepad.GetRightTrigger(gamepad) - Gamepad.GetLeftTrigger(gamepad);
            isOpenDown = Gamepad.IsPressed(gamepad, GamepadButton.Back);
            isCloseDown = Gamepad.IsPressed(gamepad, GamepadButton.B);
            isTargetDown = Gamepad.IsPressed(gamepad, GamepadButton.A);
            isClearDown = Gamepad.IsPressed(gamepad, GamepadButton.X);
        }

        if (usesKeyboard)
        {
            move += new Vector2(GetAxis(Key.D, Key.A), GetAxis(Key.W, Key.S));
            zoom += GetAxis(Key.E, Key.Q);
            isOpenDown |= keyboard.IsKeyPressed(Key.M);
            isCloseDown |= keyboard.IsKeyPressed(Key.Escape);
            isTargetDown |= keyboard.IsKeyPressed(Key.Enter);
            isClearDown |= keyboard.IsKeyPressed(Key.X);
        }

        var pointer = mouse.Position;
        var hasMoved = pointer != lastPointer;
        var drag = UpdateDrag(pointer, canUseMouse, out var hasClicked);
        lastPointer = pointer;
        usesMouse = move == Vector2.Zero && (usesMouse || hasMoved || hasClicked || wheel != 0f);

        WantsToggle = openButton.Update(isOpenDown);
        WantsClosing = closeButton.Update(isCloseDown);
        Input = new MapInput(
            Vector2.Clamp(move, -Vector2.One, Vector2.One),
            Math.Clamp(zoom, -1f, 1f),
            usesMouse ? pointer : null,
            drag,
            canUseMouse ? wheel : 0f,
            targetButton.Update(isTargetDown) || hasClicked,
            clearButton.Update(isClearDown || (canUseMouse && mouse.IsButtonPressed(MouseButton.Right))));
        wheel = 0f;
    }

    private Vector2 UpdateDrag(Vector2 pointer, bool canUseMouse, out bool hasClicked)
    {
        var isDown = mouse.IsButtonPressed(MouseButton.Left);
        var drag = Vector2.Zero;
        hasClicked = false;

        if (isDragging && isDown)
        {
            drag = pointer - lastPointer;
            draggedDistance += drag.Length();
        }
        else if (isDragging)
        {
            hasClicked = draggedDistance <= ClickTolerance;
        }
        else
        {
            draggedDistance = 0f;
        }

        isDragging = isDown && (isDragging || canUseMouse);

        return drag;
    }

    private float GetAxis(Key positive, Key negative) =>
        (keyboard.IsKeyPressed(positive) ? 1f : 0f) - (keyboard.IsKeyPressed(negative) ? 1f : 0f);
}
