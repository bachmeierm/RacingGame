using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

/// <summary>Checks the buildings of the shipped quarter.</summary>
public sealed class BuildingTests
{
    private const int StepsPerSecond = 240;

    private readonly StreetPlan plan;
    private readonly StreetNetwork streets;
    private readonly HeightField terrain;
    private readonly Building[][] blocks;
    private readonly Building[] spans;

    public BuildingTests()
    {
        var track = Track.CreateCanyon().Files.Load();
        plan = track.Streets!;
        streets = new StreetNetwork(plan);
        terrain = TerrainFitting.Fit(track.Terrain, new Road(track.Points), streets);
        var buildings = BuildingPlanner.Place(streets, plan.Blocks, terrain, TestData.BuildingSettings);
        (blocks, spans) = (buildings[..^1], buildings[^1]);
    }

    [Test]
    public void EveryBlockHasBuildingsThatStayInsideAndApart()
    {
        for (var i = 0; i < blocks.Length; i++)
        {
            var block = streets.Blocks[i];
            var buildings = blocks[i];
            Assert.That(
                buildings,
                block.Style is null ? Is.Empty : Has.Length.GreaterThan(IsPark(block) ? 0 : 2),
                $"Block {i}, {block.Style}");

            for (var j = 0; j < buildings.Length; j++)
            {
                foreach (var corner in GetCorners(buildings[j]))
                {
                    var offset = corner - streets.Origin;
                    Assert.That(block.Contains(offset.X, offset.Z), $"{buildings[j]} is not in its block.");

                    for (var k = 0; k < buildings.Length; k++)
                    {
                        // Walls meet each other and houses at the corners of the block.
                        var hasWall = IsWall(buildings[j]) || IsWall(buildings[k]);
                        var hasRoof = IsWorkshopRoof(buildings[j]) || IsWorkshopRoof(buildings[k]);
                        Assert.That(
                            j == k || hasWall || hasRoof || !IsInside(buildings[k], corner, margin: -0.05f),
                            $"{buildings[j]}, {buildings[k]}");
                    }
                }
            }
        }
    }

    /// <returns>True for the roof and the beam above the gate, below which its other parts stand.</returns>
    private static bool IsWorkshopRoof(in Building building) =>
        building is { Clearance: > 0f, Kind: BuildingKind.Workshop or BuildingKind.LandmarkPart };

    [Test]
    public void NoStreetFrontHasAHole()
    {
        const float step = 1f;
        const float depthStep = 0.2f;

        // Yards in front of the houses and the triangle in front of a corner house end before this distance.
        const float maxDistance = 16f;

        // Half of the width of a slit between two fronts in a curve that does not count.
        const float slit = 0.15f;
        var holes = new Dictionary<BlockStyle, int>();
        var places = new List<string>();

        for (var i = 0; i < blocks.Length; i++)
        {
            // Gardens have walls along the sidewalk with open gates, and parks are open.
            if (streets.Blocks[i].Style is not { } style || style == BlockStyle.Villas || IsPark(streets.Blocks[i]))
            {
                continue;
            }

            var outline = streets.Blocks[i].Outline;

            for (var j = 0; j < outline.Length; j++)
            {
                var (from, to) = (outline[j], outline[(j + 1) % outline.Length]);
                var along = Vector3.Normalize(to - from);
                var inwards = new Vector3(along.Z, 0f, -along.X);

                for (var distance = 0f; distance < Vector3.Distance(from, to); distance += step)
                {
                    var place = from + along * distance;

                    if (LeadsIntoTheBlock(i, place, inwards))
                    {
                        holes[style] = holes.GetValueOrDefault(style) + 1;
                        places.Add($"{style} {streets.Origin + place}");
                    }
                }
            }
        }

        Assert.That(places, Is.Empty, string.Join(", ", holes));

        // Follows a line from the sidewalk until it meets a building, comes back to a street or is far inside.
        bool LeadsIntoTheBlock(int index, Vector3 place, Vector3 direction)
        {
            var block = streets.Blocks[index];

            while (true)
            {
                place += direction * depthStep;

                if (!block.Contains(place.X, place.Z) || Array.Exists(
                        blocks[index], building => IsInside(building, streets.Origin + place, slit)))
                {
                    return false;
                }

                if (GetDistanceToStreets(block, place) > maxDistance)
                {
                    return true;
                }
            }
        }
    }

