using NUnit.Framework;
using RacingGame.Rendering;
using RacingGame.Simulation.Streets;

namespace RacingGame.Tests.Game;

public sealed class StreetLooksTests
{
    // Street 0 leads north to a junction with streets to the west, the north and the east.
    private static readonly StreetPoint[] Crossing =
    [
        new StreetPoint(0, 0, 0), new StreetPoint(0, 0, -100), new StreetPoint(-100, 0, -100),
        new StreetPoint(0, 0, -200), new StreetPoint(100, 0, -100)
    ];

    [Test]
    public void ArrowsPointWhereStreetsContinue()
    {
        Assert.That(
            GetArrows(CreateStreet(1, 2), CreateStreet(1, 3), CreateStreet(1, 4)),
            Is.EqualTo(StreetArrows.EndLeft | StreetArrows.EndAhead | StreetArrows.EndRight));
        Assert.That(GetArrows(CreateStreet(1, 2), CreateStreet(3, 1)),
            Is.EqualTo(StreetArrows.EndLeft | StreetArrows.EndAhead));
        Assert.That(GetArrows(CreateStreet(4, 1), CreateStreet(1, 3)),
            Is.EqualTo(StreetArrows.EndAhead | StreetArrows.EndRight));
    }

    [Test]
    public void ArrowsAreTheSameForAStreetInTheOtherDirection()
    {
        var network = new StreetNetwork(new StreetPlan(
            Crossing, [CreateStreet(1, 0), CreateStreet(1, 2), CreateStreet(1, 3)], []));

        Assert.That(
            StreetLooks.GetArrows(network, 0), Is.EqualTo(StreetArrows.StartLeft | StreetArrows.StartAhead));
    }

    [Test]
    public void NoArrowPointsIntoAShortcut()
    {
        Assert.That(
            GetArrows(CreateStreet(1, 2) with { IsShortcut = true }, CreateStreet(1, 3)),
            Is.EqualTo(StreetArrows.EndAhead));
    }

    [Test]
    public void StreetsWithTheSameNameHaveTheSameAsphaltOutsideOfTheHarbor()
    {
        var network = new StreetNetwork(RacingGame.Track.CreateCanyon().Files.Load().Streets!);
        var names = network.Streets.ToArray()
            .Where(street => !street.IsCountryRoad)
            .Select(street => (street.Line.Name, Asphalt: StreetLooks.GetAsphalt(network, street)))
            .ToArray();

        Assert.That(
            names.Where(street => street.Asphalt != StreetAsphalt.Concrete)
                .GroupBy(street => street.Name)
                .All(group => group.Distinct().Count() == 1));

        Assert.That(names, Has.Member(("Kranstraße", StreetAsphalt.Concrete)));

        // Each kind covers a visible part of the city.
        Assert.That(
            Enum.GetValues<StreetAsphalt>().Select(kind => names.Count(street => street.Asphalt == kind)),
            Has.All.GreaterThan(names.Length / 20));
    }

    [Test]
    public void AJunctionContinuesTheSurfaceOfItsWidestStreet()
    {
        var network = new StreetNetwork(new StreetPlan(
            Crossing,
            [
                CreateStreet(0, 1) with { Name = "Lungomare" },
                CreateStreet(1, 2) with { Name = "Via Cromo", Width = 18f },
                CreateStreet(1, 3) with { Name = "Lungomare" }
            ],
            []));
        var looks = network.Streets.ToArray().Select(street => StreetLooks.GetAsphalt(network, street)).ToArray();

        Assume.That(looks[1], Is.Not.EqualTo(looks[0]).And.Not.EqualTo(looks[2]));
        Assert.That(StreetLooks.GetAsphalt(network, network.Junctions[1]), Is.EqualTo(looks[1]));
    }

    private static StreetLine CreateStreet(int start, int end) => new(start, end, 14f, 2f, []);

    /// <returns>The arrows on a street from junction 0 to 1.</returns>
    private static StreetArrows GetArrows(params StreetLine[] others) =>
        StreetLooks.GetArrows(new StreetNetwork(new StreetPlan(Crossing, [CreateStreet(0, 1), .. others], [])), 0);
}
