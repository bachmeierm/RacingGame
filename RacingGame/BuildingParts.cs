using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Buildings;

namespace RacingGame;

/// <summary>Creates what sticks out of the walls of buildings. All of it is above the cars.</summary>
internal static class BuildingParts
{
    public const float CanopyHeight = 3.75f;

    private const float AwningHeight = 2.75f;

    private static readonly Vector3[] AwningColors =
        [new(0.35f, 0.03f, 0.03f), new(0.03f, 0.16f, 0.1f), new(0.05f, 0.08f, 0.25f), new(0.4f, 0.28f, 0.05f)];

    /// <summary>A roof above the sidewalk in front of the entrance.</summary>
    public static void AddCanopy(BuildingMeshBuilder builder, in Building building, float halfWidth, Vector3 color)
    {
        const float depth = 1.5f;

        builder.AddBox(
            new Vector3(0f, CanopyHeight, building.HalfDepth + depth / 2f),
            new Vector3(halfWidth, 0.12f, depth / 2f),
            color);

        // Light for those who wait below.
        builder.AddBox(
            new Vector3(0f, CanopyHeight - 0.14f, building.HalfDepth + depth - 0.2f),
            new Vector3(halfWidth - 0.1f, 0.03f, 0.06f),
            new Vector3(1f, 0.8f, 0.55f),
            BuildingSurface.Glow);
    }

    /// <summary>A sloped cloth above the window of a shop.</summary>
    public static void AddAwning(BuildingMeshBuilder builder, in Building building)
    {
        const float depth = 1.3f;
        const float drop = 0.55f;

        var color = AwningColors[building.Seed / 5 % AwningColors.Length];
        var halfWidth = building.HalfWidth - 0.7f;
        var (wall, edge) = (building.HalfDepth + 0.02f, building.HalfDepth + depth);
        Vector3 left = new(-halfWidth, AwningHeight, wall);
        Vector3 right = new(halfWidth, AwningHeight, wall);
        Vector3 leftEdge = new(-halfWidth, AwningHeight - drop, edge);
        Vector3 rightEdge = new(halfWidth, AwningHeight - drop, edge);

        builder.AddFlat(leftEdge, rightEdge, right, left, color);
        builder.AddFlat(rightEdge, leftEdge, left, right, color * 0.5f);
        builder.AddTriangle(left, leftEdge, left - new Vector3(0f, drop, 0f), color);
        builder.AddTriangle(right, right - new Vector3(0f, drop, 0f), rightEdge, color);
    }

    /// <summary>Slanted corners below the ceiling of a passage.</summary>
    public static void AddArch(BuildingMeshBuilder builder, in Building building, Vector3 color)
    {
        const float width = 1.4f;
        const float rise = 1.1f;

        var (depth, top) = (building.HalfDepth, building.Clearance);

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            var outer = side * building.HalfWidth;
            var inner = outer - side * width;
            Vector3 low = new(outer, top - rise, depth);
            Vector3 high = new(inner, top, depth);
            Vector3 corner = new(outer, top, depth);
            var back = new Vector3(0f, 0f, 2f * depth);

            if (side < 0f)
            {
                builder.AddTriangle(low, high, corner, color);
                builder.AddTriangle(low - back, corner - back, high - back, color);
                builder.AddFlat(low - back, high - back, high, low, color);
            }
            else
            {
                builder.AddTriangle(low, corner, high, color);
                builder.AddTriangle(low - back, high - back, corner - back, color);
                builder.AddFlat(low, high, high - back, low - back, color);
            }
        }
    }

    /// <summary>A round column with a wider block at both ends.</summary>
    public static void AddColumn(
        BuildingMeshBuilder builder, Vector3 place, float bottom, float top, float radius, Vector3 color)
    {
        const int sideCount = 8;
        const float capHeight = 0.25f;

        for (var i = 0; i < sideCount; i++)
        {
            var (left, right) = (GetOffset(i), GetOffset(i + 1));
            builder.AddFlat(
                left + Vector3.UnitY * bottom, right + Vector3.UnitY * bottom, right + Vector3.UnitY * top,
                left + Vector3.UnitY * top, color);
        }

        foreach (var height in (ReadOnlySpan<float>)[bottom + capHeight / 2f, top - capHeight / 2f])
        {
            builder.AddBox(
                place with { Y = height }, new Vector3(radius + 0.1f, capHeight / 2f, radius + 0.1f), color);
        }

        Vector3 GetOffset(int index)
        {
            var (sine, cosine) = MathF.SinCos(index * MathF.Tau / sideCount);
            return place + radius * new Vector3(sine, 0f, cosine);
        }
    }
}