    [Test]
    public void CarsFitThroughEveryPassage()
    {
        for (var i = 0; i < blocks.Length; i++)
        {
            var arches = Array.FindAll(
                blocks[i], building => building.Clearance > 0f && building.Kind != BuildingKind.Workshop);

            if (arches.Length == 0)
            {
                var block = streets.Blocks[i];
                Assert.That(block.Style, IsPark(block) ? Is.Not.Null : Is.Null.Or.EqualTo(BlockStyle.Villas));
                continue;
            }

            var world = new PhysicsWorld([], [], [BuildingCollision.Create(blocks[i])!], terrain: null);

            foreach (var arch in arches)
            {
                var depth = 2f * arch.HalfDepth + 4f;
                var start = arch.Position + arch.Front * (arch.HalfDepth + 1f);

                foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
                {
                    var place = start + arch.Side * (side * (arch.HalfWidth - 0.4f)) + 2.5f * Vector3.UnitY;
                    Assert.That(world.TryCastRay(place, -arch.Front, depth, out _), Is.False, arch.ToString());
                }

                Assert.That(world.TryCastRay(
                    arch.Position + Vector3.UnitY, Vector3.UnitY, arch.Clearance, out _), arch.ToString());
            }
        }
    }

    [Test]
    public void NeighborsInARowLookDifferent()
    {
        foreach (var buildings in blocks)
        {
            for (var i = 1; i < buildings.Length; i++)
            {
                var (left, right) = (buildings[i - 1], buildings[i]);
                var gap = left.Position + left.GetOffset(1f, 1f) - (right.Position + right.GetOffset(-1f, 1f));

                if (left.Kind == right.Kind && !IsWall(left) && (gap with { Y = 0f }).Length() < 0.1f)
                {
                    // The colors and shapes of BuildingMeshes follow from these numbers.
                    var (first, second) = (left.Seed / 7, right.Seed / 7);
                    Assert.That(first % 3 != second % 3 && first % 4 != second % 4 && first % 5 != second % 5);
                }
            }
        }
    }

    [Test]
    public void EveryPartOfTheCityHasALandmark()
    {
        var kinds = Enum.GetNames<LandmarkKind>();
        var places = new List<(BlockStyle Style, Building Building)>();

        for (var i = 0; i < blocks.Length; i++)
        {
            foreach (var building in blocks[i].Where(building => kinds.Contains(building.Kind.ToString())))
            {
                places.Add((streets.Blocks[i].Style!.Value, building));
            }
        }

        // Those that do not fit into their block would be missing.
        Assert.That(places.Select(place => place.Building.Kind), Is.Unique);
        Assert.That(places, Has.Count.EqualTo(plan.Landmarks.Length));
        Assert.That(
            places.Where(place => place.Building.Kind != BuildingKind.Workshop).Select(place => place.Style),
            Is.EquivalentTo(Enum.GetValues<BlockStyle>()));
    }

