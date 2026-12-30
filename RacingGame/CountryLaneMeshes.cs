using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Roads;

namespace RacingGame;

/// <summary>Creates the asphalt of a country road. The shader draws all of its markings.</summary>
internal static class CountryLaneMeshes
{
    // Short enough for 16 bit indices and precise positions.
    private const int SamplesPerMesh = 126;

    // Every few hundred meters, the road was renewed at another time.
    private const float SectionLength = 420f;

    // Nobody may overtake in curves with a smaller radius in meters, and shortly before and behind them.
    private const float MinOvertakingRadius = 130f;
    private const int CurveReach = 30;
    private const int CurveStep = 10;

    // The line only changes after a few dashes, which repeat every 9 m. Shorter parts would look like a mistake.
    private const int LineSamples = 45;

    public static IEnumerable<StreetMesh> Create(Road road)
    {
        for (var start = 0; start < road.Samples.Length - 1; start += SamplesPerMesh)
        {
            yield return Create(road, start, Math.Min(start + SamplesPerMesh, road.Samples.Length - 1));
        }
    }

    /// <returns>Whether the line in the middle has no gaps.</returns>
    public static bool IsOvertakingForbidden(ReadOnlySpan<RoadSample> samples, int index)
    {
        var first = index / LineSamples * LineSamples;

        for (var i = first - CurveReach; i < first + LineSamples + CurveReach; i += CurveStep)
        {
            ref readonly var near = ref samples[Math.Clamp(i, 0, samples.Length - 1)];
            ref readonly var far = ref samples[Math.Clamp(i + CurveStep, 0, samples.Length - 1)];
            var turn = Vector3.Cross(near.Forward, far.Forward).Length();

            if (turn * MinOvertakingRadius > far.Distance - near.Distance)
            {
                return true;
            }
        }

        return false;
    }

    private static StreetMesh Create(Road road, int start, int end)
    {
        var samples = road.Samples;
        var origin = samples[start].Center;
        var vertices = new List<StreetVertex>();
        var indices = new List<ushort>();

        for (var i = start; i < end; i++)
        {
            ref readonly var near = ref samples[i];
            ref readonly var far = ref samples[i + 1];

            AddStrip(
                near,
                far,
                GetLaneEdges(near, near, far),
                GetLaneEdges(far, near, far),
                IsOvertakingForbidden(samples, i) ? StreetMaterial.CountryCurve : StreetMaterial.CountryLanes);

            foreach (var isLeft in (ReadOnlySpan<bool>)[true, false])
            {
                if (RoadProfile.HasShoulder(near, far, isLeft) &&
                    near.GetSide(isLeft).Shoulder == RoadShoulder.Hatched)
                {
                    AddStrip(
                        near,
                        far,
                        GetShoulderEdges(near, isLeft),
                        GetShoulderEdges(far, isLeft),
                        StreetMaterial.CountryHatching);
                }
            }
        }

        return new StreetMesh(origin, [.. vertices], [.. indices]);

        void AddStrip(
            in RoadSample near, in RoadSample far, Vector2 nearEdges, Vector2 farEdges, StreetMaterial material)
        {
            var first = vertices.Count;
            Add(near, nearEdges.X, near, material);
            Add(near, nearEdges.Y, near, material);
            Add(far, farEdges.X, near, material);
            Add(far, farEdges.Y, near, material);

            foreach (var corner in (ReadOnlySpan<int>)[0, 1, 3, 0, 3, 2])
            {
                indices.Add(checked((ushort)(first + corner)));
            }
        }

        void Add(in RoadSample sample, float across, in RoadSample first, StreetMaterial material) =>
            vertices.Add(new StreetVertex(
                sample.Center - origin + sample.Right * across,
                sample.Up,
                across,
                sample.Distance,
                sample.Width,
                road.Length,
                material,
                GetAsphalt(first.Distance),
                StreetArrows.None));
    }

    /// <returns>
    /// The distances of both edges to the right of the center line. Without a shoulder, the asphalt continues below the
    /// barrier.
    /// </returns>
    private static Vector2 GetLaneEdges(in RoadSample sample, in RoadSample near, in RoadSample far) => new(
        RoadProfile.HasShoulder(near, far, isLeft: true)
            ? -sample.Width / 2f : -RoadProfile.GetSurfaceEdge(sample, isLeft: true),
        RoadProfile.HasShoulder(near, far, isLeft: false)
            ? sample.Width / 2f : RoadProfile.GetSurfaceEdge(sample, isLeft: false));

    private static Vector2 GetShoulderEdges(in RoadSample sample, bool isLeft) => isLeft
        ? new Vector2(-RoadProfile.GetSurfaceEdge(sample, isLeft), -sample.Width / 2f)
        : new Vector2(sample.Width / 2f, RoadProfile.GetSurfaceEdge(sample, isLeft));

    // Neighboring parts always differ.
    private static StreetAsphalt GetAsphalt(float distance) => ((int)(distance / SectionLength) % 4) switch
    {
        0 => StreetAsphalt.Common,
        1 => StreetAsphalt.Fresh,
        2 => StreetAsphalt.Common,
        _ => StreetAsphalt.Old
    };
}
