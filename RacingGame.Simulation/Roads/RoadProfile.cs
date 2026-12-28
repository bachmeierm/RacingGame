using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roads;

/// <summary>
/// The solid shapes that follow a road: the slab that cars drive on and its guardrails. Collision and rendering use the
/// same corners.
/// </summary>
/// <remarks>
/// All shapes have <see cref="CornerCount"/> corners in the order top left, top right, bottom right, bottom left when
/// looking along the road.
/// </remarks>
public static class RoadProfile
{
    public const int CornerCount = 4;

    public const float GuardrailHeight = 0.9f;
    public const float GuardrailThickness = 0.2f;

    // The slab continues below the guardrails, and their lower edge lies inside of it. Flush edges would catch cars.
    private const float ShoulderWidth = 0.4f;
    private const float SlabThickness = 0.5f;

    // The sides of the slab are slanted, so that cars can get back onto the road from the terrain.
    private const float SideWidth = 1f;

    private const float BuriedHeight = 0.25f;

    /// <returns>The distance from the center line to the edge of the slab.</returns>
    public static float GetSurfaceHalfWidth(in RoadSample sample) => sample.Width / 2f + ShoulderWidth;

    /// <returns>The distance from the center line to the lower edge of the slab.</returns>
    public static float GetBaseHalfWidth(in RoadSample sample) => GetSurfaceHalfWidth(sample) + SideWidth;

    /// <param name="sample">The place along the road.</param>
    /// <param name="origin">The origin of the result.</param>
    /// <param name="corners">Receives the corners.</param>
    public static void GetSlab(in RoadSample sample, WorldPosition origin, Span<Vector3> corners)
    {
        var halfWidth = GetSurfaceHalfWidth(sample);
        GetCorners(sample, origin, -halfWidth, halfWidth, top: 0f, bottom: -SlabThickness, corners);
        corners[2] += sample.Right * SideWidth;
        corners[3] -= sample.Right * SideWidth;
    }

    /// <param name="sample">The place along the road.</param>
    /// <param name="isLeft">Selects the side.</param>
    /// <param name="origin">The origin of the result.</param>
    /// <param name="corners">Receives the corners.</param>
    public static void GetGuardrail(in RoadSample sample, bool isLeft, WorldPosition origin, Span<Vector3> corners)
    {
        var inside = sample.Width / 2f;
        var outside = inside + GuardrailThickness;
        var (left, right) = isLeft ? (-outside, -inside) : (inside, outside);

        GetCorners(sample, origin, left, right, GuardrailHeight, -BuriedHeight, corners);
    }

    /// <returns>True if there is a guardrail between the sample and the next one.</returns>
    public static bool HasGuardrail(in RoadSample sample, bool isLeft) =>
        (isLeft ? sample.LeftGuardrail : sample.RightGuardrail) != Guardrail.None;

    /// <summary>Finds the next part of the road with a guardrail.</summary>
    /// <param name="samples">The road.</param>
    /// <param name="isLeft">Selects the side.</param>
    /// <param name="start">Where to search from. Receives the first sample of the part.</param>
    /// <param name="end">Receives the last sample of the part.</param>
    /// <returns>False if there is no further guardrail.</returns>
    private static bool TryFindGuardrail(ReadOnlySpan<RoadSample> samples, bool isLeft, ref int start, out int end)
    {
        // The last sample has no road behind it.
        var last = samples.Length - 1;

        while (start < last && !HasGuardrail(samples[start], isLeft))
        {
            start++;
        }

        end = start;

        while (end < last && HasGuardrail(samples[end], isLeft))
        {
            end++;
        }

        return end > start;
    }

    /// <summary>Creates one mesh from the slab and all guardrails.</summary>
    public static TriangleMesh CreateCollision(Road road)
    {
        var samples = road.Samples;
        var origin = samples[samples.Length / 2].Center;
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        Span<Vector3> corners = stackalloc Vector3[CornerCount];

        foreach (ref readonly var sample in samples)
        {
            GetSlab(sample, origin, corners);
            vertices.AddRange(corners);
        }

        Connect(first: 0, samples.Length, indices);

        foreach (var isLeft in (ReadOnlySpan<bool>)[true, false])
        {
            for (var start = 0; TryFindGuardrail(samples, isLeft, ref start, out var end); start = end)
            {
                var first = vertices.Count;

                foreach (ref readonly var sample in samples[start..(end + 1)])
                {
                    GetGuardrail(sample, isLeft, origin, corners);
                    vertices.AddRange(corners);
                }

                Connect(first, end - start + 1, indices);
            }
        }

        return new TriangleMesh(origin, vertices.ToArray(), indices.ToArray());
    }

    private static void GetCorners(
        in RoadSample sample,
        WorldPosition origin,
        float left,
        float right,
        float top,
        float bottom,
        Span<Vector3> corners)
    {
        var center = sample.Center - origin;
        var up = sample.Up;

        corners[0] = center + sample.Right * left + up * top;
        corners[1] = center + sample.Right * right + up * top;
        corners[2] = center + sample.Right * right + up * bottom;
        corners[3] = center + sample.Right * left + up * bottom;
    }

    /// <summary>Closes the surface around consecutive cross-sections.</summary>
    private static void Connect(int first, int crossSections, List<int> indices)
    {
        for (var i = first; i < first + (crossSections - 1) * CornerCount; i += CornerCount)
        {
            for (var corner = 0; corner < CornerCount; corner++)
            {
                var a = i + corner;
                var b = i + (corner + 1) % CornerCount;

                indices.AddRange([a, b, b + CornerCount, a, b + CornerCount, a + CornerCount]);
            }
        }

        var last = first + (crossSections - 1) * CornerCount;
        indices.AddRange([first, first + 2, first + 1, first, first + 3, first + 2]);
        indices.AddRange([last, last + 1, last + 2, last, last + 2, last + 3]);
    }
}
