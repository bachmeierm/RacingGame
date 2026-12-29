using System.Numerics;

namespace RacingGame.Simulation.Roads;

/// <summary>The solid triangles of a road.</summary>
/// <param name="Vertices">The corners relative to an origin.</param>
/// <param name="Indices">Three for every triangle.</param>
/// <param name="IsLoose">One value for every triangle.</param>
/// <param name="Pieces">The number of the breakable piece of every triangle.</param>
internal sealed record RoadSurface(Vector3[] Vertices, int[] Indices, bool[] IsLoose, int[] Pieces);
