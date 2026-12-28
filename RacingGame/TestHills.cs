using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>A wavy surface of many triangles to try out how cars drive and scrape over a mesh.</summary>
internal sealed class TestHills
{
    private const int Width = 80;
    private const int Length = 120;

    // The same as the ground.
    private static readonly Vector3 Color = new(0.035f, 0.04f, 0.05f);

    private readonly MeshVertex[] vertices = new MeshVertex[(Width + 1) * (Length + 1)];
    private readonly ushort[] indices = new ushort[Width * Length * 6];

    /// <param name="origin">The center of the surface at ground level. One triangle side is one meter long.</param>
    public TestHills(WorldPosition origin)
    {
        Mesh = new SceneMesh(origin, vertices, indices, HasGrid: true);
        var next = 0;

        for (var row = 0; row <= Length; row++)
        {
            for (var column = 0; column <= Width; column++)
            {
                vertices[GetIndex(column, row)] = CreateVertex(column - Width / 2f, row - Length / 2f);

                if (row == Length || column == Width)
                {
                    continue;
                }

                ReadOnlySpan<ushort> cell =
                [
                    GetIndex(column, row), GetIndex(column, row + 1), GetIndex(column + 1, row + 1),
                    GetIndex(column, row), GetIndex(column + 1, row + 1), GetIndex(column + 1, row)
                ];

                cell.CopyTo(indices.AsSpan(next));
                next += cell.Length;
            }
        }
    }

    public SceneMesh Mesh { get; }

    public TriangleMesh CreateCollision() => new(
        Mesh.Origin,
        [.. vertices.Select(vertex => vertex.Position)],
        [.. indices.Select(index => (int)index)]);

    private static ushort GetIndex(int column, int row) => (ushort)(row * (Width + 1) + column);

    private static MeshVertex CreateVertex(float x, float z)
    {
        const float step = 0.1f;

        var slopeX = (GetHeight(x + step, z) - GetHeight(x - step, z)) / (2f * step);
        var slopeZ = (GetHeight(x, z + step) - GetHeight(x, z - step)) / (2f * step);

        return new MeshVertex(
            new Vector3(x, GetHeight(x, z), z), Vector3.Normalize(new Vector3(-slopeX, 1f, -slopeZ)), Color);
    }

    private static float GetHeight(float x, float z)
    {
        const float rampLength = 15f;

        // The border lies in the ground, otherwise a car that scrapes over the ground gets caught on it.
        const float borderHeight = -0.5f;

        var borderDistance = MathF.Min(Width / 2f - MathF.Abs(x), Length / 2f - MathF.Abs(z));
        var ramp = Math.Clamp(borderDistance / rampLength, 0f, 1f);
        var hills = 1.4f + 0.7f * MathF.Sin(z * 0.22f) + 0.5f * MathF.Sin(x * 0.18f) + 0.08f * MathF.Sin(z * 0.9f);

        return float.Lerp(borderHeight, hills, ramp * ramp * (3f - 2f * ramp));
    }
}
