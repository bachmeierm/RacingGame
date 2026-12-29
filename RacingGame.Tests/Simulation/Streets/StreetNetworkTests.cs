using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;

namespace RacingGame.Tests.Simulation.Streets;

public sealed class StreetNetworkTests
{
    // Crossings and T-junctions with skewed angles, slopes, a curve, a bend with two streets and a dead end.
    private static readonly StreetPlan Plan = new(
        [
            new StreetPoint(500, 20, -300),
            new StreetPoint(620, 24, -310),
            new StreetPoint(490, 14, -420),
            new StreetPoint(380, 20, -280),
            new StreetPoint(530, 17, -180),
            new StreetPoint(640, 18, -430)
        ],
        [
            new StreetLine(0, 1, 12f, 3f, []),
            new StreetLine(2, 0, 8f, 1.5f, []),
            new StreetLine(0, 3, 22f, 6f, []),
            new StreetLine(0, 4, 7f, 1f, []),
            new StreetLine(1, 5, 12f, 3f, [new StreetPoint(670, 22, -370)]),
            new StreetLine(5, 2, 10f, 2f, [])
        ],
        []);

    [Test]
    public void EveryStreetAndJunctionIsClosedAndLevelAcross()
    {
        var network = new StreetNetwork(Plan);
        var world = new PhysicsWorld([], [], [network.CreateCollision()]);

        foreach (var street in network.Streets)
        {
            // Beyond both ends, the lanes continue on the junctions.
            foreach (ref readonly var sample in street.Road.Samples)
            {
                for (var across = -0.49f; across <= 0.49f; across += 0.07f)
                {
                    AssertGround(world, sample.Center + sample.Right * (across * sample.Width), sample.Center.Y, 0.08f);
                }
            }
        }

        foreach (var junction in network.Junctions)
        {
            foreach (var point in junction.Corners.SelectMany(corner => corner))
            {
                for (var share = 0f; share < 1f; share += 0.05f)
                {
                    var position = network.Origin + Vector3.Lerp(junction.Center, point.Position, share);
                    AssertGround(world, position, (network.Origin + junction.Center).Y, 0.001f);
                }

                // The sidewalk next to it.
                var sidewalk = network.Origin + point.Position + point.Outwards * (0.1f + point.SidewalkWidth / 2f);
                AssertGround(world, sidewalk, (network.Origin + junction.Center).Y + CurbPoint.CurbHeight, 0.001f);
            }
        }
    }

    [Test]
    public void TheArmsOfAJunctionAreInOrderAndMeetItsCorners()
    {
        var network = new StreetNetwork(Plan);
        var crossing = network.Junctions[0];

        Assert.That(crossing.Arms.Select(arm => arm.Street), Is.EqualTo((int[])[2, 3, 0, 1]));
        Assert.That(network.Junctions[3].Corners, Is.Empty);

        foreach (var junction in network.Junctions)
        {
            foreach (var corner in junction.Corners)
            {
                Assert.That(corner.Length, Is.GreaterThanOrEqualTo(3));

                foreach (var point in corner)
                {
                    Assert.That(point.Outwards.Length(), Is.EqualTo(1f).Within(0.001f));
                    Assert.That(Vector3.Dot(point.Outwards, point.Position - junction.Center), Is.Positive);
                }
            }
        }
    }

    [Test]
    public void TheTerrainLiesBelowEveryStreetAndJunction()
    {
        var network = new StreetNetwork(Plan);
        var random = new Random(1);
        var rough = new HeightField(
            300, -520, 220, 220, [.. Enumerable.Range(0, 220 * 220).Select(_ => 10f + 20f * random.NextSingle())]);
        var road = new Road(
        [
            CreateRoadPoint(z: -500), CreateRoadPoint(z: -480)
        ]);
        var terrain = TerrainFitting.Fit(rough, road, network);
        var checkedPoints = 0;

        foreach (var junction in network.Junctions)
        {
            foreach (var point in junction.Corners.SelectMany(corner => corner))
            {
                for (var share = 0f; share <= 1f; share += 0.1f)
                {
                    var offset = Vector3.Lerp(junction.Center, point.GetCorner(2), share);
                    AssertBelow(network.Origin + offset with { Y = junction.Center.Y });
                }
            }
        }

        foreach (var street in network.Streets)
        {
            foreach (ref readonly var sample in street.Road.Samples)
            {
                AssertBelow(sample.Center);
                AssertBelow(sample.Center + sample.Right * (sample.Width / 2f + sample.RightSide.ShoulderWidth));
            }
        }

        Assert.That(checkedPoints, Is.GreaterThan(500));

        void AssertBelow(WorldPosition position)
        {
            Assert.That(terrain.TryGetHeight(position.X, position.Z, out var height));
            Assert.That(height, Is.InRange(position.Y - 0.8, position.Y));
            checkedPoints++;
        }
    }

