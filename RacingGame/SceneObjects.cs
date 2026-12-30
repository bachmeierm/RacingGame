using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;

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

    /// <returns>These objects together with simple blocks on the ground.</returns>
    public SceneObjects With(ReadOnlySpan<TrackBlock> blocks, HeightField terrain)
    {
        var boxes = new StaticBox[blocks.Length];

        for (var i = 0; i < boxes.Length; i++)
        {
            boxes[i] = blocks[i].CreateBox(terrain);
        }

        return this with
        {
            Boxes = [.. Boxes, .. boxes],
            BoxColors = [.. BoxColors, .. Enumerable.Repeat(TrackBlock.Color, boxes.Length)]
        };
    }

    /// <returns>These objects together with the solid parts of bridges and tunnels.</returns>
    public SceneObjects With(RoadStructures structures) => this with
    {
        Boxes = [.. Boxes, .. structures.Pillars],
        BoxColors = [.. BoxColors, .. Enumerable.Repeat(RoadMeshes.ConcreteColor, structures.Pillars.Length)],
        Collisions = structures.TunnelCover == null ? Collisions : [.. Collisions, structures.TunnelCover]
    };
}
