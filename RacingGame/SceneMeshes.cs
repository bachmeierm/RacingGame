using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;

namespace RacingGame;

/// <summary>The meshes that the renderer currently shows. Road, streets and terrain can be replaced.</summary>
internal sealed class SceneMeshes(Renderer renderer)
{
    private readonly List<Entry> fixedMeshes = [];
    private readonly List<Entry> roadMeshes = [];
    private readonly List<Entry> terrainTiles = [];
    private readonly List<Entry> streetMeshes = [];

    private HeightField? terrain;
    private MeshInstance[] instances = [];
    private MeshInstance[] streetInstances = [];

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

    public void ShowStreets(StreetNetwork streets)
    {
        foreach (var entry in streetMeshes)
        {
            renderer.RemoveStreetMesh(entry.Mesh);
        }

        streetMeshes.Clear();
        streetMeshes.AddRange(StreetMeshes.Create(streets).Select(
            mesh => new Entry(renderer.AddStreetMesh(mesh.Vertices, mesh.Indices), mesh.Origin)));
        Array.Resize(ref streetInstances, streetMeshes.Count);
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
        AddInstances(fixedMeshes, cameraPosition, instances, ref next);
        AddInstances(roadMeshes, cameraPosition, instances, ref next);
        AddInstances(terrainTiles, cameraPosition, instances, ref next);

        return instances;
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <returns>The streets relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<MeshInstance> CreateStreetInstances(WorldPosition cameraPosition)
    {
        var next = 0;
        AddInstances(streetMeshes, cameraPosition, streetInstances, ref next);

        return streetInstances;
    }

    private static void AddInstances(
        List<Entry> entries,
        WorldPosition cameraPosition,
        MeshInstance[] target,
        ref int next)
    {
        foreach (var entry in entries)
        {
            target[next++] = new MeshInstance(entry.Mesh, entry.Origin - cameraPosition);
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
