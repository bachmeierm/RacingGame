using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;

namespace RacingGame;

/// <summary>Creates the visible parts of a road without its asphalt: shoulders and barriers.</summary>
internal static class RoadMeshes
{
    // Short enough for 16 bit indices and precise positions.
    private const int SamplesPerMesh = 126;

    // Divides loose ground across the road, so that its brightness can vary.
    private const int LooseColumns = 4;

    private const float MinArea = 1e-5f;

    private static readonly Vector3 AsphaltColor = new(0.05f, 0.052f, 0.06f);
    private static readonly Vector3 GravelColor = new(0.2f, 0.19f, 0.17f);
    private static readonly Vector3 DirtColor = new(0.1f, 0.068f, 0.04f);
    public static readonly Vector3 ConcreteColor = new(0.2f, 0.2f, 0.195f);
    private static readonly Vector3 GuardrailColor = new(0.38f, 0.4f, 0.44f);
    private static readonly Vector3 PostColor = new(0.2f, 0.21f, 0.23f);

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
                AddShoulder(samples, i, isLeft: true);
                AddShoulder(samples, i, isLeft: false);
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

        /// <summary>Adds loose ground between the lanes and the edge of the slab.</summary>
        private void AddShoulder(ReadOnlySpan<RoadSample> samples, int index, bool isLeft)
        {
            ref readonly var near = ref samples[index];
            ref readonly var far = ref samples[index + 1];
            var side = near.GetSide(isLeft);

            if (RoadProfile.HasShoulder(near, far, isLeft) && side.Shoulder != RoadShoulder.Hatched)
            {
                var color = side.Shoulder == RoadShoulder.Gravel ? GravelColor : DirtColor;
                AddLooseGround(near, far, index, isLeft, color);
            }
        }

        private void AddLooseGround(in RoadSample near, in RoadSample far, int index, bool isLeft, Vector3 color)
        {
            for (var i = 0; i < LooseColumns; i++)
            {
                AddStrip(
                    near,
                    far,
                    isLeft,
                    (float)i / LooseColumns,
                    (float)(i + 1) / LooseColumns,
                    [
                        color * GetBrightness(index, i, isLeft),
                        color * GetBrightness(index, i + 1, isLeft),
                        color * GetBrightness(index + 1, i + 1, isLeft),
                        color * GetBrightness(index + 1, i, isLeft)
                    ]);
            }
        }

        /// <returns>A random value that is always the same for the same corner.</returns>
        private static float GetBrightness(int index, int column, bool isLeft)
        {
            var hash = (uint)(index * 374761393 + (isLeft ? column : column + LooseColumns + 1) * 668265263);
            hash = (hash ^ (hash >> 13)) * 1274126177;

            return 0.75f + 0.5f * ((hash ^ (hash >> 16)) & 0xFFFF) / 65535f;
        }

        /// <summary>Adds a part of the shoulder, from 0 at the lanes to 1 at the edge of the slab.</summary>
        private void AddStrip(
            in RoadSample near,
            in RoadSample far,
            bool isLeft,
            float from,
            float to,
            ReadOnlySpan<Vector3> colors)
        {
            var (nearInside, nearOutside) = GetShoulder(near, isLeft);
            var (farInside, farOutside) = GetShoulder(far, isLeft);
            var direction = isLeft ? -1f : 1f;

            AddPolygon(
                [
                    GetPoint(near, direction * float.Lerp(nearInside, nearOutside, from)),
                    GetPoint(near, direction * float.Lerp(nearInside, nearOutside, to)),
                    GetPoint(far, direction * float.Lerp(farInside, farOutside, to)),
                    GetPoint(far, direction * float.Lerp(farInside, farOutside, from))
                ],
                colors,
                isReversed: isLeft);
        }

        /// <returns>The distances of the shoulder from the center line.</returns>
        private static (float Inside, float Outside) GetShoulder(in RoadSample sample, bool isLeft) =>
            (sample.Width / 2f, RoadProfile.GetSurfaceEdge(sample, isLeft));

        /// <param name="sample">The place along the road.</param>
        /// <param name="across">The distance to the right of the center line.</param>
        private Vector3 GetPoint(in RoadSample sample, float across) => sample.Center - origin + sample.Right * across;

        /// <summary>
        /// Adds the part of a body between a sample and the next one. Breakable parts can move and are not included.
        /// </summary>
        private void AddBody(ReadOnlySpan<RoadSample> samples, in RoadBody body, int index)
        {
            if (BreakableRails.IsBreakable(body, samples, index))
            {
                return;
            }

            // The end next to a breakable part becomes visible when that part breaks.
            var isFirst = index == body.First || BreakableRails.IsBreakable(body, samples, index - 1);
            var isLast = index == body.Last - 1 || BreakableRails.IsBreakable(body, samples, index + 1);

            if (body.Shape == RoadShape.Guardrail)
            {
                AddGuardrail(samples, body, index, isFirst, isLast);
                return;
            }

            var color = body.Shape switch
            {
                RoadShape.Slab => AsphaltColor,
                RoadShape.Rock => TerrainMeshes.RockColor,
                _ => ConcreteColor
            };
            Span<Vector3> near = stackalloc Vector3[RoadProfile.MaxCornerCount];
            Span<Vector3> far = stackalloc Vector3[RoadProfile.MaxCornerCount];
            var count = RoadProfile.GetCorners(body, samples, index, origin, near);
            RoadProfile.GetCorners(body, samples, index + 1, origin, far);

            // The surface of the slab has markings and is added separately.
            for (var corner = body.Shape == RoadShape.Slab ? RoadProfile.SurfaceSideCount : 0; corner < count; corner++)
            {
                var next = (corner + 1) % count;
                AddQuad(near[corner], near[next], far[next], far[corner], color);
            }

            for (var corner = 0; corner < count - 2; corner++)
            {
                if (isFirst)
                {
                    AddTriangle(near[count - 1], near[corner + 1], near[corner], color);
                }

                if (isLast)
                {
                    AddTriangle(far[count - 1], far[corner], far[corner + 1], color);
                }
            }
        }