    [Test]
    public void GatesStandAtTheBordersOfChinatownAndLeaveTheLanesFree()
    {
        var gates = Array.FindAll(spans, span => span.Kind == BuildingKind.Gate);
        var posts = Array.FindAll(spans, span => span.Kind == BuildingKind.GatePost);
        Assert.That(gates, Has.Length.GreaterThan(3));
        Assert.That(posts, Has.Length.EqualTo(2 * gates.Length));

        foreach (var post in posts)
        {
            Assert.That(streets.TryFindSurface(post.Position, maxDistance: 20f, out var sample));
            Assert.That(
                MathF.Abs(Vector3.Dot(post.Position - sample.Center, sample.Right)),
                Is.GreaterThan(sample.Width / 2f + 0.4f));
            Assert.That(blocks.SelectMany(buildings => buildings).All(house => !house.Contains(post.Position)));
        }

        // Even a truck that jumps passes below, and a car above the ropes meets nothing.
        Assert.That(gates.Min(gate => gate.Clearance), Is.GreaterThan(5f));
        var world = new PhysicsWorld([], [], [BuildingCollision.Create(spans)!], terrain: null);
        var ropes = Array.FindAll(spans, span => span.Kind == BuildingKind.Lanterns);
        Assert.That(ropes, Has.Length.GreaterThan(30));

        foreach (var rope in ropes)
        {
            Assert.That(world.TryCastRay(rope.Position, Vector3.UnitY, maxDistance: 20f, out _), Is.False);
        }
    }

    [Test]
    public void NoCourtyardIsATrap()
    {
        // Half the width of a car and a little room.
        const float clearance = 1.3f;
        const float cellSize = 1f;
        // Small pockets between containers and yards that nobody can enter do not matter.
        const int maxTrappedCells = 200;

        for (var i = 0; i < blocks.Length; i++)
        {
            var block = streets.Blocks[i];
            var minimum = block.Outline.Aggregate(Vector3.Min);
            var size = block.Outline.Aggregate(Vector3.Max) - minimum;
            var (columns, rows) = ((int)(size.X / cellSize) + 3, (int)(size.Z / cellSize) + 3);
            var isFree = new bool[columns, rows];
            var open = new Stack<(int X, int Z)>();

            for (var x = 0; x < columns; x++)
            {
                for (var z = 0; z < rows; z++)
                {
                    var place = streets.Origin + minimum + new Vector3((x - 1) * cellSize, 0f, (z - 1) * cellSize);
                    isFree[x, z] = !Array.Exists(
                        blocks[i], building => building.Kind != BuildingKind.GardenWall &&
                                               building.Clearance == 0f && IsInside(building, place, clearance));
                }
            }

            // Spreads from the streets into the block.
            for (var x = 0; x < columns; x++)
            {
                for (var z = 0; z < rows; z++)
                {
                    if (!block.Contains(minimum.X + (x - 1) * cellSize, minimum.Z + (z - 1) * cellSize))
                    {
                        Visit(x, z);
                    }
                }
            }

            Spread();

            for (var x = 0; x < columns; x++)
            {
                for (var z = 0; z < rows; z++)
                {
                    Visit(x, z);
                    Assert.That(Spread(), Is.LessThan(maxTrappedCells), $"Block {i}, {block.Style}");
                }
            }

            int Spread()
            {
                var count = 0;

                while (open.TryPop(out var cell))
                {
                    count++;
                    Visit(cell.X - 1, cell.Z);
                    Visit(cell.X + 1, cell.Z);
                    Visit(cell.X, cell.Z - 1);
                    Visit(cell.X, cell.Z + 1);
                }

                return count;
            }

            void Visit(int x, int z)
            {
                if (x >= 0 && x < columns && z >= 0 && z < rows && isFree[x, z])
                {
                    isFree[x, z] = false;
                    open.Push((x, z));
                }
            }
        }
    }

    [Test]
    public void TheGroundReachesTheWallsEverywhere()
    {
        foreach (var building in blocks.SelectMany(buildings => buildings))
        {
            foreach (var corner in GetCorners(building))
            {
                Assert.That(terrain.TryGetHeight(corner.X, corner.Z, out var height));
                Assert.That(building.Position.Y - building.Foundation, Is.LessThan(height), building.ToString());
            }
        }
    }

    [Test]
    public void ABlockOnlyChangesWithItsOwnStyle()
    {
        var points = plan.Blocks.ToArray();
        points[3] = points[3] with { Style = BlockStyle.Harbor };
        points[4] = points[4] with { Style = BlockStyle.Neon };
        var changed = BuildingPlanner.Place(streets, points, terrain, TestData.BuildingSettings);

        for (var i = 0; i < blocks.Length; i++)
        {
            if (streets.Blocks[i].Point is not (3 or 4))
            {
                Assert.That(changed[i], Is.EqualTo(blocks[i]));
            }
        }

        var harbor = Array.FindIndex(streets.Blocks.ToArray(), block => block.Point == 3);
        Assert.That(changed[harbor].Select(building => building.Kind), Has.Member(BuildingKind.Hall));
    }

