using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;

namespace RacingGame.Editor;

/// <summary>What the files of a track contain. Never changes, every edit creates a new one.</summary>
/// <param name="Points">The control points of the road.</param>
/// <param name="Terrain">The terrain without the road.</param>
/// <param name="Roadside">What stands beside the road.</param>
/// <param name="Nature">The plants and rocks.</param>
internal sealed record TrackData(
    RoadPoint[] Points,
    HeightField Terrain,
    RoadsideObject[] Roadside,
    NatureObject[] Nature);
