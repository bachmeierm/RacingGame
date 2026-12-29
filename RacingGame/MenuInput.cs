using System.Numerics;

namespace RacingGame;

/// <summary>What the player does in a menu in one frame.</summary>
/// <param name="Vertical">-1 for the entry above, 1 for the one below.</param>
/// <param name="Horizontal">-1 for less, 1 for more.</param>
/// <param name="Confirms">Whether the selected entry is used.</param>
/// <param name="GoesBack">Whether the page is left.</param>
/// <param name="Pointer">The place of the mouse in pixels, or null if it was not moved.</param>
/// <param name="Clicks">Whether the mouse was clicked.</param>
internal readonly record struct MenuInput(
    int Vertical = 0,
    int Horizontal = 0,
    bool Confirms = false,
    bool GoesBack = false,
    Vector2? Pointer = null,
    bool Clicks = false);