    [Test]
    public void TheVisibleWallsFaceOutwards()
    {
        foreach (var mesh in blocks.Append(spans).SelectMany(BuildingMeshes.Create))
        {
            for (var i = 0; i < mesh.Indices.Length; i += 3)
            {
                var (a, b, c) = (Get(i), Get(i + 1), Get(i + 2));
                var normal = Vector3.Normalize(Vector3.Cross(b.Position - a.Position, c.Position - a.Position));
                Assert.That(Vector3.Dot(normal, a.Normal), Is.GreaterThan(0.99f), a.Surface.ToString());
            }

            BuildingVertex Get(int index) => mesh.Vertices[mesh.Indices[index]];
        }
    }

    [Test]
    public void LampsStandBesideTheStreetsAndLightThem()
    {
        var lamps = StreetLampPlanner.Place(streets);
        Assert.That(lamps, Has.Length.GreaterThan(500));

        foreach (var lamp in lamps)
        {
            var road = streets.FindClosestRoad(lamp.Pose.Position, TestData.Road);
            ref readonly var sample = ref road.Samples[road.FindClosestSample(lamp.Pose.Position)];
            var light = lamp.Pose.Position +
                        Vector3.Transform(LampLights.GetLampOffset(lamp.Kind)!.Value, lamp.Pose.Orientation);

            Assert.That(GetDistance(lamp.Pose.Position), Is.GreaterThan(sample.Width / 2f + 0.3f));
            Assert.That(GetDistance(light), Is.LessThan(sample.Width / 2f));
            Assert.That(blocks.SelectMany(buildings => buildings).All(
                building => !IsInside(building, lamp.Pose.Position)));

            float GetDistance(WorldPosition position) => ((position - road.Samples[
                road.FindClosestSample(position)].Center) * new Vector3(1f, 0f, 1f)).Length();
        }
    }

    [Test]
    public void TrafficLightsShineAgainstTheTrafficAtLargeJunctions()
    {
        var lights = TrafficLightPlanner.Place(streets);
        TestContext.Out.WriteLine($"{lights.Length} traffic lights");
        Assert.That(lights, Has.Length.InRange(30, 200));

        foreach (var light in lights)
        {
            var road = streets.FindClosestRoad(light.Pose.Position, TestData.Road);
            ref readonly var sample = ref road.Samples[road.FindClosestSample(light.Pose.Position)];
            var toLanes = Vector3.Transform(Vector3.UnitZ, light.Pose.Orientation);
            var front = Vector3.Transform(Vector3.UnitX, light.Pose.Orientation);
            var toJunction = sample.Distance < road.Length / 2f ? -sample.Forward : sample.Forward;
            var across = light.Pose.Position - sample.Center;

            Assert.That(across.Length(), Is.GreaterThan(sample.Width / 2f + 0.3f));
            Assert.That(Vector3.Dot(toLanes, across), Is.Negative);
            Assert.That(Vector3.Dot(front, toJunction), Is.LessThan(-0.95f));
            Assert.That(blocks.SelectMany(buildings => buildings).All(
                building => !IsInside(building, light.Pose.Position)));
        }
    }

