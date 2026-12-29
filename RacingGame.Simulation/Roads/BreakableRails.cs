namespace RacingGame.Simulation.Roads;

/// <summary>Divides the breakable guardrails of a road.</summary>
public static class BreakableRails
{
    // Pieces are about 4 m long, a little less than a car.
    private const int SamplesPerPiece = 4;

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
                var (pose, halfSize) = GuardrailShape.GetBeam(samples, piece.Body, i);
                result.Add(new RailPart(pose, halfSize, piece.Number, IsPost: false));

                if (GuardrailShape.HasPost(i))
                {
                    (pose, halfSize) = GuardrailShape.GetPost(samples, piece.Body, i);
                    result.Add(new RailPart(pose, halfSize, piece.Number, IsPost: true));
                }
            }
        }

        return [.. result];
    }
}
