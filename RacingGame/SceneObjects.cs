using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>What stands around on a track in addition to the road and the terrain.</summary>
internal sealed record SceneObjects
{
    public static readonly Vector3 PylonHalfSize = new(0.15f, 0.375f, 0.15f);

    /// <summary>Immovable obstacles.</summary>
    public StaticBox[] Boxes { get; init; } = [];

    /// <summary>One color for each of the <see cref="Boxes"/>.</summary>
    public Vector3[] BoxColors { get; init; } = [];

    public Pose[] ParkedCars { get; init; } = [];

    /// <summary>Loose bodies with the size <see cref="PylonHalfSize"/>.</summary>
    public RigidBody[] Pylons { get; init; } = [];

    public TriangleMesh[] Collisions { get; init; } = [];

    /// <summary>What the <see cref="Collisions"/> look like.</summary>
    public SceneMesh[] Meshes { get; init; } = [];
}
