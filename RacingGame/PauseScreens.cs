using System.Numerics;
using RacingGame.Hud;

namespace RacingGame;

/// <summary>
/// Opens and closes the big map and the pause menu. The game stands still while one of them is visible.
/// </summary>
internal sealed class PauseScreens(UserInterface userInterface, MapControls mapControls, MenuControls menuControls)
{
    private MapScreen? map;
    private PauseMenu? menu;

    public bool IsOpen => map != null || menu != null;

    /// <summary>Must be called in every frame, except in the editor.</summary>
    /// <param name="scene">What the screens show.</param>
    /// <param name="options">Receives what the player changes in the menu.</param>
    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="deltaTime">The time since the last frame in seconds.</param>
    /// <param name="usesKeyboard">False while the keyboard controls something else.</param>
    /// <returns>What is left to do for the game. The screens are closed already.</returns>
    public PauseCommand Update(
        GameScene scene, ref PlayerOptions options, Vector2 windowSize, float deltaTime, bool usesKeyboard)
    {
        var canUseMouse = !userInterface.UsesMouse;
        mapControls.Update(usesKeyboard, canUseMouse);
        menuControls.Update(deltaTime, usesKeyboard, canUseMouse);

        if (map != null)
        {
            UpdateMap(map, scene, windowSize, deltaTime);
            return PauseCommand.None;
        }

        if (menu != null)
        {
            return UpdateMenu(menu, scene, ref options, windowSize);
        }

        if (mapControls.WantsToggle)
        {
            OpenMap(scene);
        }
        else if (menuControls.WantsOpening)
        {
            menu = userInterface.OpenMenu();
        }

        return PauseCommand.None;
    }

    public void Close()
    {
        map = null;
        menu = null;
        userInterface.CloseScreens();
    }

    private void OpenMap(GameScene scene) => map = userInterface.OpenMap(scene.Player.Body.Pose.Position);

    private PauseCommand UpdateMenu(PauseMenu open, GameScene scene, ref PlayerOptions options, Vector2 windowSize)
    {
        var command = menuControls.WantsToggle
            ? PauseCommand.Resume
            : open.Update(menuControls.Input, scene, ref options, windowSize);

        if (command == PauseCommand.None)
        {
            return command;
        }

        Close();

        if (command == PauseCommand.OpenMap)
        {
            OpenMap(scene);
        }

        return command;
    }

    private void UpdateMap(MapScreen open, GameScene scene, Vector2 windowSize, float deltaTime)
    {
        var input = mapControls.Input;
        open.Update(input, windowSize, deltaTime);

        if (input.SetsTarget)
        {
            scene.SetTarget(open.GetCursorPlace());
        }
        else if (input.ClearsTarget)
        {
            scene.SetTarget(null);
        }

        if (mapControls.WantsToggle || mapControls.WantsClosing)
        {
            Close();
        }
    }
}
