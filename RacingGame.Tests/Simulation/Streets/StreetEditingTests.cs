using NUnit.Framework;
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

    private static StreetPlan CreatePlan(params string[] names) => new(
        [], [.. names.Select((name, index) => new StreetLine(index, index + 1, 10f, 2f, [], name))], []);
}
