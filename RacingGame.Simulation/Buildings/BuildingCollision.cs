using System.Numerics;
using System.Runtime.InteropServices;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Buildings;

/// <summary>
/// Creates the solid shape of buildings. Houses that touch each other become one body, because cars that slide along a
/// row would get caught at every seam.
/// </summary>
public static class BuildingCollision
{
    // Closer corners belong to one row.
    private const float MaxSeam = 0.15f;

    // Neighbors around a corner do not belong to one row. This is the cosine of 25 degrees.
    private const float MinRowCosine = 0.9f;

    /// <param name="buildings">The buildings. Neighbors in a row follow each other from left to right.</param>
    /// <returns>All walls and flat roofs, or null without buildings.</returns>
    public static TriangleMesh? Create(ReadOnlySpan<Building> buildings)
    {
        if (buildings.IsEmpty)
        {
            return null;
        }

        var origin = buildings[0].Position;
        var vertices = new List<Vector3>();
        var indices = new List<int>();

        for (var start = 0; start < buildings.Length;)
        {
            var end = start + 1;

            while (end < buildings.Length && AreConnected(buildings[end - 1], buildings[end]))
            {
                end++;
            }

            if (buildings[start].Kind != BuildingKind.Lanterns)
            {
                AddRow(buildings[start..end], origin, vertices, indices);
            }

            start = end;
        }

        return new TriangleMesh(origin, CollectionsMarshal.AsSpan(vertices), CollectionsMarshal.AsSpan(indices));
    }

    private static bool AreConnected(in Building left, in Building right) =>
        left.Clearance == 0f && right.Clearance == 0f &&
        Vector3.Dot(left.Front, right.Front) > MinRowCosine &&
        GetLevelDistance(GetCorner(left, 1f, 1f), GetCorner(right, -1f, 1f)) < MaxSeam;

    private static float GetLevelDistance(WorldPosition first, WorldPosition second) =>
        ((first - second) with { Y = 0f }).Length();

    private static WorldPosition GetCorner(in Building building, float along, float ahead) =>
        building.Position + building.GetOffset(along, ahead);

    /// <summary>Adds a body with the same bottom and top everywhere, so that all of its walls are connected.</summary>
    private static void AddRow(
        ReadOnlySpan<Building> row,
        WorldPosition origin,
        List<Vector3> vertices,
        List<int> indices)
    {
        var (bottom, top) = (float.PositiveInfinity, float.NegativeInfinity);
        var front = new List<Vector3>();
        var back = new List<Vector3>();

        foreach (ref readonly var building in row)
        {
            var floor = (float)(building.Position.Y - origin.Y);
            var lowest = building.Clearance > 0f ? building.Clearance : -building.Foundation;
            bottom = MathF.Min(bottom, floor + lowest);
            top = MathF.Max(top, floor + building.Height);

            foreach (var along in (ReadOnlySpan<float>)[-1f, 1f])
            {
                front.Add(GetCorner(building, along, 1f) - origin);
                back.Add(GetCorner(building, along, -1f) - origin);
            }
        }

        // A single point instead of both corners at a seam.
        for (var i = 1; i < front.Count - 1; i += 2)
        {
            front[i] = front[i + 1] = (front[i] + front[i + 1]) / 2f;

            if (((back[i] - back[i + 1]) with { Y = 0f }).Length() < MaxSeam)
            {
                back[i] = back[i + 1] = (back[i] + back[i + 1]) / 2f;
            }
        }

        for (var i = 0; i < front.Count - 1; i++)
        {
            AddWall(front[i], front[i + 1]);
            AddWall(back[i + 1], back[i]);
            AddTriangle(At(front[i], top), At(front[i + 1], top), At(back[i + 1], top));
            AddTriangle(At(front[i], top), At(back[i + 1], top), At(back[i], top));
        }

        if (row[0].Clearance > 0f)
        {
            // Not connected to others, so this is all of it.
            AddTriangle(At(back[0], bottom), At(back[1], bottom), At(front[1], bottom));
            AddTriangle(At(back[0], bottom), At(front[1], bottom), At(front[0], bottom));
        }

        AddWall(back[0], front[0]);
        AddWall(front[^1], back[^1]);

        static Vector3 At(Vector3 corner, float height) => corner with { Y = height };

        void AddWall(Vector3 left, Vector3 right)
        {
            AddTriangle(At(left, bottom), At(right, bottom), At(right, top));
            AddTriangle(At(left, bottom), At(right, top), At(left, top));
        }

        void AddTriangle(Vector3 a, Vector3 b, Vector3 c)
        {
            // At a seam, there is nothing between both corners.
            if (a == b || b == c || c == a)
            {
                return;
            }

            foreach (var corner in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                indices.Add(vertices.Count);
                vertices.Add(corner);
            }
        }
    }
}
