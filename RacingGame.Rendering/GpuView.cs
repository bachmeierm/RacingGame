namespace RacingGame.Rendering;

/// <summary>A point of view that shaders can read.</summary>
/// <param name="Buffer">The index of the buffer with <see cref="ViewConstants"/>.</param>
/// <param name="Index">The element in the buffer.</param>
/// <param name="Frustum">What is visible.</param>
internal readonly record struct GpuView(uint Buffer, uint Index, Frustum Frustum);
