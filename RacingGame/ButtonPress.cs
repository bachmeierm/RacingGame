namespace RacingGame;

/// <summary>Turns a held button into one press.</summary>
internal struct ButtonPress
{
    private bool isHeld;

    /// <returns>True only for the first update in which the button is down.</returns>
    public bool Update(bool isDown)
    {
        var isPress = isDown && !isHeld;
        isHeld = isDown;

        return isPress;
    }
}
