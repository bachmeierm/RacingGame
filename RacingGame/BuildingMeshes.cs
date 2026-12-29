using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;

namespace RacingGame;

/// <summary>
/// Creates the visible shape of buildings. The walls match the collision, everything that sticks out begins above the
/// cars.
/// </summary>
internal static class BuildingMeshes
{
    private const float HotelFloorHeight = 3.3f;
    private const float HotelGroundFloor = 4.5f;
    private const float BalconyDepth = 1.3f;
    private const float RailingHeight = 1f;

    // Balconies end before the sides of the building.
    private const float BalconyMargin = 0.4f;

    private const float RoofOverhang = 0.45f;
    private const float RoofPitch = 0.5f;
    private const float ParapetHeight = 0.9f;
    private const float ParapetThickness = 0.3f;

    // Small enough for 16 bit indices with the largest building behind it.
    private const int MaxVertexCount = 60_000;

    private static readonly Vector3 RoofColor = new(0.05f, 0.05f, 0.052f);
    private static readonly Vector3 TileColor = new(0.2f, 0.065f, 0.035f);

    private static readonly Vector3[] TowerColors =
        [new(0.09f, 0.09f, 0.1f), new(0.16f, 0.15f, 0.14f), new(0.05f, 0.055f, 0.07f), new(0.12f, 0.09f, 0.075f)];

    private static readonly Vector3[] HouseColors =
    [
        new(0.55f, 0.47f, 0.36f), new(0.6f, 0.55f, 0.47f), new(0.5f, 0.33f, 0.2f), new(0.48f, 0.4f, 0.24f),
        new(0.44f, 0.27f, 0.2f)
    ];

    private static readonly Vector3[] HotelColors =
        [new(0.55f, 0.53f, 0.5f), new(0.48f, 0.4f, 0.36f), new(0.38f, 0.45f, 0.47f)];

    private static readonly Vector3[] HallColors =
        [new(0.16f, 0.19f, 0.22f), new(0.24f, 0.23f, 0.2f), new(0.1f, 0.15f, 0.2f)];

    private static readonly Vector3[] ContainerColors =
    [
        new(0.3f, 0.05f, 0.03f), new(0.03f, 0.1f, 0.25f), new(0.05f, 0.18f, 0.1f), new(0.4f, 0.16f, 0.03f),
        new(0.3f, 0.3f, 0.3f)
    ];

    // Keeps the glyphs in front of the box behind them.
    private const float SignGap = 0.02f;

    private static readonly Vector3 SignColor = new(0.015f, 0.015f, 0.018f);
    private static readonly Vector3 CraneColor = new(0.42f, 0.2f, 0.02f);
    private static readonly Vector3 GardenWallColor = new(0.36f, 0.33f, 0.28f);

    /// <param name="buildings">The buildings of one block.</param>
    public static IEnumerable<BuildingMesh> Create(Building[] buildings)
    {
        Builder? builder = null;

        foreach (var building in buildings)
        {
            builder ??= new Builder(building.Position);
            AddBuilding(builder, building);

            if (builder.VertexCount > MaxVertexCount)
            {
                yield return builder.Build();
                builder = null;
            }
        }

        if (builder != null)
        {
            yield return builder.Build();
        }
    }

    private static void AddBuilding(Builder builder, in Building building)
    {
        builder.Begin(building);

        switch (building.Kind)
        {
            case BuildingKind.Tower:
                AddTower(builder, building);
                break;

            case BuildingKind.TownHouse:
                builder.AddWalls(BuildingSurface.HouseFacade, Pick(HouseColors, building.Seed));
                AddGable(builder, building);
                break;

            case BuildingKind.Hotel:
                AddHotel(builder, building);
                break;

            case BuildingKind.Hall:
                builder.AddWalls(BuildingSurface.HallFacade, Pick(HallColors, building.Seed));
                AddParapet(builder, building, Pick(HallColors, building.Seed));
                break;

            case BuildingKind.Containers:
                var color = Pick(ContainerColors, building.Seed);
                builder.AddWalls(BuildingSurface.Container, color);
                builder.AddRoof(color);
                break;

            case BuildingKind.Villa:
                AddVilla(builder, building);
                break;

            case BuildingKind.GardenWall:
                builder.AddWalls(BuildingSurface.Plain, GardenWallColor);
                builder.AddRoof(GardenWallColor);
                break;

            case BuildingKind.Crane:
                AddCrane(builder, building);
                break;

            default:
                throw new ArgumentException($"{building.Kind} is not a kind of building.");
        }

        AddSigns(builder, building);
    }

    private static void AddSigns(Builder builder, in Building building)
    {
        Span<BuildingSign> signs = stackalloc BuildingSign[BuildingSign.MaxCount];

        foreach (ref readonly var sign in signs[..BuildingSign.Create(building, signs)])
        {
            builder.AddSign(sign);
        }
    }