    [TestCase(0, 0)]
    [TestCase(0, 9)]
    public void StreetsMustConnectTwoExistingJunctions(int start, int end) =>
        AssertInvalid(Plan with { Streets = [new StreetLine(start, end, 10f, 2f, [])] });

    [Test]
    public void ImpossiblePlansAreRejected()
    {
        var line = Plan.Streets[0];
        AssertInvalid(Plan with { Streets = [line with { Width = float.NaN }] });
        AssertInvalid(Plan with { Streets = [line with { SidewalkWidth = 20f }] });

        // Two streets in nearly the same direction, and two junctions almost at the same place.
        AssertInvalid(new StreetPlan(
            [default, new StreetPoint(100, 0, 0), new StreetPoint(100, 0, 20)],
            [new StreetLine(0, 1, 10f, 2f, []), new StreetLine(0, 2, 10f, 2f, [])],
            []));
        AssertInvalid(new StreetPlan(
            [default, new StreetPoint(12, 0, 0)], [new StreetLine(0, 1, 10f, 2f, [])], []));
    }

    [Test]
    public void ACountryRoadHasShouldersAndRailsAndJoinsTheCity()
    {
        var network = new StreetNetwork(Plan with { Streets = CreateCountryRoad(RoadBarrier.Guardrail) });
        Assert.That(network.Streets[4].IsCountryRoad);
        Assert.That(network.Streets[0].IsCountryRoad, Is.False);

        var world = new PhysicsWorld([], [], [network.CreateCollision()]);
        var sample = network.Streets[4].Road.Samples[30];
        AssertGround(world, sample.Center + sample.Right * 7f, sample.Center.Y, 0.3f);
        AssertGround(
            world, sample.Center + sample.Right * 9.1f, sample.Center.Y + RoadProfile.GuardrailHeight, 0.3f);

        foreach (var end in (RoadSample[])[network.Streets[4].Road.Samples[0], network.Streets[4].Road.Samples[^1]])
        {
            AssertGround(world, end.Center + end.Forward * 0.1f, end.Center.Y, 0.08f);
            AssertGround(world, end.Center + end.Forward * -0.1f, end.Center.Y, 0.08f);
        }
    }

    [Test]
    public void ACountryRoadNeedsAllPointsAndFixedRails()
    {
        AssertInvalid(Plan with { Streets = CreateCountryRoad(RoadBarrier.BreakableGuardrail) });

        var streets = CreateCountryRoad(RoadBarrier.None);
        streets[4] = streets[4] with { Points = [streets[4].Points[0], new StreetPoint(665, 20, -395)] };
        AssertInvalid(Plan with { Streets = streets });
    }

    /// <summary>Turns the street with the curve into a country road.</summary>
    private static StreetLine[] CreateCountryRoad(RoadBarrier barrier)
    {
        var side = new RoadSide(RoadShoulder.Gravel, ShoulderWidth: 3f, barrier, SlopeWidth: 10f);
        var streets = Plan.Streets.ToArray();
        streets[4] = streets[4] with
        {
            Points = [streets[4].Points[0] with { Country = new CountryProfile(BankDegrees: 0f, side, side) }]
        };

        return streets;
    }

    private static RoadPoint CreateRoadPoint(double z)
    {
        var side = new RoadSide(RoadShoulder.Hatched, 0f, RoadBarrier.None, SlopeWidth: 1f);
        return new RoadPoint(320, 15, z, 6f, 0f, side, side);
    }

    private static void AssertInvalid(StreetPlan plan) =>
        Assert.That(() => new StreetNetwork(plan), Throws.ArgumentException);

    private static void AssertGround(PhysicsWorld world, WorldPosition position, double height, float tolerance)
    {
        Assert.That(
            world.TryCastRay(position + Vector3.UnitY * 2f, -Vector3.UnitY, maxDistance: 5f, out var hit),
            $"There is no ground at {position}.");
        Assert.That(position.Y + 2 - hit.Distance, Is.EqualTo(height).Within(tolerance), position.ToString());
    }
}