    [Test]
    public void ThingsStandOnTheSidewalksAndApart()
    {
        StandingObject[] lamps = [.. StreetLampPlanner.Place(streets), .. TrafficLightPlanner.Place(streets)];
        var plants = PlantingPlanner.Place(streets, plan.Blocks, blocks, terrain, lamps);
        var props = StreetPropPlanner.Place(streets, plan.Blocks, lamps, plants, spans);
        TestContext.Out.WriteLine(string.Join(", ", props.CountBy(prop => prop.Kind)));
        Assert.That(props, Has.Length.InRange(3000, 9000));
        Assert.That(props.Select(prop => prop.Kind).Distinct(), Is.SupersetOf(new[]
        {
            RoadsideKind.TrashCan, RoadsideKind.NewspaperBox, RoadsideKind.Bench, RoadsideKind.Hydrant,
            RoadsideKind.StreetSign, RoadsideKind.Fence, RoadsideKind.Barrel, RoadsideKind.ShelterFrame,
            RoadsideKind.StallFrame
        }));

        var posts = spans.Where(span => span.Kind == BuildingKind.GatePost).Select(post => post.Position)
            .Concat(lamps.Select(lamp => lamp.Pose.Position))
            .Concat(plants.Where(plant => plant.Kind == NatureKind.StreetTree).Select(plant => plant.Position))
            .ToArray();

        foreach (var prop in props)
        {
            var road = streets.FindClosestRoad(prop.Pose.Position, TestData.Road);
            ref readonly var sample = ref road.Samples[road.FindClosestSample(prop.Pose.Position)];
            var foot = prop.Pose.Position + Vector3.UnitY * -prop.HalfSize.Y;

            // Not even a corner is on the lanes.
            foreach (var x in (float[])[-1f, 1f])
            {
                var corner = prop.Pose.Position +
                             Vector3.Transform(new Vector3(x, 0f, 1f) * prop.HalfSize, prop.Pose.Orientation);
                ref readonly var closest = ref road.Samples[road.FindClosestSample(corner)];
                Assert.That(
                    MathF.Abs(Vector3.Dot(corner - closest.Center, closest.Right)),
                    Is.GreaterThan(sample.Width / 2f),
                    prop.ToString());
            }

            Assert.That(foot.Y - sample.Center.Y, Is.EqualTo(CurbPoint.CurbHeight).Within(0.5), prop.ToString());
            Assert.That(posts.All(post => (post - prop.Pose.Position) is var offset &&
                new Vector2(offset.X, offset.Z).Length() > prop.HalfSize.Z + 0.1f), prop.ToString());
        }
    }

    [Test]
    public void PlantsGrowBesideStreetsAndHouses()
    {
        var lamps = StreetLampPlanner.Place(streets);
        var plants = PlantingPlanner.Place(streets, plan.Blocks, blocks, terrain, lamps);
        TestContext.Out.WriteLine(string.Join(", ", plants.CountBy(plant => plant.Kind)));
        Assert.That(plants.Count(plant => plant.Kind == NatureKind.Palm), Is.GreaterThan(50));
        Assert.That(plants.Count(plant => plant.Kind == NatureKind.Pine), Is.GreaterThan(50));
        Assert.That(plants.Count(plant => plant.Kind == NatureKind.Oak), Is.GreaterThan(200));
        Assert.That(plants.Count(plant => plant.Kind == NatureKind.StreetTree), Is.GreaterThan(200));
        Assert.That(plants.Count(plant => plant.Kind == NatureKind.Hedge), Is.GreaterThan(100));
        Assert.That(plants.Count(plant => plant.Kind == NatureKind.Ivy), Is.GreaterThan(100));

        foreach (var plant in plants.Where(plant => plant.Kind != NatureKind.Ivy))
        {
            // Only small trees stand on the sidewalks, and none on the lanes.
            if (streets.FindStreet(plant.Position) is { } index)
            {
                var road = streets.Streets[index].Road;
                ref readonly var sample = ref road.Samples[road.FindClosestSample(plant.Position)];
                var across = MathF.Abs(Vector3.Dot(plant.Position - sample.Center, sample.Right));
                Assert.That(plant.Kind, Is.EqualTo(NatureKind.StreetTree));
                Assert.That(across, Is.GreaterThan(sample.Width / 2f + 0.5f));
            }

            Assert.That(blocks.SelectMany(buildings => buildings).All(
                building => !IsInside(building, plant.Position)), plant.ToString());
        }
    }

