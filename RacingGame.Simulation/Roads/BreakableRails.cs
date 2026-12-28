using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roads;

/// <summary>Divides the breakable guardrails of a road.</summary>
public static class BreakableRails
{
    // Pieces are about 4 m long, a little less than a car.
    private const int SamplesPerPiece = 4;

    private const int Rows = 2;

    /// <returns>True if the part of the body between a sample and the next one can break.</returns>
    public static bool IsBreakable(in RoadBody body, ReadOnlySpan<RoadSample> samples, int index)
    {
        if (body.Shape != RoadShape.Guardrail)
        {
            return false;
        }

        // An end inside of a rock face belongs to the guardrail in front of it.
        var own = Math.Clamp(index, body.First + body.FirstOverlap, body.Last - body.LastOverlap - 1);

        return samples[own].GetSide(body.IsLeft).Barrier == RoadBarrier.BreakableGuardrail;
    }

    public static List<RailPiece> GetPieces(ReadOnlySpan<RoadSample> samples)
    {
        var result = new List<RailPiece>();
        var number = 0;

        foreach (var body in RoadProfile.GetBodies(samples))
        {
            var first = body.First;

            while (first < body.Last)
            {
                var last = first;

                while (last < body.Last && IsBreakable(body, samples, last))
                {
                    last++;
                }

                if (last == first)
                {
                    first++;
                    continue;
                }

                var length = last - first;
                var count = Math.Max((length + SamplesPerPiece / 2) / SamplesPerPiece, 1);

                for (var i = 0; i < count; i++)
                {
                    result.Add(new RailPiece(
                        number++, body, first + length * i / count, first + length * (i + 1) / count));
                }

                // Leaves out a number, because the next guardrail does not touch this one.
                number++;
                first = last;
            }
        }

        return result;
    }

    /// <returns>The parts of all pieces, ordered by the number of the piece.</returns>
    public static RailPart[] CreateParts(Road road)
    {
        var samples = road.Samples;
        var result = new List<RailPart>();

        foreach (var piece in GetPieces(samples))
        {
            for (var i = piece.First; i < piece.Last; i++)
            {
                AddParts(samples, piece, i, result);
            }
        }

        return [.. result];
    }

    private static void AddParts(ReadOnlySpan<RoadSample> samples, in RailPiece piece, int index, List<RailPart> result)
    {
        const float height = RoadProfile.GuardrailHeight / Rows;

        var origin = samples[index].Center;
        var near = GetTop(samples, piece.Body, index, origin);
        var far = GetTop(samples, piece.Body, index + 1, origin);
        var forward = Vector3.Normalize(far - near);
        var right = Vector3.Normalize(Vector3.Cross(forward, samples[index].Up + samples[index + 1].Up));
        var up = Vector3.Cross(right, forward);
        var orientation = RoadSample.GetOrientation(forward, right);
        var halfSize = new Vector3(RoadProfile.GuardrailThickness, height, (far - near).Length()) / 2f;

        for (var row = 0; row < Rows; row++)
        {
            var center = (near + far) / 2f - up * (height * (row + 0.5f));
            result.Add(new RailPart(
                new Pose(origin + center, orientation), halfSize, piece.Number, IsUpper: row == 0));
        }
    }

    /// <returns>The middle of the upper side.</returns>
    private static Vector3 GetTop(ReadOnlySpan<RoadSample> samples, in RoadBody body, int index, WorldPosition origin)
    {
        Span<Vector3> corners = stackalloc Vector3[RoadProfile.MaxCornerCount];
        RoadProfile.GetCorners(body, samples, index, origin, corners);

        return (corners[0] + corners[1]) / 2f;
    }
}
