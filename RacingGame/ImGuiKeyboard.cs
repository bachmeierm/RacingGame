using ImGuiNET;
using Silk.NET.Input;

namespace RacingGame;

/// <summary>Forwards the keys that are needed to type a value into a field of Dear ImGui.</summary>
internal static class ImGuiKeyboard
{
    /// <param name="keyboard">The source of the keys.</param>
    /// <param name="isActive">Tells whether ImGui draws. While it does not, it would only collect the keys.</param>
    public static void Connect(IKeyboard keyboard, Func<bool> isActive)
    {
        keyboard.KeyChar += (_, character) =>
        {
            if (isActive())
            {
                ImGui.GetIO().AddInputCharacter(character);
            }
        };

        keyboard.KeyDown += (_, key, _) => AddKey(key, isPressed: true);
        keyboard.KeyUp += (_, key, _) => AddKey(key, isPressed: false);

        void AddKey(Key key, bool isPressed)
        {
            if (isActive())
            {
                ForwardKey(key, isPressed);
            }
        }
    }

    private static void ForwardKey(Key key, bool isPressed)
    {
        var io = ImGui.GetIO();

        if (key is Key.ControlLeft or Key.ControlRight)
        {
            io.AddKeyEvent(ImGuiKey.ModCtrl, isPressed);
            return;
        }

        var converted = key switch
        {
            Key.Enter => ImGuiKey.Enter,
            Key.KeypadEnter => ImGuiKey.KeypadEnter,
            Key.Escape => ImGuiKey.Escape,
            Key.Tab => ImGuiKey.Tab,
            Key.Backspace => ImGuiKey.Backspace,
            Key.Delete => ImGuiKey.Delete,
            Key.Left => ImGuiKey.LeftArrow,
            Key.Right => ImGuiKey.RightArrow,
            Key.Home => ImGuiKey.Home,
            Key.End => ImGuiKey.End,
            _ => ImGuiKey.None
        };

        if (converted != ImGuiKey.None)
        {
            io.AddKeyEvent(converted, isPressed);
        }
    }
}
