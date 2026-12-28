namespace RacingGame.Simulation.Roads;

/// <summary>A piece of a breakable guardrail, which breaks as a whole.</summary>
/// <param name="Number">Identifies the piece. Only pieces that touch each other have consecutive numbers.</param>
/// <param name="Body">The guardrail that the piece belongs to.</param>
/// <param name="First">The index of the first sample.</param>
/// <param name="Last">The index of the last sample.</param>
public readonly record struct RailPiece(int Number, RoadBody Body, int First, int Last);
