namespace RacingGame.Hud;

/// <summary>A line of a menu.</summary>
/// <param name="Text">What it does.</param>
/// <param name="Value">What is chosen, or null if there is nothing to choose.</param>
/// <param name="Share">Shows a bar that is filled up to this share, or null.</param>
/// <param name="Stage">Shows the stages of a part and how many of them the car has, or null.</param>
/// <param name="UnlockedStage">The stage up to which the part can be bought.</param>
/// <param name="IsEnabled">Whether it can be used now.</param>
internal readonly record struct MenuEntry(
    string Text,
    string? Value = null,
    float? Share = null,
    int? Stage = null,
    int UnlockedStage = 0,
    bool IsEnabled = true)
{
    /// <summary>Whether left and right change it.</summary>
    public bool HasValue => Value != null || Share != null;
}
