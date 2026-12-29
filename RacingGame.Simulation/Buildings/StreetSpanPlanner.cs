using System.Numerics;
using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Buildings;

/// <summary>Places what spans the streets of Chinatown: gates at its borders and lanterns between the houses.</summary>
internal static class StreetSpanPlanner
{
    // Behind the crosswalk of the junction.
    private const float GateDistance = 11f;
    private const float MinGateStreetLength = 40f;
    private const float GateClearance = 5.4f;
    private const float GateHeight = 7.6f;
    private const float GateHalfDepth = 0.35f;

    // The posts enclose the ends of the beam, because surfaces of a mesh must not lie on each other.
    private const float PostHalfWidth = 0.42f;
    private const float PostHeight = GateClearance + 0.25f;

    // From the lanes to the middle of a post.
    private const float PostDistance = 0.95f;
    private const float PostFoundation = 1f;

    private const float LanternDistance = 14f;
    private const float FirstLanternDistance = 19f;
    private const float LanternHeight = 7f;
    private const float LanternClearance = 5f;
    private const float LanternHalfDepth = 0.3f;

    // From the end of a rope to the wall that has to be there.
    private const float WallDistance = 0.6f;

    /// <param name="network">The streets with their blocks.</param>
    /// <param name="blocks">The buildings of every block.</param>
    public static Building[] Place(StreetNetwork network, Building[][] blocks)
    {
        var isInside = network.Streets.ToArray().Select(street => IsInChinatown(network, street)).ToArray();
        var houses = blocks.SelectMany(buildings => buildings)
            .Where(building => building.Kind == BuildingKind.ShopHouse).ToArray();
        var result = new List<Building>();

        for (var i = 0; i < isInside.Length; i++)
        {
            if (!isInside[i])
            {
                continue;
            }

            var street = network.Streets[i];

            foreach (var isStart in (ReadOnlySpan<bool>)[true, false])
            {
                if (street.Road.Length > MinGateStreetLength &&
                    IsBorder(network, isInside, isStart ? street.Line.Start : street.Line.End))
                {
                    AddGate(result, street, isStart);
                }
            }

            AddLanterns(result, street, houses);
        }

        return [.. result];
    }

    private static bool IsInChinatown(StreetNetwork network, Street street)
    {
        if (street.IsCountryRoad)
        {
            return false;
        }

        ref readonly var middle = ref street.Road.GetSampleAt(street.Road.Length / 2f);

        return network.GetBlockStyle(middle, isLeft: true) == BlockStyle.Chinatown &&
               network.GetBlockStyle(middle, isLeft: false) == BlockStyle.Chinatown;
    }

    /// <returns>True if a street of another quarter begins at a junction.</returns>
    private static bool IsBorder(StreetNetwork network, bool[] isInside, int junction)
    {
        for (var i = 0; i < isInside.Length; i++)
        {
            var line = network.Streets[i].Line;

            if (!isInside[i] && (line.Start == junction || line.End == junction))
            {
                return true;
            }
        }

        return false;
    }

    private static void AddGate(List<Building> result, Street street, bool isStart)
    {
        ref readonly var sample = ref street.Road.GetSampleAt(
            isStart ? GateDistance : street.Road.Length - GateDistance);
        var beam = new Building(
            BuildingKind.Gate,
            sample.Center,
            isStart ? -sample.Forward : sample.Forward,
            sample.Width / 2f + PostDistance,
            GateHalfDepth,
            GateHeight,
            Foundation: 0f,
            GetSeed(sample.Center)).Level() with { Clearance = GateClearance };
        result.Add(beam);

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            result.Add(beam with
            {
                Kind = BuildingKind.GatePost,
                Position = beam.Position + beam.Side * (side * beam.HalfWidth),
                HalfWidth = PostHalfWidth,
                HalfDepth = PostHalfWidth,
                Height = PostHeight,
                Foundation = PostFoundation,
                Clearance = 0f
            });
        }
    }

    private static void AddLanterns(List<Building> result, Street street, Building[] houses)
    {
        var length = street.Road.Length - 2f * FirstLanternDistance;
        var count = (int)(length / LanternDistance) + 1;

        for (var i = 0; length > 0f && i < count; i++)
        {
            ref readonly var sample = ref street.Road.GetSampleAt(FirstLanternDistance + length * (i + 0.5f) / count);
            var rope = new Building(
                BuildingKind.Lanterns,
                sample.Center,
                sample.Forward,
                sample.Width / 2f + street.Line.SidewalkWidth,
                LanternHalfDepth,
                LanternHeight,
                Foundation: 0f,
                GetSeed(sample.Center)).Level() with { Clearance = LanternClearance };

            // A rope needs a house on both sides.
            if (HasHouse(rope, houses, side: -1f) && HasHouse(rope, houses, side: 1f))
            {
                result.Add(rope);
            }
        }
    }

    private static bool HasHouse(in Building rope, Building[] houses, float side)
    {
        var end = rope.Position + rope.Side * (side * (rope.HalfWidth + WallDistance));

        foreach (ref readonly var house in houses.AsSpan())
        {
            if (house.Height > LanternHeight && house.Contains(end))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Makes the front level, because streets climb.</summary>
    private static Building Level(this in Building building) =>
        building with { Front = Vector3.Normalize(building.Front with { Y = 0f }) };

    private static uint GetSeed(WorldPosition position) =>
        (uint)new Random((int)(position.X * 7919) ^ (int)(position.Z * 104729)).Next();
}