        private void AddGuardrail(
            ReadOnlySpan<RoadSample> samples,
            in RoadBody body,
            int index,
            bool isFirst,
            bool isLast)
        {
            var count = RailBeamShape.Outline.Length;
            Span<Vector3> near = stackalloc Vector3[count];
            Span<Vector3> far = stackalloc Vector3[count];
            GetBeamCorners(samples, body, index, near);
            GetBeamCorners(samples, body, index + 1, far);

            // The outline looks the same from both ends of the beam, but runs in opposite directions.
            for (var i = 0; i < count; i++)
            {
                var next = (i + 1) % count;
                AddPolygon(
                    [near[i], near[next], far[next], far[i]],
                    [GuardrailColor, GuardrailColor, GuardrailColor, GuardrailColor],
                    isReversed: !body.IsLeft);
            }

            for (var i = 0; i < count / 2 - 1; i++)
            {
                if (isFirst)
                {
                    AddBeamEnd(near, i, isReversed: body.IsLeft);
                }

                if (isLast)
                {
                    AddBeamEnd(far, i, isReversed: !body.IsLeft);
                }
            }

            if (GuardrailShape.HasPost(index))
            {
                var (pose, halfSize) = GuardrailShape.GetPost(samples, body, index);
                AddBox(pose, halfSize, PostColor);
            }
        }

        private void GetBeamCorners(
            ReadOnlySpan<RoadSample> samples,
            in RoadBody body,
            int index,
            Span<Vector3> result)
        {
            Span<Vector3> corners = stackalloc Vector3[RoadProfile.MaxCornerCount];
            RoadProfile.GetCorners(body, samples, index, origin, corners);

            var (inside, outside) = body.IsLeft ? (corners[1], corners[0]) : (corners[0], corners[1]);
            var towardsRoad = Vector3.Normalize(inside - outside) * (GuardrailShape.BeamDepth / 2f);
            var up = samples[index].Up * (GuardrailShape.BeamHeight / 2f);
            var center = inside - towardsRoad - up;

            for (var i = 0; i < result.Length; i++)
            {
                var corner = RailBeamShape.Outline[i];
                result[i] = center + towardsRoad * corner.X + up * corner.Y;
            }
        }

        /// <summary>Adds the part of the end between two neighboring corners at the front and the back.</summary>
        private void AddBeamEnd(ReadOnlySpan<Vector3> outline, int corner, bool isReversed) =>
            AddPolygon(
                [outline[corner], outline[corner + 1], outline[^(corner + 2)], outline[^(corner + 1)]],
                [GuardrailColor, GuardrailColor, GuardrailColor, GuardrailColor],
                isReversed);

        private void AddBox(in Pose pose, Vector3 halfSize, Vector3 color)
        {
            var center = pose.Position - origin;
            var x = Vector3.Transform(Vector3.UnitX * halfSize.X, pose.Orientation);
            var y = Vector3.Transform(Vector3.UnitY * halfSize.Y, pose.Orientation);
            var z = Vector3.Transform(Vector3.UnitZ * halfSize.Z, pose.Orientation);

            AddSides(x, y, z);
            AddSides(y, z, x);
            AddSides(z, x, y);

            // Adds the two sides that face the direction of the normal and the opposite one.
            void AddSides(Vector3 normal, Vector3 right, Vector3 up)
            {
                AddQuad(
                    center + normal - right - up,
                    center + normal + right - up,
                    center + normal + right + up,
                    center + normal - right + up,
                    color);
                AddQuad(
                    center - normal - right - up,
                    center - normal - right + up,
                    center - normal + right + up,
                    center - normal + right - up,
                    color);
            }
        }

        /// <summary>Adds a flat surface with counterclockwise corners.</summary>
        private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 color) =>
            AddPolygon([a, b, c, d], [color, color, color, color]);

        private void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 color) =>
            AddPolygon([a, b, c], [color, color, color]);

        /// <summary>Adds a flat and convex surface. Leaves it out if it has no area.</summary>
        /// <param name="corners">The corners, counterclockwise unless they are reversed.</param>
        /// <param name="colors">The colors of the corners.</param>
        /// <param name="isReversed">True if the corners are clockwise.</param>
        private void AddPolygon(
            ReadOnlySpan<Vector3> corners,
            ReadOnlySpan<Vector3> colors,
            bool isReversed = false)
        {
            var normal = Vector3.Zero;

            for (var i = 1; i < corners.Length - 1; i++)
            {
                normal += Vector3.Cross(corners[i] - corners[0], corners[i + 1] - corners[0]);
            }

            if (normal.Length() < MinArea * 2f)
            {
                return;
            }

            normal = Vector3.Normalize(isReversed ? -normal : normal);
            var first = vertices.Count;

            for (var i = 0; i < corners.Length; i++)
            {
                vertices.Add(new MeshVertex(corners[i], normal, colors[i]));
            }

            for (var i = 1; i < corners.Length - 1; i++)
            {
                indices.Add(checked((ushort)first));
                indices.Add(checked((ushort)(first + (isReversed ? i + 1 : i))));
                indices.Add(checked((ushort)(first + (isReversed ? i : i + 1))));
            }
        }
    }
}
