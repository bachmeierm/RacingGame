using System.Numerics;
using System.Runtime.InteropServices;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Streets;

/// <summary>
/// The surface of all streets, junctions and sidewalks of a plan. They share the corners where they touch, so there are
/// neither gaps nor steps between them.
/// </summary>
public sealed class StreetNetwork
{
    public const float MinWidth = 4f;
    public const float MaxWidth = 30f;
    public const float MinSidewalkWidth = 0.5f;
    public const float MaxSidewalkWidth = 10f;

    // Closer to a junction, a street must be straight and gets the direction in which it was cut off.
    private const float StraightLength = 6f;
    private const float MinStreetLength = 2f * StraightLength + 4f;

    // How far the terrain needs to blend into the outer edge of the sidewalks.
    private const float SlopeWidth = 14f;

    // A new cross-section starts after this distance, or as soon as the direction differs by this cosine.
    private const float MaxSectionLength = 12f;
    private const float MinDirectionCosine = 0.9996f;

    // Far enough from the junction to look along the street.
    private const int StartSample = 20;

    private readonly Street[] streets;
    private readonly StreetJunction[] junctions;
    private readonly StreetBlock[] blocks;
    private readonly Landmark[] landmarks;

    /// <param name="plan">The streets.</param>
    /// <exception cref="ArgumentException">The plan has a street or a junction that is not possible.</exception>
    public StreetNetwork(StreetPlan plan)
    {
        CheckPlan(plan);
        Origin = plan.Junctions[0].GetPosition();

        var layouts = JunctionLayout.CreateAll(plan);
        streets = new Street[plan.Streets.Length];

        for (var i = 0; i < streets.Length; i++)
        {
            streets[i] = CreateStreet(plan, i, layouts);
        }

        junctions = new StreetJunction[plan.Junctions.Length];

        for (var i = 0; i < junctions.Length; i++)
        {
            junctions[i] = CreateJunction(plan, i, layouts[i]);
        }

        blocks = BlockFinder.Find(this, plan.Blocks);
        landmarks = plan.Landmarks;
    }

    /// <summary>The origin of all relative positions.</summary>
    public WorldPosition Origin { get; }

    /// <summary>In the order of the plan.</summary>
    public ReadOnlySpan<Street> Streets => streets;

    /// <summary>The curves of all streets.</summary>
    public IEnumerable<Road> Roads => streets.Select(street => street.Road);

    /// <summary>In the order of the plan.</summary>
    public ReadOnlySpan<StreetJunction> Junctions => junctions;

    /// <summary>The areas between the streets.</summary>
    public ReadOnlySpan<StreetBlock> Blocks => blocks;

    /// <summary>What stands in the blocks besides the buildings that follow from their style.</summary>
    public ReadOnlySpan<Landmark> Landmarks => landmarks;

    /// <returns>The pose of a car on the right lane at the start of the first street.</returns>
    public Pose GetStartPose()
    {
        var samples = streets[0].Road.Samples;
        ref readonly var sample = ref samples[Math.Min(StartSample, samples.Length - 1)];
        var pose = sample.GetPose(Vehicle.RecoveryHeight);

        return pose with { Position = pose.Position + sample.Right * (sample.Width / 4f) };
    }

    /// <param name="sample">A cross-section of a street.</param>
    /// <param name="isLeft">The side to look at.</param>
    /// <returns>The style of the block beside the street, or null if there is none or it is empty.</returns>
    public BlockStyle? GetBlockStyle(in RoadSample sample, bool isLeft)
    {
        // Certainly behind the sidewalk.
        const float distance = MaxSidewalkWidth + 1f;
        var place = sample.Center - Origin + sample.Right * ((sample.Width / 2f + distance) * (isLeft ? -1f : 1f));

        foreach (var block in blocks)
        {
            if (block.Contains(place.X, place.Z))
            {
                return block.Style;
            }
        }

        return null;
    }

    /// <param name="position">A place.</param>
    /// <param name="other">A road that does not belong to the network.</param>
    /// <returns>The closest street, or the other road if that one is closer.</returns>
    public Road FindClosestRoad(WorldPosition position, Road other) =>
        streets.Select(street => street.Road).Prepend(other).MinBy(
            road => (road.Samples[road.FindClosestSample(position)].Center - position).LengthSquared())!;

