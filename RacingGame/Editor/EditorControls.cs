using System.Numerics;
using RacingGame.Simulation.Physics;
using Silk.NET.GLFW;
using Silk.NET.Input;
using MouseButton = Silk.NET.Input.MouseButton;

namespace RacingGame.Editor;

/// <summary>Reads the mouse for the editor and runs its shortcuts.</summary>
internal sealed class EditorControls(IKeyboard keyboard, IMouse mouse, TrackEditor editor)
{
    /// <param name="camera">The position and orientation of the camera.</param>
    /// <param name="fieldOfView">The vertical angle of view in radians.</param>
    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="isOverWindow">True while the mouse belongs to a window of the user interface.</param>
    public EditorInput Read(in Pose camera, float fieldOfView, Vector2 windowSize, bool isOverWindow) => new(
        camera,
        MouseRay.Create(camera, fieldOfView, mouse.Position, windowSize),
        mouse.Position,
        mouse.IsButtonPressed(MouseButton.Left) && !isOverWindow,
        keyboard.IsKeyPressed(Key.ShiftLeft) || keyboard.IsKeyPressed(Key.ShiftRight),
        isOverWindow);

    public void OnKeyDown(Key key, int scancode)
    {
        var hasControl = keyboard.IsKeyPressed(Key.ControlLeft) || keyboard.IsKeyPressed(Key.ControlRight);

        if (hasControl)
        {
            switch (GetLetter(key, scancode))
            {
                case "s":
                    editor.Save();
                    break;

                case "z":
                    editor.Undo();
                    break;

                case "y":
                    editor.Redo();
                    break;
            }
        }
        else if (editor.Mode == EditorMode.Road)
        {
            switch (key)
            {
                case Key.Insert:
                    editor.Insert();
                    break;

                case Key.Delete:
                    editor.RemoveSelection();
                    break;
            }
        }
    }

    /// <summary>
    /// Gets what is printed on the key. <see cref="Key"/> names the place on a US keyboard, where Y and Z are swapped
    /// compared to a German one.
    /// </summary>
    private static string GetLetter(Key key, int scancode) =>
        GlfwProvider.GLFW.Value.GetKeyName((int)key, scancode) ?? "";
}
