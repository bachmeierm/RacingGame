namespace RacingGame.Simulation.Streets;

/// <summary>The end of a street at a junction.</summary>
/// <param name="Street">The index of the street.</param>
/// <param name="IsStart">Whether the street starts here. Otherwise it ends here.</param>
public readonly record struct StreetArm(int Street, bool IsStart);
