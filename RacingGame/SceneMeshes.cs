using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;

namespace RacingGame;

/// <summary>The meshes that the renderer currently shows. Road and terrain can be replaced.</summary>
internal sealed class SceneMeshes(Renderer renderer)
{
    private readonly List<Entry> fixedMeshes = [];
    private readonly List<Entry> roadMeshes = [];
    private readonly List<Entry> terrainTiles = [];

    private HeightField? terrain;
    private MeshInstance[] instances = [];

    /// <summary>Adds a mesh that never changes.</summary>
    public void Add(SceneMesh mesh)
    {
        fixedMeshes.Add(Upload(mesh));
        ResizeInstances();
    }

    public void ShowRoad(Road road)
    {
        foreach (var entry in roadMeshes)
        {
            renderer.RemoveMesh(entry.Mesh);
        }

        roadMeshes.Clear();
        roadMeshes.AddRange(RoadMeshes.Create(road).Select(Upload));
        ResizeInstances();
    }

    /// <summary>Uploads only the tiles that differ from the terrain shown before.</summary>
    /// <param name="changed">Has the same size as the terrain shown before.</param>
    public void ShowTerrain(HeightField changed)
    {
        for (var i = 0; i < TerrainMeshes.GetTileCount(changed); i++)
        {
            if (terrain == null)
            {
                terrainTiles.Add(Upload(TerrainMeshes.CreateTile(changed, i)));
            }
            else if (!TerrainMeshes.IsTileEqual(terrain, changed, i))
            {
                renderer.RemoveMesh(terrainTiles[i].Mesh);
                terrainTiles[i] = Upload(TerrainMeshes.CreateTile(changed, i));
            }
        }

        terrain = changed;
        ResizeInstances();
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <returns>The meshes relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<MeshInstance> CreateInstances(WorldPosition cameraPosition)
    {
        var next = 0;
        AddInstances(fixedMeshes, cameraPosition, ref next);
        AddInstances(roadMeshes, cameraPosition, ref next);
        AddInstances(terrainTiles, cameraPosition, ref next);

        return instances;
    }

    private void AddInstances(List<Entry> entries, WorldPosition cameraPosition, ref int next)
    {
        foreach (var entry in entries)
        {
            instances[next++] = new MeshInstance(entry.Mesh, entry.Origin - cameraPosition);
        }
    }

    private Entry Upload(SceneMesh mesh) =>
        new(renderer.AddMesh(mesh.Vertices, mesh.Indices, mesh.HasGrid), mesh.Origin);

    private void ResizeInstances()
    {
        Array.Resize(ref instances, fixedMeshes.Count + roadMeshes.Count + terrainTiles.Count);
    }

    private readonly record struct Entry(int Mesh, WorldPosition Origin);
}
