using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;

namespace RacingGame;

/// <summary>The meshes that the renderer currently shows. Road, streets, buildings and terrain can be replaced.</summary>
internal sealed class SceneMeshes(Renderer renderer)
{
    private readonly List<Entry> fixedMeshes = [];
    private readonly List<Entry> roadMeshes = [];
    private readonly List<Entry> countryRoadMeshes = [];
    private readonly List<Entry> terrainTiles = [];
    private readonly List<Entry> tunnelCovers = [];
    private readonly List<Entry> streetMeshes = [];
    private readonly List<Entry> laneMeshes = [];
    private readonly List<Entry> buildingMeshes = [];

    private HeightField? terrain;
    private MeshInstance[] instances = [];
    private MeshInstance[] streetInstances = [];
    private MeshInstance[] buildingInstances = [];
    private float[] buildingDistances = [];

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

        foreach (var entry in laneMeshes)
        {
            renderer.RemoveStreetMesh(entry.Mesh);
        }

        laneMeshes.Clear();
        laneMeshes.AddRange(CountryLaneMeshes.Create(road).Select(Upload));
        ResizeStreetInstances();
    }

    public void ShowStreets(StreetNetwork streets)
    {
        foreach (var entry in streetMeshes)
        {
            renderer.RemoveStreetMesh(entry.Mesh);
        }

        streetMeshes.Clear();
        streetMeshes.AddRange(StreetMeshes.Create(streets).Select(Upload));

        foreach (var entry in countryRoadMeshes)
        {
            renderer.RemoveMesh(entry.Mesh);
        }

        countryRoadMeshes.Clear();

        foreach (var street in streets.Streets)
        {
            if (street.IsCountryRoad)
            {
                countryRoadMeshes.AddRange(RoadMeshes.Create(street.Road).Select(Upload));
                streetMeshes.AddRange(CountryLaneMeshes.Create(street.Road).Select(Upload));
            }
        }

        ResizeInstances();
        ResizeStreetInstances();
    }

    /// <param name="blocks">The buildings of every block.</param>
    public void ShowBuildings(Building[][] blocks)
    {
        foreach (var entry in buildingMeshes)
        {
            renderer.RemoveBuildingMesh(entry.Mesh);
        }

        buildingMeshes.Clear();
        buildingMeshes.AddRange(blocks.SelectMany(BuildingMeshes.Create).Select(
            mesh => new Entry(renderer.AddBuildingMesh(mesh.Vertices, mesh.Indices), mesh.Origin)));
        Array.Resize(ref buildingInstances, buildingMeshes.Count);
        Array.Resize(ref buildingDistances, buildingMeshes.Count);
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

    /// <param name="cover">The hill above all tunnels, or null without one.</param>
    /// <param name="ground">The terrain without roads.</param>
    public void ShowTunnelCover(TunnelCover? cover, HeightField ground)
    {
        foreach (var entry in tunnelCovers)
        {
            renderer.RemoveMesh(entry.Mesh);
        }

        tunnelCovers.Clear();
        tunnelCovers.AddRange(cover == null ? [] : TerrainMeshes.CreateCover(cover, ground).Select(Upload));
        ResizeInstances();
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <returns>The meshes relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<MeshInstance> CreateInstances(WorldPosition cameraPosition)
    {
        var next = 0;
        AddInstances(fixedMeshes, cameraPosition, instances, ref next);
        AddInstances(roadMeshes, cameraPosition, instances, ref next);
        AddInstances(countryRoadMeshes, cameraPosition, instances, ref next);
        AddInstances(terrainTiles, cameraPosition, instances, ref next);
        AddInstances(tunnelCovers, cameraPosition, instances, ref next);

        return instances;
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <returns>The streets relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<MeshInstance> CreateStreetInstances(WorldPosition cameraPosition)
    {
        var next = 0;
        AddInstances(streetMeshes, cameraPosition, streetInstances, ref next);
        AddInstances(laneMeshes, cameraPosition, streetInstances, ref next);

        return streetInstances;
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <returns>
    /// The buildings relative to the camera, the closest first, so that the GPU skips the walls behind them. Only valid
    /// until the next call.
    /// </returns>
    public ReadOnlySpan<MeshInstance> CreateBuildingInstances(WorldPosition cameraPosition)
    {
        var next = 0;
        AddInstances(buildingMeshes, cameraPosition, buildingInstances, ref next);

        for (var i = 0; i < buildingInstances.Length; i++)
        {
            buildingDistances[i] = buildingInstances[i].Position.LengthSquared();
        }

        Array.Sort(buildingDistances, buildingInstances);

        return buildingInstances;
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
        new(renderer.AddMesh(mesh.Vertices, mesh.Indices, mesh.HasGrid, mesh.CoarseIndices), mesh.Origin);

    private Entry Upload(StreetMesh mesh) =>
        new(renderer.AddStreetMesh(mesh.Vertices, mesh.Indices), mesh.Origin);

    private void ResizeStreetInstances()
    {
        Array.Resize(ref streetInstances, streetMeshes.Count + laneMeshes.Count);
    }

    private void ResizeInstances()
    {
        Array.Resize(
            ref instances,
            fixedMeshes.Count + roadMeshes.Count + countryRoadMeshes.Count + terrainTiles.Count + tunnelCovers.Count);
    }

    private readonly record struct Entry(int Mesh, WorldPosition Origin);
}