    [Test]
    public void ACarSlidesAlongARowOfHousesWithoutGettingCaught()
    {
        // Houses side by side, whose fronts look to +Z.
        var buildings = Enumerable.Range(0, 8).Select(i => new Building(
            BuildingKind.TownHouse,
            new WorldPosition(i * 10.02, 0, -6),
            Vector3.UnitZ,
            HalfWidth: 5f,
            HalfDepth: 5f,
            Height: 8f + i % 3,
            Foundation: 1f,
            Seed: 0)).ToArray();
        var pose = new Pose(
            new WorldPosition(0, 0.5, 1.4), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -MathF.PI / 2f + 0.12f));
        var velocity = Vector3.Transform(-Vector3.UnitZ, pose.Orientation) * 30f;
        var world = new GameWorld(
            [], [new VehicleStart(TestData.CarSettings, pose, velocity)], [], [BuildingCollision.Create(buildings)!]);
        var car = world.Vehicles[0];

        for (var step = 0; step < 4 * StepsPerSecond; step++)
        {
            var before = car.Body.LinearVelocity.X;
            car.Input = new VehicleInput(Throttle: 0.5f, Brake: 0f, Steering: 0f);
            world.Step();

            if (car.Body.Pose.Position.X > 74)
            {
                return;
            }

            Assert.That(car.Body.Pose.Position.Z, Is.GreaterThan(-0.6), "The car is inside of a house.");
            Assert.That(car.Body.LinearVelocity.X, Is.GreaterThan(before - 4f), $"{car.Body.Pose.Position}");
        }

        Assert.Fail($"The car was stopped at {car.Body.Pose.Position}.");
    }

    [Test]
    public void PavedGroundIsFirmAndLawnIsLoose()
    {
        var world = new PhysicsWorld([], [], [], terrain);
        var checkedBlocks = 0;

        foreach (var block in streets.Blocks)
        {
            var place = streets.Origin + block.GetInnerPoint();
            Assert.That(world.TryCastRay(
                place + 100f * Vector3.UnitY, -Vector3.UnitY, maxDistance: 300f, out var hit));
            Assert.That(
                hit.IsLoose,
                Is.EqualTo(block.Style is null or BlockStyle.Villas or BlockStyle.University),
                $"{block.Style} at {place}");
            checkedBlocks += block.Style is null ? 0 : 1;
        }

        Assert.That(checkedBlocks, Is.EqualTo(plan.Blocks.Length));
    }

    private bool IsPark(StreetBlock block) => block.Point is { } point && plan.Blocks[point].IsOpen;

    private static WorldPosition[] GetCorners(Building building) =>
    [
        building.Position + building.GetOffset(-1f, -1f), building.Position + building.GetOffset(1f, -1f),
        building.Position + building.GetOffset(1f, 1f), building.Position + building.GetOffset(-1f, 1f)
    ];

    private static float GetDistanceToStreets(StreetBlock block, Vector3 place)
    {
        var result = float.PositiveInfinity;

        for (var i = 0; i < block.Outline.Length; i++)
        {
            var from = block.Outline[i];
            var edge = block.Outline[(i + 1) % block.Outline.Length] - from;
            var share = Math.Clamp(Vector3.Dot(place - from, edge) / edge.LengthSquared(), 0f, 1f);
            result = MathF.Min(result, ((place - from - edge * share) with { Y = 0f }).Length());
        }

        return result;
    }

    private static bool IsWall(in Building building) =>
        building.Kind is BuildingKind.GardenWall or BuildingKind.YardWall or BuildingKind.Fence;

    private static bool IsInside(in Building building, WorldPosition position, float margin = -0.01f)
    {
        var offset = position - building.Position;
        var ahead = Vector3.Dot(offset, building.Front);
        var halfWidth = building.HalfWidth - building.Taper * (1f - ahead / building.HalfDepth) / 2f;

        return MathF.Abs(ahead) < building.HalfDepth + margin &&
               MathF.Abs(Vector3.Dot(offset, building.Side)) < halfWidth + margin;
    }
}
