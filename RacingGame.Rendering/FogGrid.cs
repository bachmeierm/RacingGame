namespace RacingGame.Rendering;

/// <summary>The number of cells in front of the camera for which the fog is calculated.</summary>
internal readonly record struct FogGrid(uint Width, uint Height, uint Depth);
