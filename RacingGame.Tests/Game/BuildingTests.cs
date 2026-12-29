using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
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

    public BuildingTests()
    {
        var track = Track.CreateCanyon().Files.Load();
        plan = track.Streets!;
        streets = new StreetNetwork(plan);
        terrain = TerrainFitting.Fit(track.Terrain, new Road(track.Points), streets);
        blocks = BuildingPlanner.Place(streets, plan.Blocks, terrain, TestData.BuildingSettings);
    }

    [Test]
    public void EveryBlockHasBuildingsThatStayInsideAndApart()
    {
        for (var i = 0; i < blocks.Length; i++)
        {
            var block = streets.Blocks[i];
            var buildings = blocks[i];
            Assert.That(
                buildings, block.Style is null ? Is.Empty : Has.Length.GreaterThan(2), $"Block {i}, {block.Style}");

            for (var j = 0; j < buildings.Length; j++)
            {
                foreach (var corner in GetCorners(buildings[j]))
                {
                    var offset = corner - streets.Origin;
                    Assert.That(block.Contains(offset.X, offset.Z), $"{buildings[j]} is not in its block.");

                    for (var k = 0; k < buildings.Length; k++)
                    {
                        // Garden walls meet at the corners of the block.
                        var areWalls = (buildings[j].Kind, buildings[k].Kind) ==
                                       (BuildingKind.GardenWall, BuildingKind.GardenWall);
                        Assert.That(
                            j == k || areWalls || !IsInside(buildings[k], corner), $"{buildings[j]}, {buildings[k]}");
                    }
                }
            }
        }
    }

    [Test]
    public void NoCourtyardIsATrap()
    {
        // Half the width of a car and a little room.
        const float clearance = 1.3f;
        const float cellSize = 1f;
        // Small pockets between containers do not matter.
        const int maxTrappedCells = 100;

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
                                               IsInside(building, place, clearance));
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
        foreach (var mesh in blocks.SelectMany(BuildingMeshes.Create))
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
    public void PlantsGrowBesideStreetsAndHouses()
    {
        var plants = PlantingPlanner.Place(streets, plan.Blocks, blocks, terrain);
        Assert.That(plants.Count(plant => plant.Kind == NatureKind.Palm), Is.GreaterThan(50));
        Assert.That(plants.Count(plant => plant.Kind == NatureKind.Pine), Is.GreaterThan(50));

        foreach (var plant in plants)
        {
            Assert.That(streets.FindStreet(plant.Position), Is.Null);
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
                hit.IsLoose, Is.EqualTo(block.Style is null or BlockStyle.Villas), $"{block.Style} at {place}");
            checkedBlocks += block.Style is null ? 0 : 1;
        }

        Assert.That(checkedBlocks, Is.EqualTo(plan.Blocks.Length));
    }

    private static WorldPosition[] GetCorners(Building building) =>
    [
        building.Position + building.GetOffset(-1f, -1f), building.Position + building.GetOffset(1f, -1f),
        building.Position + building.GetOffset(1f, 1f), building.Position + building.GetOffset(-1f, 1f)
    ];

    private static bool IsInside(in Building building, WorldPosition position, float margin = -0.01f)
    {
        var offset = position - building.Position;
        return MathF.Abs(Vector3.Dot(offset, building.Side)) < building.HalfWidth + margin &&
               MathF.Abs(Vector3.Dot(offset, building.Front)) < building.HalfDepth + margin;
    }
}
