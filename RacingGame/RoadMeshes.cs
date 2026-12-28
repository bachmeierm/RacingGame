using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Roads;

namespace RacingGame;

/// <summary>Creates the visible surface of a road with its markings and barriers.</summary>
internal static class RoadMeshes
{
    // A multiple of the marking pattern. Short enough for 16 bit indices and precise positions.
    private const int SamplesPerMesh = 252;

    private const int DashSamples = 3;
    private const int DashPatternSamples = 9;

    private const int StripCount = 7;
    private const float LineWidth = 0.15f;
    private const float LineEdgeDistance = 0.4f;

    private static readonly Vector3 AsphaltColor = new(0.05f, 0.052f, 0.06f);
    private static readonly Vector3 LineColor = new(0.7f, 0.7f, 0.65f);
    private static readonly Vector3 GuardrailColor = new(0.38f, 0.4f, 0.44f);
    private static readonly Vector3 GuardrailTopColor = new(0.6f, 0.62f, 0.66f);

    public static IEnumerable<SceneMesh> Create(Road road)
    {
        for (var start = 0; start < road.Samples.Length - 1; start += SamplesPerMesh)
        {
            var end = Math.Min(start + SamplesPerMesh, road.Samples.Length - 1);
            yield return new Builder(road.Samples[start].Center).Create(road.Samples, start, end);
        }
    }

    private sealed class Builder(WorldPosition origin)
    {
        private readonly List<MeshVertex> vertices = [];
        private readonly List<ushort> indices = [];

        public SceneMesh Create(ReadOnlySpan<RoadSample> samples, int start, int end)
        {
            for (var i = start; i < end; i++)
            {
                AddSurface(samples[i], samples[i + 1], hasDash: i % DashPatternSamples < DashSamples);
            }

            foreach (var body in RoadProfile.GetBodies(samples))
            {
                for (var i = Math.Max(start, body.First); i < Math.Min(end, body.Last); i++)
                {
                    AddBody(samples, body, i);
                }
            }

            return new SceneMesh(origin, [.. vertices], [.. indices], HasGrid: false);
        }

        /// <summary>Adds the part of a body between a sample and the next one.</summary>
        private void AddBody(ReadOnlySpan<RoadSample> samples, in RoadBody body, int index)
        {
            Span<Vector3> near = stackalloc Vector3[RoadProfile.MaxCornerCount];
            Span<Vector3> far = stackalloc Vector3[RoadProfile.MaxCornerCount];
            var count = RoadProfile.GetCorners(body, samples, index, origin, near);
            RoadProfile.GetCorners(body, samples, index + 1, origin, far);

            // The surface of the slab has markings and is added separately.
            for (var corner = body.Shape == RoadShape.Slab ? 1 : 0; corner < count; corner++)
            {
                var next = (corner + 1) % count;
                AddQuad(near[corner], near[next], far[next], far[corner], GetColor(body.Shape, isTop: corner == 0));
            }

            for (var corner = 0; corner < count - 2; corner++)
            {
                if (index == body.First)
                {
                    AddTriangle(near[count - 1], near[corner + 1], near[corner], GetColor(body.Shape, isTop: false));
                }

                if (index == body.Last - 1)
                {
                    AddTriangle(far[count - 1], far[corner], far[corner + 1], GetColor(body.Shape, isTop: false));
                }
            }
        }

        private static Vector3 GetColor(RoadShape shape, bool isTop) => shape switch
        {
            RoadShape.Slab => AsphaltColor,
            RoadShape.Guardrail => isTop ? GuardrailTopColor : GuardrailColor,
            _ => TerrainMeshes.RockColor
        };

        /// <summary>Divides the surface into strips, so that the markings need no texture.</summary>
        private void AddSurface(in RoadSample near, in RoadSample far, bool hasDash)
        {
            Span<Vector3> nearEdges = stackalloc Vector3[StripCount + 1];
            Span<Vector3> farEdges = stackalloc Vector3[StripCount + 1];
            GetStripEdges(near, nearEdges);
            GetStripEdges(far, farEdges);

            for (var i = 0; i < StripCount; i++)
            {
                var isLine = i is 1 or 5 || (i == 3 && hasDash);

                AddQuad(
                    nearEdges[i], nearEdges[i + 1], farEdges[i + 1], farEdges[i], isLine ? LineColor : AsphaltColor);
            }
        }

        /// <summary>Gets the edges of the strips from left to right.</summary>
        private void GetStripEdges(in RoadSample sample, Span<Vector3> edges)
        {
            var slab = RoadProfile.GetSurfaceHalfWidth(sample);
            var lineOutside = sample.Width / 2f - LineEdgeDistance;
            var lineInside = lineOutside - LineWidth;
            ReadOnlySpan<float> positions =
            [
                -slab, -lineOutside, -lineInside, -LineWidth / 2f, LineWidth / 2f, lineInside, lineOutside, slab
            ];

            for (var i = 0; i < edges.Length; i++)
            {
                edges[i] = sample.Center - origin + sample.Right * positions[i];
            }
        }

        /// <summary>Adds a flat surface with counterclockwise corners.</summary>
        private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 color)
        {
            var normal = Vector3.Normalize(Vector3.Cross(c - a, d - b));
            var first = checked((ushort)(vertices.Count + 3)) - 3;

            foreach (var corner in (ReadOnlySpan<Vector3>)[a, b, c, d])
            {
                vertices.Add(new MeshVertex(corner, normal, color));
            }

            foreach (var corner in (ReadOnlySpan<int>)[0, 1, 2, 0, 2, 3])
            {
                indices.Add((ushort)(first + corner));
            }
        }

        private void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 color)
        {
            var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));

            foreach (var corner in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                indices.Add(checked((ushort)vertices.Count));
                vertices.Add(new MeshVertex(corner, normal, color));
            }
        }
    }
}