    private static T Pick<T>(T[] items, uint seed) => items[seed / 7 % (uint)items.Length];

    private static void AddTower(Builder builder, in Building building)
    {
        var color = Pick(TowerColors, building.Seed);
        builder.AddWalls(BuildingSurface.TowerFacade, color);
        AddParapet(builder, building, color);

        // The housing of the elevators.
        var size = new Vector3(building.HalfWidth * 0.35f, 1.8f, building.HalfDepth * 0.35f);
        var side = building.Seed % 3 - 1f;
        builder.AddBox(new Vector3(side * building.HalfWidth * 0.4f, building.Height + size.Y, 0f), size, color * 0.8f);

        // A thin mast on the high ones.
        if (building.Height > 45f)
        {
            builder.AddBox(
                new Vector3(side * building.HalfWidth * 0.4f, building.Height + 9f, 0f),
                new Vector3(0.12f, 6f, 0.12f),
                RoofColor);
        }
    }

    private static void AddHotel(Builder builder, in Building building)
    {
        var color = Pick(HotelColors, building.Seed);
        builder.AddWalls(BuildingSurface.HotelFacade, color);
        AddParapet(builder, building, color);

        var halfWidth = building.HalfWidth - BalconyMargin;
        var front = building.HalfDepth + BalconyDepth / 2f;

        for (var floor = HotelGroundFloor; floor + HotelFloorHeight < building.Height; floor += HotelFloorHeight)
        {
            builder.AddBox(
                new Vector3(0f, floor, front), new Vector3(halfWidth, 0.1f, BalconyDepth / 2f), color * 1.1f);
            builder.AddBox(
                new Vector3(0f, floor + 0.1f + RailingHeight / 2f, building.HalfDepth + BalconyDepth - 0.05f),
                new Vector3(halfWidth, RailingHeight / 2f, 0.05f),
                color * 0.6f);
        }
    }

    private static void AddVilla(Builder builder, in Building building)
    {
        var color = Pick(HouseColors, building.Seed);
        builder.AddWalls(BuildingSurface.VillaFacade, color);

        // Half of them are modern with a flat roof.
        if (building.Seed % 2 == 0)
        {
            builder.AddBox(
                new Vector3(0f, building.Height + 0.15f, 0.4f),
                new Vector3(building.HalfWidth + 0.7f, 0.15f, building.HalfDepth + 0.9f),
                new Vector3(0.5f));
        }
        else
        {
            AddHip(builder, building);
        }
    }

    /// <summary>A tower crane with its arm to the front.</summary>
    private static void AddCrane(Builder builder, in Building building)
    {
        var (width, height) = (building.HalfWidth, building.Height);
        var arm = height * 0.9f;
        builder.AddWalls(BuildingSurface.Lattice, CraneColor);
        builder.AddRoof(CraneColor);
        builder.AddBox(new Vector3(0f, height + 1.2f, arm / 2f), new Vector3(0.5f, 0.5f, arm / 2f), CraneColor);
        builder.AddBox(new Vector3(0f, height + 1.2f, -5f), new Vector3(0.6f, 0.4f, 5f), CraneColor);
        builder.AddBox(new Vector3(0f, height + 0.2f, -8.5f), new Vector3(1.2f, 1.4f, 1.3f), RoofColor);
        builder.AddBox(new Vector3(0f, height + 4f, 0f), new Vector3(0.35f, 4f, 0.35f), CraneColor);
        builder.AddBox(new Vector3(width + 0.9f, height - 0.8f, 0.6f), new Vector3(0.9f, 1.2f, 1.1f), new Vector3(0.3f));

        // The rope with its hook, high above everything.
        var hook = height * (0.45f + building.Seed % 10 * 0.03f);
        builder.AddBox(
            new Vector3(0f, (height + hook) / 2f, arm * 0.7f), new Vector3(0.05f, (height - hook) / 2f, 0.05f), RoofColor);
        builder.AddBox(new Vector3(0f, hook, arm * 0.7f), new Vector3(0.35f, 0.5f, 0.35f), CraneColor);
    }

