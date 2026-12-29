using NUnit.Framework;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;

namespace RacingGame.Tests.Simulation.Nature;

public sealed class PlacedNatureTests
{
    private readonly RoadClearance clearance = new(TestData.Road, TestData.Terrain);

    [Test]
    public void TheClearanceIsTheDistanceToTheClosestBarrier()
    {
        var random = new Random(1);
        var measured = 0;

        for (var i = 0; i < 300; i++)
        {
            ref readonly var start = ref TestData.Road.Samples[random.Next(TestData.Road.Samples.Length)];
            var place = start.Center + start.Right * (random.NextSingle() * 60f - 30f);
            var expected = double.PositiveInfinity;

            foreach (ref readonly var sample in TestData.Road.Samples)
            {
                var (x, z) = (place.X - sample.Center.X, place.Z - sample.Center.Z);
                var isLeft = x * sample.Right.X + z * sample.Right.Z < 0;
                expected = Math.Min(
                    expected, Math.Sqrt(x * x + z * z) - RoadProfile.GetReach(sample, isLeft));
            }

            var actual = clearance.Get(place.X, place.Z);

            if (expected < 0)
            {
                Assert.That(actual, Is.LessThan(0.5f), place.ToString());
            }
            else if (float.IsFinite(actual))
            {
                measured++;

                // Each grid point only knows the sample that is closest to itself.
                Assert.That(actual, Is.EqualTo(expected).Within(0.5), place.ToString());
            }
            else
            {
                Assert.That(expected, Is.GreaterThan(RoadClearance.MaxDistance - 2f), place.ToString());
            }
        }

        Assert.That(measured, Is.GreaterThan(100));
    }

    [Test]
    public void NothingStandsOnTheRoadOrOutsideOfTheTerrain([Values] NatureKind kind)
    {
        ref readonly var sample = ref TestData.Road.Samples[60];
        var beside = sample.Center + sample.Right * 25f;
        NatureObject[] objects =
        [
            new(kind, (float)sample.Center.X, (float)sample.Center.Z, Yaw: 0f, Scale: 1f),
            new(kind, X: 1e6f, Z: 0f, Yaw: 0f, Scale: 1f),
            new(kind, (float)beside.X, (float)beside.Z, Yaw: 0f, Scale: 1f)
        ];

        var placed = PlacedNature.Place(objects, clearance, TestData.Terrain);

        Assert.That(placed, Has.Length.EqualTo(1));
        Assert.That(placed[0].Position.X, Is.EqualTo(beside.X).Within(0.001));
        Assert.That(placed[0].Variant, Is.InRange(0, PlacedNature.VariantCount - 1));
    }

    [Test]
    public void TreesStandOnTheGroundAndRocksSinkIntoSlopes()
    {
        // Rises by 1 m for each meter along X.
        var slope = new HeightField(0, 0, 3, 3, [0f, 2f, 4f, 0f, 2f, 4f, 0f, 2f, 4f]);
        NatureObject[] objects = [new(NatureKind.Pine, 2f, 2f, 0f, 1f), new(NatureKind.Rock, 2f, 2f, 0f, 1f)];
        var placed = PlacedNature.Place(objects, new RoadClearance(CreateDistantRoad(), slope), slope);

        Assert.That(placed[0].Position.Y, Is.EqualTo(2).Within(0.001));
        Assert.That(placed[1].Position.Y, Is.EqualTo(1.4).Within(0.001));
    }

    private static Road CreateDistantRoad()
    {
        var side = new RoadSide(RoadShoulder.Gravel, ShoulderWidth: 1f, RoadBarrier.None, SlopeWidth: 10f);
        var start = new RoadPoint(5000, 0, 5000, Width: 8f, BankDegrees: 0f, side, side);
        return new Road([start, start with { Z = 5100 }]);
    }
}
