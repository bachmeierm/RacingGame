using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;

namespace RacingGame.Editor;

/// <summary>What the files of a track contain. Never changes, every edit creates a new one.</summary>
/// <param name="Points">The control points of the road.</param>
/// <param name="Terrain">The terrain without the road.</param>
/// <param name="Roadside">What stands beside the road.</param>
/// <param name="Nature">The plants and rocks.</param>
/// <param name="Streets">The streets of the city, if there is one.</param>
internal sealed record TrackData(
    RoadPoint[] Points,
    HeightField Terrain,
    RoadsideObject[] Roadside,
    NatureObject[] Nature,
    StreetPlan? Streets);
