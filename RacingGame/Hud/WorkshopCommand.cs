namespace RacingGame.Hud;

/// <summary>What the player wants in the workshop. Turning the pages is up to the menu.</summary>
internal enum WorkshopCommand
{
    None,

    /// <summary>Another variant of a part is visible.</summary>
    ShowVariant,

    /// <summary>Buy the next stage of the selected part.</summary>
    MountPart,

    /// <summary>Buy or mount the visible variant.</summary>
    MountStyle,
    Paint,
    DriveOut
}
