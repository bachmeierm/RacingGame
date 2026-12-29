using System.Numerics;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Buildings;

/// <summary>
/// Puts things on the sidewalks that a car can knock over. The same street always looks the same, and every style of a
/// block has its own things.
/// </summary>
public static class StreetPropPlanner
{
    // Leaves room for the corners of the junctions.
    private const float EndDistance = 6f;

    // Between two groups, in meters along the street.
    private const float MinGap = 3f;
    private const float MaxGap = 15f;

    // Only long and wide streets have a bus stop on each side.
    private const float MinBusStreetLength = 90f;
    private const float MinBusStreetWidth = 10f;
    private const float BusStopShare = 0.45f;

    private const float CurbDistance = 0.3f;
    private const float WallDistance = 0.15f;

    // Between a thing and the middle of a pole.
    private const float PoleDistance = 0.35f;

    private const float FenceLength = 2f;
    private const float FenceOutset = 0.12f;

    // A gap follows after this many pieces of a fence.
    private const int FencesPerGap = 9;

    /// <param name="network">The streets with their blocks.</param>
    /// <param name="points">The points of the plan that belong to the blocks.</param>
    /// <param name="lamps">The lamps, which keep their place.</param>
    /// <param name="plants">The plants, whose trunks keep their place.</param>
    /// <param name="spans">What spans the streets, with its posts.</param>
    public static StandingObject[] Place(
        StreetNetwork network,
        ReadOnlySpan<BlockPoint> points,
        ReadOnlySpan<StandingObject> lamps,
        ReadOnlySpan<PlacedNature> plants,
        ReadOnlySpan<Building> spans)
    {
        var result = new List<StandingObject>();
        var poles = new List<WorldPosition>();

        foreach (ref readonly var lamp in lamps)
        {
            poles.Add(lamp.Pose.Position);
        }

        foreach (ref readonly var plant in plants)
        {
            if (PlacedNature.IsTree(plant.Kind))
            {
                poles.Add(plant.Position);
            }
        }

        foreach (ref readonly var span in spans)
        {
            if (span.Kind == BuildingKind.GatePost)
            {
                poles.Add(span.Position);
            }
        }

        foreach (var street in network.Streets)
        {
            if (!street.IsCountryRoad)
            {
                AddSide(result, network, street, isLeft: true, poles);
                AddSide(result, network, street, isLeft: false, poles);
            }
        }

        foreach (var block in network.Blocks)
        {
            if (block is { Point: { } point, Style: BlockStyle.University or BlockStyle.Villas } &&
                points[point].IsOpen)
            {
                AddFences(result, network.Origin, block, poles);
            }
        }

        return [.. result];
    }

    /// <returns>What stands in front of the blocks of a style. Groups that appear twice are more frequent.</returns>
    private static PropGroup[] GetGroups(BlockStyle style) => style switch
    {
        BlockStyle.Neon =>
        [
            PropGroup.NewspaperBoxes, PropGroup.TrashCan, PropGroup.Hydrant, PropGroup.Sign, PropGroup.Bench,
            PropGroup.Planter
        ],
        BlockStyle.OldTown =>
        [
            PropGroup.Planter, PropGroup.Planter, PropGroup.Bench, PropGroup.TrashCans, PropGroup.TrashCan,
            PropGroup.Hydrant, PropGroup.Sign, PropGroup.Stall
        ],
        BlockStyle.Promenade =>
        [
            PropGroup.Bench, PropGroup.Bench, PropGroup.NewspaperBoxes, PropGroup.TrashCan, PropGroup.Hydrant,
            PropGroup.Stall, PropGroup.Planter
        ],
        BlockStyle.Harbor => [PropGroup.Barrels, PropGroup.Barrels, PropGroup.TrashCans, PropGroup.Sign],
        BlockStyle.Villas => [PropGroup.TrashCans, PropGroup.TrashCan, PropGroup.Hydrant, PropGroup.Sign],
        BlockStyle.Chinatown =>
        [
            PropGroup.Stall, PropGroup.Stall, PropGroup.TrashCans, PropGroup.NewspaperBoxes, PropGroup.Hydrant
        ],
        BlockStyle.University =>
        [
            PropGroup.Bench, PropGroup.Bench, PropGroup.NewspaperBoxes, PropGroup.TrashCan, PropGroup.Sign
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(style), style, message: null)
    };

