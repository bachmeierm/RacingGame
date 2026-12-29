namespace RacingGame.Editor;

internal enum StreetPart
{
    None,
    Junction,
    Street,

    /// <summary>A point between both ends of a street.</summary>
    Bend,
    Block
}

/// <summary>What is selected in the city.</summary>
/// <param name="Part">What the numbers mean.</param>
/// <param name="Index">The index of the junction, the street or the block.</param>
/// <param name="Bend">The index of the bend in its street.</param>
internal readonly record struct StreetSelection(StreetPart Part, int Index, int Bend = 0);