    private static void AddParapet(Builder builder, in Building building, Vector3 color)
    {
        const float half = ParapetThickness / 2f;
        var height = building.Height + ParapetHeight / 2f;
        builder.AddRoof(RoofColor);

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            builder.AddBox(
                new Vector3(0f, height, side * (building.HalfDepth - half)),
                new Vector3(building.HalfWidth, ParapetHeight / 2f, half),
                color);
            builder.AddBox(
                new Vector3(side * (building.HalfWidth - half), height, 0f),
                new Vector3(half, ParapetHeight / 2f, building.HalfDepth - ParapetThickness),
                color);
        }
    }

    /// <summary>A roof whose ridge runs along the front, so that houses side by side fit together.</summary>
    private static void AddGable(Builder builder, in Building building)
    {
        var (width, depth, height) = (building.HalfWidth, building.HalfDepth, building.Height);
        var ridge = height + depth * RoofPitch;
        var eave = height - RoofOverhang * RoofPitch;
        var reach = depth + RoofOverhang;
        var color = TileColor * (0.75f + building.Seed % 50 / 100f);

        builder.AddQuad(
            new(-width, eave, reach), new(width, eave, reach), new(width, ridge, 0f), new(-width, ridge, 0f), color);
        builder.AddQuad(
            new(width, eave, -reach), new(-width, eave, -reach), new(-width, ridge, 0f), new(width, ridge, 0f), color);

        // The ends between the walls and the roof, and the overhang from below.
        var wall = Pick(HouseColors, building.Seed);
        builder.AddTriangle(new(width, height, depth), new(width, height, -depth), new(width, ridge, 0f), wall);
        builder.AddTriangle(new(-width, height, -depth), new(-width, height, depth), new(-width, ridge, 0f), wall);
        AddEaves(builder, building, sideOverhang: 0f, eave);
    }

    /// <summary>A roof that slopes to all sides.</summary>
    private static void AddHip(Builder builder, in Building building)
    {
        var height = building.Height;
        var (width, depth) = (building.HalfWidth + RoofOverhang, building.HalfDepth + RoofOverhang);
        var rise = MathF.Min(width, depth);
        var ridge = height + rise * RoofPitch;
        var eave = height - 0.05f;

        // The ends of the ridge.
        var (ridgeX, ridgeZ) = (width - rise, depth - rise);
        Vector3 left = new(-ridgeX, ridge, ridgeZ);
        Vector3 right = new(ridgeX, ridge, -ridgeZ);
        var color = TileColor * (0.75f + building.Seed % 50 / 100f);
        Vector3 a = new(-width, eave, depth);
        Vector3 b = new(width, eave, depth);
        Vector3 c = new(width, eave, -depth);
        Vector3 d = new(-width, eave, -depth);

        if (width >= depth)
        {
            builder.AddQuad(a, b, right, left, color);
            builder.AddTriangle(b, c, right, color, BuildingSurface.Tiles);
            builder.AddQuad(c, d, left, right, color);
            builder.AddTriangle(d, a, left, color, BuildingSurface.Tiles);
        }
        else
        {
            builder.AddTriangle(a, b, left, color, BuildingSurface.Tiles);
            builder.AddQuad(b, c, right, left, color);
            builder.AddTriangle(c, d, right, color, BuildingSurface.Tiles);
            builder.AddQuad(d, a, left, right, color);
        }

        AddEaves(builder, building, RoofOverhang, eave);
    }

    /// <summary>Closes the overhang from below.</summary>
    private static void AddEaves(Builder builder, in Building building, float sideOverhang, float height)
    {
        var width = building.HalfWidth + sideOverhang;
        var depth = building.HalfDepth + RoofOverhang;
        builder.AddFlat(
            new(-width, height, -depth), new(width, height, -depth), new(width, height, depth),
            new(-width, height, depth), RoofColor);
    }

    /// <summary>Collects the triangles of a block. Positions are relative to the current building.</summary>
    private sealed class Builder(WorldPosition origin)
    {
        private readonly List<BuildingVertex> vertices = [];
        private readonly List<ushort> indices = [];
        private Building current;

        public int VertexCount => vertices.Count;

        public BuildingMesh Build() => new(origin, [.. vertices], [.. indices]);

        public void Begin(in Building building)
        {
            current = building;
        }

        /// <summary>Adds the four outer walls from the foundation to the roof.</summary>
        public void AddWalls(BuildingSurface surface, Vector3 color)
        {
            var (width, depth) = (current.HalfWidth, current.HalfDepth);
            AddWall(new(-width, 0f, depth), new(width, 0f, depth), surface, color);
            AddWall(new(width, 0f, depth), new(width, 0f, -depth), surface, color);
            AddWall(new(width, 0f, -depth), new(-width, 0f, -depth), surface, color);
            AddWall(new(-width, 0f, -depth), new(-width, 0f, depth), surface, color);
        }

        public void AddRoof(Vector3 color)
        {
            var (width, depth, height) = (current.HalfWidth, current.HalfDepth, current.Height);
            AddFlat(
                new(-width, height, depth), new(width, height, depth), new(width, height, -depth),
                new(-width, height, -depth), color);
        }

        public void AddBox(Vector3 center, Vector3 halfSize, Vector3 color)
        {
            Span<Vector3> corners = stackalloc Vector3[8];

            for (var i = 0; i < corners.Length; i++)
            {
                corners[i] = center + halfSize * new Vector3(
                    (i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
            }

            AddFlat(corners[4], corners[5], corners[7], corners[6], color);
            AddFlat(corners[1], corners[0], corners[2], corners[3], color);
            AddFlat(corners[5], corners[1], corners[3], corners[7], color);
            AddFlat(corners[0], corners[4], corners[6], corners[2], color);
            AddFlat(corners[6], corners[7], corners[3], corners[2], color);
            AddFlat(corners[0], corners[1], corners[5], corners[4], color);
        }

        /// <summary>Adds a dark box with glyphs on both of its large sides.</summary>
        public void AddSign(in BuildingSign sign)
        {
            AddBox(sign.Center, sign.HalfSize, SignColor);

            // The large sides are either those of X or those of Z.
            var isBlade = sign.HalfSize.X < sign.HalfSize.Z;
            var up = new Vector3(0f, sign.HalfSize.Y, 0f);

            foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
            {
                var normal = (isBlade ? Vector3.UnitX : Vector3.UnitZ) * side;
                var right = Vector3.Cross(Vector3.UnitY, normal) * (isBlade ? sign.HalfSize.Z : sign.HalfSize.X);
                var middle = sign.Center + normal * ((isBlade ? sign.HalfSize.X : sign.HalfSize.Z) + SignGap);
                var size = new Vector2(right.Length(), sign.HalfSize.Y) * 2f;
                var first = vertices.Count;

                Add(middle - right - up, normal, sign.Color, Vector2.Zero, size, BuildingSurface.Sign);
                Add(middle + right - up, normal, sign.Color, size with { Y = 0f }, size, BuildingSurface.Sign);
                Add(middle + right + up, normal, sign.Color, size, size, BuildingSurface.Sign);
                Add(middle - right + up, normal, sign.Color, size with { X = 0f }, size, BuildingSurface.Sign);
                AddIndices(first, 4);
            }
        }

        /// <summary>Adds a surface without a pattern.</summary>
        public void AddFlat(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 color) =>
            AddSurface([a, b, c, d], color, BuildingSurface.Plain);

        /// <summary>Adds a part of a tiled roof, whose first edge is the lowest.</summary>
        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 color) =>
            AddSurface([a, b, c, d], color, BuildingSurface.Tiles);

        public void AddTriangle(
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 color,
            BuildingSurface surface = BuildingSurface.Plain) => AddSurface([a, b, c], color, surface);

        private void AddWall(Vector3 left, Vector3 right, BuildingSurface surface, Vector3 color)
        {
            var bottom = new Vector3(0f, -current.Foundation, 0f);
            var top = new Vector3(0f, current.Height, 0f);
            var width = Vector3.Distance(left, right);
            var size = new Vector2(width, current.Height);
            var normal = Vector3.Normalize(Vector3.Cross(right - left, Vector3.UnitY));
            var first = vertices.Count;

            Add(left + bottom, normal, color, new Vector2(0f, bottom.Y), size, surface);
            Add(right + bottom, normal, color, new Vector2(width, bottom.Y), size, surface);
            Add(right + top, normal, color, new Vector2(width, top.Y), size, surface);
            Add(left + top, normal, color, new Vector2(0f, top.Y), size, surface);
            AddIndices(first, 4);
        }

        private void AddSurface(ReadOnlySpan<Vector3> corners, Vector3 color, BuildingSurface surface)
        {
            var normal = Vector3.Normalize(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]));
            var along = Vector3.Normalize(corners[1] - corners[0]);
            var up = Vector3.Cross(normal, along);
            var first = vertices.Count;

            foreach (var corner in corners)
            {
                var offset = corner - corners[0];
                var place = new Vector2(Vector3.Dot(offset, along), Vector3.Dot(offset, up));

                // Dirt begins at the ground, which is far below.
                Add(
                    corner,
                    normal,
                    color,
                    place + new Vector2(0f, current.Height),
                    new Vector2(0f, current.Height),
                    surface);
            }

            AddIndices(first, corners.Length);
        }

        private void Add(
            Vector3 position,
            Vector3 normal,
            Vector3 color,
            Vector2 place,
            Vector2 size,
            BuildingSurface surface) =>
            vertices.Add(new BuildingVertex(
                current.Position - origin + Rotate(position),
                Rotate(normal),
                color,
                place,
                size,
                surface,
                current.Seed));

        private Vector3 Rotate(Vector3 vector) =>
            current.Side * vector.X + current.Front * vector.Z + new Vector3(0f, vector.Y, 0f);

        /// <summary>Connects the last corners, which lie in a plane.</summary>
        private void AddIndices(int first, int count)
        {
            for (var i = 1; i < count - 1; i++)
            {
                indices.Add(checked((ushort)first));
                indices.Add(checked((ushort)(first + i)));
                indices.Add(checked((ushort)(first + i + 1)));
            }
        }
    }
}
