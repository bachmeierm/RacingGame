using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roadside;

/// <summary>Creates the solid poles of the lamps that a car cannot knock over.</summary>
internal static class LampCollision
{
    /// <returns>Up to one mesh, none if nothing is solid.</returns>
    public static List<TriangleMesh> Create(ReadOnlySpan<StandingObject> objects)
    {
        var poles = new MeshCollector();

        foreach (ref readonly var item in objects)
        {
            if (StandingObject.IsSolid(item.Kind))
            {
                var foot = item.Pose.Position + Vector3.UnitY * -item.HalfSize.Y;
                poles.AddPost(foot, item.Pose.Orientation, scale: 1f, item.HalfSize.X);
            }
        }

        var result = new List<TriangleMesh>();
        poles.AddTo(result, isLoose: true, blocksRays: false);

        return result;
    }
}
