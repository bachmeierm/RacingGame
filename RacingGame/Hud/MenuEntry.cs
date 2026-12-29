namespace RacingGame.Hud;

/// <summary>A line of a menu.</summary>
/// <param name="Text">What it does.</param>
/// <param name="Value">What is chosen, or null if there is nothing to choose.</param>
/// <param name="Share">Shows a bar that is filled up to this share, or null.</param>
/// <param name="IsEnabled">Whether it can be used now.</param>
internal readonly record struct MenuEntry(
    string Text, string? Value = null, float? Share = null, bool IsEnabled = true)
{
    /// <summary>Whether left and right change it.</summary>
    public bool HasValue => Value != null || Share != null;
}