    /// <summary>Finds the cross-section of a street close to a place. Does not allocate memory.</summary>
    /// <param name="position">The place.</param>
    /// <param name="maxDistance">Streets that are further away do not count.</param>
    /// <param name="surface">Nearly the closest cross-section.</param>
    /// <returns>False if no street is close.</returns>
    public bool TryFindSurface(WorldPosition position, float maxDistance, out RoadSample surface)
    {
        // Only some of the cross-sections, because there are more than 20,000.
        const int step = 4;

        var closestDistance = maxDistance * maxDistance;
        surface = default;

        foreach (var street in streets)
        {
            var samples = street.Road.Samples;

            for (var i = 0; i < samples.Length; i += step)
            {
                var distance = (samples[i].Center - position).LengthSquared();

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    surface = samples[i];
                }
            }
        }

        return closestDistance < maxDistance * maxDistance;
    }

    /// <returns>The index of the junction whose center is at a place, or null.</returns>
    public int? FindJunction(WorldPosition position)
    {
        const float maxDistance = 0.1f;

        for (var i = 0; i < junctions.Length; i++)
        {
            if ((Origin + junctions[i].Center - position).Length() < maxDistance)
            {
                return i;
            }
        }

        return null;
    }

    /// <returns>The index of the street whose lanes or sidewalks are at a place, or null.</returns>
    public int? FindStreet(WorldPosition position)
    {
        for (var i = 0; i < streets.Length; i++)
        {
            var road = streets[i].Road;
            ref readonly var sample = ref road.Samples[road.FindClosestSample(position)];
            var offset = position - sample.Center;
            var reach = streets[i].Line.Width / 2f + streets[i].Line.SidewalkWidth;

            if (RoadLevel.IsSame(position, sample.Center) && MathF.Abs(Vector3.Dot(offset, sample.Right)) < reach &&
                MathF.Abs(Vector3.Dot(offset, sample.Forward)) < Road.SampleDistance)
            {
                return i;
            }
        }

        return null;
    }

    /// <returns>The solid surface of everything.</returns>
    public TriangleMesh CreateCollision()
    {
        var builder = new SurfaceBuilder();

        foreach (var street in streets)
        {
            if (street.IsCountryRoad)
            {
                builder.AddRoad(RoadProfile.CreateSurface(street.Road, Origin, isClosed: false));
                continue;
            }

            for (var i = 0; i < street.Sections.Length - 1; i++)
            {
                var (near, far) = (street.Sections[i], street.Sections[i + 1]);
                builder.AddQuad(near.Left.Position, near.Right.Position, far.Right.Position, far.Left.Position);
                builder.AddSidewalk(near.Right, far.Right);
                builder.AddSidewalk(far.Left, near.Left);
            }
        }

        foreach (var junction in junctions)
        {
            for (var i = 0; i < junction.Corners.Length; i++)
            {
                var corner = junction.Corners[i];
                var next = junction.Corners[(i + 1) % junction.Corners.Length];

                for (var j = 0; j < corner.Length - 1; j++)
                {
                    builder.AddTriangle(junction.Center, corner[j].Position, corner[j + 1].Position);
                    builder.AddSidewalk(corner[j], corner[j + 1]);
                }

                // The end of the street between both corners.
                builder.AddTriangle(junction.Center, corner[^1].Position, next[0].Position);
            }
        }

        return builder.Build(Origin);
    }

    /// <returns>
    /// Cross-sections of everything for <see cref="TerrainFitting"/>, one list for each connected part.
    /// </returns>
    internal IEnumerable<RoadSample[]> GetGroundSamples()
    {
        foreach (var street in streets)
        {
            yield return CreateGroundSamples(street.Road.Samples);
        }

        foreach (var junction in junctions)
        {
            var center = Origin + junction.Center;

            foreach (var arm in junction.Arms)
            {
                var samples = streets[arm.Street].Road.Samples;
                var end = arm.IsStart ? samples[0] : samples[^1];

                if (junction.Corners.Length > 0)
                {
                    yield return CreateSpoke(center, end);
                }
            }

            // The streets do not cover wide corners.
            foreach (var corner in junction.Corners)
            {
                var middle = corner[corner.Length / 2];
                var side = new RoadSide(RoadShoulder.Hatched, ShoulderWidth: 0f, RoadBarrier.None, SlopeWidth);
                yield return CreateSpoke(center, new RoadSample
                {
                    Center = Origin + middle.GetCorner(2) with { Y = middle.Position.Y },
                    Width = Road.MinWidth,
                    LeftSide = side,
                    RightSide = side
                });
            }
        }
    }

    /// <returns>Only as many cross-sections as the ground needs, because fitting it takes most of the time.</returns>
    private static RoadSample[] CreateGroundSamples(ReadOnlySpan<RoadSample> samples)
    {
        var result = new List<RoadSample>();

        for (var i = 0; i < samples.Length - 1; i += (int)(TerrainFitting.MaxSampleDistance / Road.SampleDistance))
        {
            result.Add(samples[i]);
        }

        result.Add(samples[^1]);

        return [.. result];
    }

    /// <returns>Cross-sections from the center of a junction to its edge, level like the junction.</returns>
    private static RoadSample[] CreateSpoke(WorldPosition center, in RoadSample end)
    {
        var toEnd = end.Center - center;
        var length = toEnd.Length();
        var forward = toEnd / length;
        var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
        var count = (int)MathF.Ceiling(length / TerrainFitting.MaxSampleDistance);
        var result = new RoadSample[count + 1];

        for (var i = 0; i <= count; i++)
        {
            var distance = length * i / count;
            result[i] = end with
            {
                Center = center + forward * distance, Forward = forward, Right = right, Distance = distance
            };
        }

        return result;
    }

    private static void CheckPlan(StreetPlan plan)
    {
        if (plan.Junctions.Length == 0 || plan.Streets.Length == 0)
        {
            throw new ArgumentException("A network needs at least one street.");
        }

        for (var i = 0; i < plan.Streets.Length; i++)
        {
            var street = plan.Streets[i];

            if (street.Start < 0 || street.Start >= plan.Junctions.Length ||
                street.End < 0 || street.End >= plan.Junctions.Length || street.Start == street.End)
            {
                throw new ArgumentException($"Street {i} must connect two different junctions.");
            }

            // Written so that NaN is rejected too.
            if (!(street.Width >= MinWidth && street.Width <= MaxWidth))
            {
                throw new ArgumentException($"The width of street {i} must be between {MinWidth} and {MaxWidth} m.");
            }

            if (!(street.SidewalkWidth >= MinSidewalkWidth && street.SidewalkWidth <= MaxSidewalkWidth))
            {
                throw new ArgumentException(
                    $"The sidewalk of street {i} must be between {MinSidewalkWidth} and {MaxSidewalkWidth} m wide.");
            }

            var countryPoints = street.Points.Count(point => point.Country != null);

            if (countryPoints != 0 && countryPoints != street.Points.Length)
            {
                throw new ArgumentException($"Only some points of street {i} belong to a country road.");
            }

            if (street.Points.Any(point =>
                    point.Country is { } country &&
                    (country.Left.Barrier == RoadBarrier.BreakableGuardrail ||
                     country.Right.Barrier == RoadBarrier.BreakableGuardrail)))
            {
                throw new ArgumentException($"The guardrails of street {i} cannot break.");
            }
        }
    }

    private Street CreateStreet(StreetPlan plan, int index, JunctionLayout[] layouts)
    {
        var line = plan.Streets[index];
        var start = layouts[line.Start].GetArm(new StreetArm(index, IsStart: true));
        var end = layouts[line.End].GetArm(new StreetArm(index, IsStart: false));
        var from = plan.Junctions[line.Start].GetPosition() + start.Direction * start.Length;
        var to = plan.Junctions[line.End].GetPosition() + end.Direction * end.Length;

        if (Vector3.Dot(to - from, start.Direction) < MinStreetLength && line.Points.Length == 0)
        {
            throw new ArgumentException(
                $"Street {index} is too short for its junctions {line.Start} and {line.End}.");
        }

        WorldPosition[] positions =
        [
            from,
            from + start.Direction * StraightLength,
            .. line.Points.Select(point => point.GetPosition()),
            to + end.Direction * StraightLength,
            to
        ];

        // A gentle slope instead of an edge at the junctions.
        var side = new RoadSide(RoadShoulder.Hatched, line.SidewalkWidth, RoadBarrier.None, SlopeWidth);
        var points = new RoadPoint[positions.Length];

        for (var i = 0; i < points.Length; i++)
        {
            // Two points at each end belong to the junction, which is level.
            var bend = i - 2;
            var isBend = bend >= 0 && bend < line.Points.Length;
            var country = line.Points.Length == 0
                ? null
                : line.Points[Math.Clamp(bend, 0, line.Points.Length - 1)].Country;
            points[i] = new RoadPoint(
                positions[i].X,
                positions[i].Y,
                positions[i].Z,
                line.Width,
                isBend ? country?.BankDegrees ?? 0f : 0f,
                country?.Left ?? side,
                country?.Right ?? side)
            {
                Structure = isBend ? country?.Structure ?? RoadStructure.None : RoadStructure.None
            };
        }

        try
        {
            var road = new Road(points);
            return new Street(line, road, CreateSections(line, road.Samples));
        }
        catch (ArgumentException exception)
        {
            throw new ArgumentException($"Street {index}: {exception.Message}", exception);
        }
    }

    private StreetSection[] CreateSections(StreetLine line, ReadOnlySpan<RoadSample> samples)
    {
        var result = new List<StreetSection> { CreateSection(line, samples[0]) };
        var last = 0;

        for (var i = 1; i < samples.Length; i++)
        {
            // The next one decides, because the direction must not differ too much within a section.
            var isEnd = i == samples.Length - 1;

            if (isEnd || samples[i + 1].Distance - samples[last].Distance > MaxSectionLength ||
                Vector3.Dot(samples[i + 1].Forward, samples[last].Forward) < MinDirectionCosine)
            {
                result.Add(CreateSection(line, samples[i]));
                last = i;
            }
        }

        return [.. result];
    }

    private StreetSection CreateSection(StreetLine line, in RoadSample sample)
    {
        var center = sample.Center - Origin;
        var side = sample.Right * (line.Width / 2f);

        return new StreetSection(
            new CurbPoint(center - side, -sample.Right, line.SidewalkWidth),
            new CurbPoint(center + side, sample.Right, line.SidewalkWidth),
            sample.Distance);
    }

    private StreetJunction CreateJunction(StreetPlan plan, int index, JunctionLayout layout)
    {
        var center = plan.Junctions[index].GetPosition() - Origin;
        var arms = layout.Arms.Select(arm => arm.Arm).ToArray();

        if (arms.Length < 2)
        {
            return new StreetJunction(center, arms, []);
        }

        var corners = new CurbPoint[arms.Length][];

        for (var i = 0; i < arms.Length; i++)
        {
            // Seen from the junction, the next arm counterclockwise is on the left.
            var from = GetEdge(arms[i], isLeft: true);
            var to = GetEdge(arms[(i + 1) % arms.Length], isLeft: false);
            corners[i] = layout.CreateCorner(i, from, to);

            for (var j = 0; j < corners[i].Length - 1; j++)
            {
                var (near, far) = (corners[i][j].Position - center, corners[i][j + 1].Position - center);

                if (near.Z * far.X - near.X * far.Z <= 0f)
                {
                    throw new ArgumentException($"The streets at junction {index} are too close to each other.");
                }
            }
        }

        return new StreetJunction(center, arms, corners);
    }

    /// <returns>The edge of the lanes where a street meets a junction, seen from the junction.</returns>
    private CurbPoint GetEdge(StreetArm arm, bool isLeft)
    {
        var sections = streets[arm.Street].Sections;
        var section = arm.IsStart ? sections[0] : sections[^1];

        return isLeft == arm.IsStart ? section.Left : section.Right;
    }

    /// <summary>Collects the triangles of the solid surface.</summary>
    private sealed class SurfaceBuilder
    {
        private readonly List<Vector3> vertices = [];
        private readonly List<int> indices = [];
        private readonly List<bool> isLoose = [];

        public TriangleMesh Build(WorldPosition origin) =>
            new(origin, [.. vertices], [.. indices], CollectionsMarshal.AsSpan(isLoose));

        public void AddRoad(RoadSurface road)
        {
            var first = vertices.Count;
            vertices.AddRange(road.Vertices);
            indices.AddRange(road.Indices.Select(index => first + index));
            isLoose.AddRange(road.IsLoose);
        }

        public void AddTriangle(Vector3 a, Vector3 b, Vector3 c)
        {
            foreach (var corner in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                indices.Add(vertices.Count);
                vertices.Add(corner);
            }

            isLoose.Add(false);
        }

        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            AddTriangle(a, b, c);
            AddTriangle(a, c, d);
        }

        /// <summary>Adds curb, sidewalk and foot between two points with the lanes on their left.</summary>
        public void AddSidewalk(in CurbPoint near, in CurbPoint far)
        {
            for (var i = 0; i < CurbPoint.CornerCount - 1; i++)
            {
                AddQuad(near.GetCorner(i), near.GetCorner(i + 1), far.GetCorner(i + 1), far.GetCorner(i));
            }
        }
    }
}
