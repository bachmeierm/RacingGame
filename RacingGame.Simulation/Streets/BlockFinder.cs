using System.Numerics;

namespace RacingGame.Simulation.Streets;

/// <summary>Finds the areas that are enclosed by streets.</summary>
internal static class BlockFinder
{
    /// <returns>All blocks. Of several points in the same one, the first one counts.</returns>
    public static StreetBlock[] Find(StreetNetwork network, ReadOnlySpan<BlockPoint> points)
    {
        var blocks = new List<StreetBlock>();
        var visited = new HashSet<StreetArm>();

        for (var i = 0; i < network.Streets.Length; i++)
        {
            foreach (var arm in (ReadOnlySpan<StreetArm>)[new(i, IsStart: true), new(i, IsStart: false)])
            {
                if (visited.Contains(arm))
                {
                    continue;
                }

                var outline = FollowLeftSide(network, arm, visited);

                // The outer edge of the whole network goes around in the other direction.
                if (GetArea(outline) > 0f)
                {
                    blocks.Add(new StreetBlock(outline));
                }
            }
        }

        for (var i = 0; i < points.Length; i++)
        {
            var offset = new WorldPosition(points[i].X, 0, points[i].Z) - network.Origin;
            var block = blocks.FindIndex(candidate => candidate.Contains(offset.X, offset.Z));

            if (block >= 0 && blocks[block].Point == null)
            {
                blocks[block] = blocks[block] with { Point = i, Style = points[i].Style };
            }
        }

        return [.. blocks];
    }

    /// <summary>Walks around the area on the left of a street until it is back.</summary>
    private static Vector3[] FollowLeftSide(StreetNetwork network, StreetArm first, HashSet<StreetArm> visited)
    {
        var outline = new List<Vector3>();
        var arm = first;

        while (visited.Add(arm))
        {
            var street = network.Streets[arm.Street];
            var sections = street.Sections;

            for (var i = 0; i < sections.Length; i++)
            {
                Add(arm.IsStart ? sections[i].Left : sections[sections.Length - 1 - i].Right);
            }

            var junction = network.Junctions[arm.IsStart ? street.Line.End : street.Line.Start];
            var arrival = Array.IndexOf(junction.Arms, new StreetArm(arm.Street, !arm.IsStart));

            // At a dead end, this is the other side of the same street.
            var next = (arrival + junction.Arms.Length - 1) % junction.Arms.Length;

            if (junction.Corners.Length > 0)
            {
                foreach (var point in junction.Corners[next].Reverse())
                {
                    Add(point);
                }
            }

            arm = junction.Arms[next];
        }

        return [.. outline];

        void Add(in CurbPoint curb)
        {
            var point = curb.GetCorner(CurbPoint.OuterCorner);

            // Streets and corners share their first and last points.
            if (outline.Count == 0 ||
                (Vector3.Distance(outline[^1], point) > 0.01f && Vector3.Distance(outline[0], point) > 0.01f))
            {
                outline.Add(point);
            }
        }
    }

    /// <returns>The area seen from above, positive if the outline is counterclockwise.</returns>
    private static float GetArea(Vector3[] outline)
    {
        var area = 0f;

        for (var i = 0; i < outline.Length; i++)
        {
            var (a, b) = (outline[i], outline[(i + 1) % outline.Length]);
            area += a.Z * b.X - a.X * b.Z;
        }

        return area / 2f;
    }
}