    private static void AddSide(
        List<StandingObject> result, StreetNetwork network, Street street, bool isLeft, List<WorldPosition> poles)
    {
        var road = street.Road;
        var start = road.Samples[0].Center;
        var random = new Random((int)(start.X * 5113) ^ (int)(start.Z * 12289) ^ (isLeft ? 1 : 0));
        var isBusStreet = road.Length >= MinBusStreetLength && street.Line.Width >= MinBusStreetWidth;
        var distance = EndDistance + random.NextSingle() * MaxGap;

        while (distance < road.Length - EndDistance)
        {
            if (network.GetBlockStyle(road.GetSampleAt(distance), isLeft) is not { } style)
            {
                distance += MaxGap;
                continue;
            }

            var groups = GetGroups(style);
            var group = groups[random.Next(groups.Length)];

            if (isBusStreet && distance > road.Length * BusStopShare && style != BlockStyle.Villas)
            {
                isBusStreet = false;
                group = PropGroup.BusStop;
            }

            var middle = distance + group.Length / 2f;

            if (group.MinSidewalkWidth <= street.Line.SidewalkWidth && middle < road.Length - EndDistance)
            {
                AddGroup(result, street, group, middle, isLeft, poles);
            }

            distance += group.Length + float.Lerp(MinGap, MaxGap, random.NextSingle());
        }
    }

    /// <summary>Adds the whole group, or nothing if a pole is in the way.</summary>
    private static void AddGroup(
        List<StandingObject> result,
        Street street,
        PropGroup group,
        float middle,
        bool isLeft,
        List<WorldPosition> poles)
    {
        var first = result.Count;

        foreach (var part in group.Parts)
        {
            ref readonly var sample = ref street.Road.GetSampleAt(middle + part.Along);
            var toLanes = isLeft ? sample.Right : -sample.Right;
            var halfSize = StandingObject.GetHalfSize(part.Kind);
            var fromCurb = group.IsAtCurb
                ? CurbDistance + part.Back + halfSize.Z
                : street.Line.SidewalkWidth - WallDistance - part.Back - halfSize.Z;

            // Drivers see signs from the front, everything else looks at the lanes.
            var front = part.Kind != RoadsideKind.StreetSign ? toLanes : isLeft ? sample.Forward : -sample.Forward;
            var item = Create(part.Kind, sample.Center + toLanes * -(sample.Width / 2f + fromCurb), front);

            if (IsBlocked(item, poles))
            {
                result.RemoveRange(first, result.Count - first);
                return;
            }

            result.Add(item);
        }
    }

    private static void AddFences(
        List<StandingObject> result, WorldPosition origin, StreetBlock block, List<WorldPosition> poles)
    {
        var line = new ClosedLine([.. block.Outline.Select(corner => new Vector2(corner.X, corner.Z))]);
        var count = (int)(line.Length / FenceLength);

        for (var i = 0; i < count; i++)
        {
            if (i % (FencesPerGap + 1) == FencesPerGap)
            {
                continue;
            }

            var (from, to) = (line.GetPoint(i * FenceLength), line.GetPoint((i + 1) * FenceLength));
            var front = ClosedLine.GetFront(Vector2.Normalize(to - from));
            var place = (from + to) / 2f + front * FenceOutset;
            var height = block.Outline.MinBy(
                corner => Vector2.DistanceSquared(new Vector2(corner.X, corner.Z), place)).Y - CurbPoint.CurbHeight;
            var item = Create(
                RoadsideKind.Fence, origin + new Vector3(place.X, height, place.Y), new Vector3(front.X, 0f, front.Y));

            if (!IsBlocked(item, poles))
            {
                result.Add(item);
            }
        }
    }

    /// <param name="kind">What it is.</param>
    /// <param name="street">The place at the height of the lanes.</param>
    /// <param name="front">The level direction of its front.</param>
    private static StandingObject Create(RoadsideKind kind, WorldPosition street, Vector3 front) => new(
        kind,
        new Pose(
            street + Vector3.UnitY * (CurbPoint.CurbHeight + StandingObject.GetHalfSize(kind).Y),
            Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(front.X, front.Z))));

    private static bool IsBlocked(in StandingObject item, List<WorldPosition> poles)
    {
        var toItem = Quaternion.Conjugate(item.Pose.Orientation);

        foreach (var pole in poles)
        {
            var offset = pole - item.Pose.Position;

            if (offset.LengthSquared() > 100f)
            {
                continue;
            }

            offset = Vector3.Transform(offset, toItem);

            if (MathF.Abs(offset.X) < item.HalfSize.X + PoleDistance &&
                MathF.Abs(offset.Z) < item.HalfSize.Z + PoleDistance)
            {
                return true;
            }
        }

        return false;
    }
}
