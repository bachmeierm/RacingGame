using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Streets;

namespace RacingGame;

/// <summary>Creates the visible surface of a street network. It has the same corners as the collision.</summary>
internal static class StreetMeshes
{
    // Moves the markings of an end out of sight, because nobody stops where no other street begins.
    private const float HiddenMarkings = 40f;

    /// <returns>One mesh for each junction and each street that is no country road.</returns>
    public static IEnumerable<StreetMesh> Create(StreetNetwork network)
    {
        for (var i = 0; i < network.Streets.Length; i++)
        {
            if (!network.Streets[i].IsCountryRoad)
            {
                yield return CreateStreet(network, i);
            }
        }

        for (var i = 0; i < network.Junctions.Length; i++)
        {
            if (network.Junctions[i].Corners.Length > 0)
            {
                yield return CreateJunction(network, network.Junctions[i]);
            }
        }
    }

    private static StreetMesh CreateStreet(StreetNetwork network, int index)
    {
        var street = network.Streets[index];
        var sections = street.Sections;
        var builder = new Builder(
            sections[sections.Length / 2].GetPoint(0f),
            StreetLooks.GetAsphalt(network, street),
            StreetLooks.GetArrows(network, index));
        var before = IsCrossing(network, street.Line.Start) ? 0f : HiddenMarkings;
        var after = IsCrossing(network, street.Line.End) ? 0f : HiddenMarkings;
        var length = before + sections[^1].Distance + after;

        for (var i = 0; i < sections.Length - 1; i++)
        {
            var (near, far) = (sections[i], sections[i + 1]);
            builder.AddLanes(near, far, street.Line.Width, before, length);
            builder.AddSidewalk(near.Right, far.Right);
            builder.AddSidewalk(far.Left, near.Left);
        }

        return builder.Build(network.Origin);
    }

    private static bool IsCrossing(StreetNetwork network, int junction) =>
        network.Junctions[junction].Arms.Length > 2;

    private static StreetMesh CreateJunction(StreetNetwork network, StreetJunction junction)
    {
        var builder = new Builder(
            junction.Center, StreetLooks.GetAsphalt(network, junction), StreetArrows.None);

        for (var i = 0; i < junction.Corners.Length; i++)
        {
            var corner = junction.Corners[i];
            var next = junction.Corners[(i + 1) % junction.Corners.Length];

            for (var j = 0; j < corner.Length - 1; j++)
            {
                builder.AddJunction(junction.Center, corner[j].Position, corner[j + 1].Position);
                builder.AddSidewalk(corner[j], corner[j + 1]);
            }

            builder.AddJunction(junction.Center, corner[^1].Position, next[0].Position);
        }

        return builder.Build(network.Origin);
    }

    /// <param name="center">The origin of the mesh relative to the one of the network.</param>
    /// <param name="asphalt">What the lanes consist of.</param>
    /// <param name="arrows">The arrows on the lanes.</param>
    private sealed class Builder(Vector3 center, StreetAsphalt asphalt, StreetArrows arrows)
    {
        private readonly List<StreetVertex> vertices = [];
        private readonly List<ushort> indices = [];

        public StreetMesh Build(WorldPosition origin) => new(origin + center, [.. vertices], [.. indices]);

        /// <param name="near">The start of the part.</param>
        /// <param name="far">Its end.</param>
        /// <param name="width">The width of all lanes.</param>
        /// <param name="offset">Added to the distances along the street.</param>
        /// <param name="length">The length of the street including the offset.</param>
        public void AddLanes(in StreetSection near, in StreetSection far, float width, float offset, float length)
        {
            var first = vertices.Count;

            foreach (var section in (ReadOnlySpan<StreetSection>)[near, far])
            {
                var normal = GetNormal(near.Left.Position, near.Right.Position, far.Left.Position);
                var along = section.Distance + offset;
                Add(section.Left.Position, normal, new StreetPlace(-width / 2f, along, width, length));
                Add(section.Right.Position, normal, new StreetPlace(width / 2f, along, width, length));
            }

            AddIndices(first, [0, 1, 3, 0, 3, 2]);
        }

        public void AddJunction(Vector3 a, Vector3 b, Vector3 c)
        {
            var first = vertices.Count;

            foreach (var corner in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                Add(corner, Vector3.UnitY, default, StreetMaterial.Junction);
            }

            AddIndices(first, [0, 1, 2]);
        }

        /// <summary>Adds curb, sidewalk and foot between two points with the lanes on their left.</summary>
        public void AddSidewalk(in CurbPoint near, in CurbPoint far)
        {
            for (var i = 0; i < CurbPoint.CornerCount - 1; i++)
            {
                var (a, b) = (near.GetCorner(i), near.GetCorner(i + 1));
                var (c, d) = (far.GetCorner(i + 1), far.GetCorner(i));
                var material = i == 0 ? StreetMaterial.Curb : StreetMaterial.Sidewalk;
                var normal = GetNormal(a, b, d);
                var first = vertices.Count;

                foreach (var corner in (ReadOnlySpan<Vector3>)[a, b, c, d])
                {
                    Add(corner, normal, default, material);
                }

                AddIndices(first, [0, 1, 2, 0, 2, 3]);
            }
        }

        private static Vector3 GetNormal(Vector3 origin, Vector3 right, Vector3 forward) =>
            Vector3.Normalize(Vector3.Cross(right - origin, forward - origin));

        private void Add(
            Vector3 position,
            Vector3 normal,
            StreetPlace place,
            StreetMaterial material = StreetMaterial.Lanes) =>
            vertices.Add(new StreetVertex(
                position - center,
                normal,
                place.Across,
                place.Along,
                place.Width,
                place.Length,
                material,
                asphalt,
                arrows));

        private void AddIndices(int first, ReadOnlySpan<int> offsets)
        {
            foreach (var offset in offsets)
            {
                indices.Add(checked((ushort)(first + offset)));
            }
        }
    }

    /// <summary>Where a corner of the lanes is, see <see cref="StreetVertex"/>.</summary>
    private readonly record struct StreetPlace(float Across, float Along, float Width, float Length);
}
