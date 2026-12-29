using System.Numerics;
using RacingGame.Simulation.Streets;

namespace RacingGame.Hud;

/// <summary>A part of the quarter with its own character on a map.</summary>
/// <param name="Style">Which part it is.</param>
/// <param name="Name">Its name.</param>
/// <param name="Center">Where the name stands in meters.</param>
/// <param name="Blocks">The outlines of its blocks in meters, clockwise on the picture.</param>
internal sealed record MapZone(BlockStyle Style, string Name, Vector2 Center, Vector2[][] Blocks);
