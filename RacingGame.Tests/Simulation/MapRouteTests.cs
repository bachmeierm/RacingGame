using NUnit.Framework;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Streets;

namespace RacingGame.Tests.Simulation;

public sealed class MapRouteTests
{
    // A square with one street on each side. Every street has two ways, forward and back.
    private static readonly RoadMap Map = new(new StreetNetwork(new StreetPlan(
        [
            new StreetPoint(0, 0, 0),
            new StreetPoint(200, 0, 0),
            new StreetPoint(200, 0, 200),
            new StreetPoint(0, 0, 200)
        ],
        [
            new StreetLine(0, 1, 10f, 2f, []),
            new StreetLine(1, 2, 10f, 2f, []),
            new StreetLine(2, 3, 10f, 2f, []),
            new StreetLine(3, 0, 10f, 2f, [])
        ],
        [])));

    [Test]
    public void ARouteVisitsItsTargetsInOrder()
    {
        var route = new MapRoute(Map);

        route.Start(new MapPlace(0, 50), new MapPlace(2, 80));
        route.Continue(new MapPlace(4, 20));

        Assert.That(route.Legs.ToArray(), Is.EqualTo([
            new RouteLeg(0, 50, Map.Ways[0].SampleCount - 1),
            new RouteLeg(2, 0, 80),
            new RouteLeg(2, 80, Map.Ways[2].SampleCount - 1),
            new RouteLeg(4, 0, 20)
        ]));
    }

    [Test]
    public void ADriverInTheWrongDirectionTurnsAround()
    {
        var route = new MapRoute(Map);
        var start = new MapPlace(0, 50);

        route.Start(Map.GetOpposite(start), new MapPlace(0, 90));

        Assert.That(route.Legs.ToArray(), Is.EqualTo([new RouteLeg(0, 50, 90)]));
    }

    [Test]
    public void ATargetBehindTheDriverIsReachedByTurningAround()
    {
        var route = new MapRoute(Map);

        route.Start(new MapPlace(0, 50), new MapPlace(0, 20));

        // Turning around at once is not possible for a target on the other lane, so the route goes around the block.
        Assert.That(route.Legs[^1], Is.EqualTo(new RouteLeg(0, 0, 20)));
        Assert.That(route.Legs.Length, Is.GreaterThan(1));
    }

    [Test]
    public void FindingARouteDoesNotAllocate()
    {
        var route = new MapRoute(Map);
        route.Start(new MapPlace(0, 50), new MapPlace(4, 20));
        var allocated = Allocations.StartMeasuring();

        route.Start(new MapPlace(0, 50), new MapPlace(4, 20));
        route.Continue(new MapPlace(6, 10));

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
    }
}
