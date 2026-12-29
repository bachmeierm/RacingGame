namespace RacingGame.Rendering;

/// <summary>What wet streets reflect.</summary>
/// <param name="Sharp">For puddles.</param>
/// <param name="Blurred">For damp asphalt.</param>
internal readonly record struct MirrorTextures(GraphTexture Sharp, GraphTexture Blurred);
