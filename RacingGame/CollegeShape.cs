using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Buildings;

namespace RacingGame;

/// <summary>Creates the brick buildings of the university.</summary>
internal static class CollegeShape
{
    private const float FloorHeight = 4.2f;
    private const float PorticoDepth = 1.7f;
    private const float MinCornerTaper = 2f;

    private static readonly Vector3 StoneColor = new(0.42f, 0.39f, 0.33f);

    private static readonly Vector3 LampColor = new(0.5f, 0.3f, 0.12f);
    private static readonly Vector3 CopperColor = new(0.05f, 0.11f, 0.09f);

    private static readonly Vector3[] BrickColors =
        [new(0.24f, 0.075f, 0.045f), new(0.3f, 0.12f, 0.06f), new(0.17f, 0.06f, 0.05f), new(0.33f, 0.17f, 0.1f)];

    public static void Add(BuildingMeshBuilder builder, in Building building)
    {
        var color = BuildingLook.Pick(BrickColors, building);
        builder.AddWalls(BuildingSurface.CollegeFacade, color);
        builder.AddRing(StoneColor, building.Height - 0.35f, building.Height, -0.2f, 0.2f);

        if (building.Clearance > 0f)
        {
            BuildingParts.AddArch(builder, building, StoneColor);
        }

        if (building.Taper > 0.5f || BuildingLook.GetNumber(building) % 4 == 0)
        {
            builder.AddParapet(StoneColor, building.Height);

            if (building.Taper > MinCornerTaper)
            {
                AddTurret(builder, building, color);
            }
        }
        else
        {
            BuildingRoofs.AddGable(builder, building, color);
        }

        if (building is { Clearance: 0f, Taper: < MinCornerTaper } && BuildingLook.GetNumber(building) % 3 != 1)
        {
            AddPortico(builder, building);
        }
    }

    /// <summary>Columns in front of the upper floors that carry a gable.</summary>
    private static void AddPortico(BuildingMeshBuilder builder, in Building building)
    {
        const float columnDistance = 2.9f;
        const float columnRadius = 0.38f;
        const float beamHeight = 0.9f;

        var count = Math.Clamp((int)(building.HalfWidth / columnDistance), 2, 6);
        var halfWidth = (count - 1) * columnDistance / 2f + columnRadius + 0.2f;
        var (wall, front) = (building.HalfDepth, building.HalfDepth + PorticoDepth);
        var top = building.Height - beamHeight;
        builder.AddBox(
            new Vector3(0f, FloorHeight, wall + PorticoDepth / 2f),
            new Vector3(halfWidth, 0.2f, PorticoDepth / 2f),
            StoneColor);

        for (var i = 0; i < count; i++)
        {
            var place = new Vector3((i - (count - 1) / 2f) * columnDistance, 0f, front - columnRadius - 0.1f);
            AddColumn(builder, place, FloorHeight + 0.2f, top, columnRadius);
        }

        builder.AddBox(
            new Vector3(0f, building.Height - beamHeight / 2f, wall + PorticoDepth / 2f),
            new Vector3(halfWidth, beamHeight / 2f, PorticoDepth / 2f),
            StoneColor);

        // The gable stands on the beam and reaches back into the roof.
        var ridge = building.Height + halfWidth * 0.38f;
        var back = MathF.Max(wall - 3f, 0f);
        Vector3 left = new(-halfWidth, building.Height, front);
        Vector3 right = new(halfWidth, building.Height, front);
        Vector3 peak = new(0f, ridge, front);
        builder.AddTriangle(left, right, peak, StoneColor * 0.9f);
        builder.AddQuad(
            right, right with { Z = back }, peak with { Z = back }, peak, StoneColor * 0.5f, BuildingSurface.Plain);
        builder.AddQuad(
            left with { Z = back }, left, peak, peak with { Z = back }, StoneColor * 0.5f, BuildingSurface.Plain);
    }

    private static void AddColumn(
        BuildingMeshBuilder builder, Vector3 place, float bottom, float top, float radius)
    {
        const int sideCount = 8;
        const float capHeight = 0.25f;

        for (var i = 0; i < sideCount; i++)
        {
            var (left, right) = (GetOffset(i), GetOffset(i + 1));
            builder.AddFlat(
                left + Vector3.UnitY * bottom, right + Vector3.UnitY * bottom, right + Vector3.UnitY * top,
                left + Vector3.UnitY * top, StoneColor);
        }

        foreach (var height in (ReadOnlySpan<float>)[bottom + capHeight / 2f, top - capHeight / 2f])
        {
            builder.AddBox(
                place with { Y = height }, new Vector3(radius + 0.1f, capHeight / 2f, radius + 0.1f), StoneColor);
        }

        Vector3 GetOffset(int index)
        {
            var (sine, cosine) = MathF.SinCos(index * MathF.Tau / sideCount);
            return place + radius * new Vector3(sine, 0f, cosine);
        }
    }

    /// <summary>A small tower on the roof of a corner building.</summary>
    private static void AddTurret(BuildingMeshBuilder builder, in Building building, Vector3 color)
    {
        const float halfWidth = 2.2f;
        const float height = 4.5f;
        const float spire = 5f;

        var foot = new Vector3(0f, building.Height, building.HalfDepth - halfWidth - 0.4f);
        builder.AddBox(foot + Vector3.UnitY * (height / 2f), new Vector3(halfWidth, height / 2f, halfWidth), color);
        builder.AddBox(
            foot + Vector3.UnitY * height, new Vector3(halfWidth + 0.25f, 0.2f, halfWidth + 0.25f), StoneColor);

        // Warm light behind an opening on every side.
        builder.AddBox(
            foot + Vector3.UnitY * (height * 0.6f),
            new Vector3(halfWidth + 0.03f, 0.9f, 0.6f),
            LampColor,
            BuildingSurface.Paper);
        builder.AddBox(
            foot + Vector3.UnitY * (height * 0.6f),
            new Vector3(0.6f, 0.9f, halfWidth + 0.03f),
            LampColor,
            BuildingSurface.Paper);

        var peak = foot + Vector3.UnitY * (height + spire);
        ReadOnlySpan<Vector2> corners = [new(-1f, 1f), new(1f, 1f), new(1f, -1f), new(-1f, -1f)];

        for (var i = 0; i < corners.Length; i++)
        {
            builder.AddTriangle(
                GetCorner(corners[i]), GetCorner(corners[(i + 1) % corners.Length]), peak, CopperColor);
        }

        Vector3 GetCorner(Vector2 corner) =>
            foot + new Vector3(corner.X * halfWidth, height + 0.2f, corner.Y * halfWidth);
    }
}
