using NUnit.Framework;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;

namespace RacingGame.Tests.Simulation.Streets;

public sealed class StreetEditingTests
{
    [Test]
    public void AWholeStreetIsRenamedAtOnce()
    {
        var plan = CreatePlan("Kranstraße", "Kranstraße", "Dockweg", "");

        var names = StreetEditing.Rename(plan, street: 1, "Ankerstraße").Streets.Select(street => street.Name);

        Assert.That(names, Is.EqualTo(["Ankerstraße", "Ankerstraße", "Dockweg", ""]));
    }

    [Test]
    public void StreetsWithoutANameDoNotBelongTogether()
    {
        var plan = CreatePlan("", "", "Dockweg");

        var names = StreetEditing.Rename(plan, street: 0, "Ankerstraße").Streets.Select(street => street.Name);

        Assert.That(names, Is.EqualTo(["Ankerstraße", "", "Dockweg"]));
    }

    [Test]
    public void BendsOfACountryRoadPassOnTheirSides()
    {
        var side = new RoadSide(RoadShoulder.Gravel, ShoulderWidth: 3f, RoadBarrier.Guardrail, SlopeWidth: 10f);
        var country = new CountryProfile(BankDegrees: 2f, side, side);
        var line = new StreetLine(0, 1, 10f, 3f, [new StreetPoint(50, 0, 5, country)]);
        var plan = new StreetPlan([new StreetPoint(0, 0, 0), new StreetPoint(100, 0, 0)], [line], []);

        foreach (var bend in (int[])[0, 1])
        {
            var changed = StreetEditing.InsertBend(plan, street: 0, bend, new StreetPoint(20, 0, 5));
            Assert.That(changed.Streets[0].Points, Has.All.Matches<StreetPoint>(point => point.Country == country));
        }

        Assert.That(StreetEditing.Split(plan, street: 0, bend: 0).Junctions[2].Country, Is.Null);
    }

    private static StreetPlan CreatePlan(params string[] names) => new(
        [], [.. names.Select((name, index) => new StreetLine(index, index + 1, 10f, 2f, [], name))], []);
}
