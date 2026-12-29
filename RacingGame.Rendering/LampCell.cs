namespace RacingGame.Rendering;

/// <summary>The lamps that reach a cell of the <see cref="LampGrid"/>.</summary>
/// <param name="First">The first element in the list of indices.</param>
/// <param name="Count">The number of lamps.</param>
/// <remarks>Must match Lamps.hlsli.</remarks>
internal readonly record struct LampCell(uint First, uint Count);
