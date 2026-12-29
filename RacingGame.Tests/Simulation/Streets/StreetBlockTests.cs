using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Streets;

namespace RacingGame.Tests.Simulation.Streets;

public sealed class StreetBlockTests
{
    // A square that is cut into two blocks, with a dead end inside of the right one and another one outside.
    private static readonly StreetPlan Plan = new(
        [
            new StreetPoint(0, 5, 0),
            new StreetPoint(200, 5, 0),
            new StreetPoint(200, 5, -200),
            new StreetPoint(0, 5, -200),
            new StreetPoint(100, 5, 0),
            new StreetPoint(100, 5, -200),
            new StreetPoint(120, 5, -70),
            new StreetPoint(-80, 5, 30)
        ],
        [
            CreateStreet(0, 4),
            CreateStreet(4, 1),
            CreateStreet(1, 2),
            CreateStreet(2, 5),
            CreateStreet(5, 3),
            CreateStreet(3, 0),
            CreateStreet(4, 5),
            CreateStreet(1, 6),
            CreateStreet(0, 7)
        ],
        [new BlockPoint(50, -100, BlockStyle.Harbor), new BlockPoint(60, -90, BlockStyle.Neon)]);

    [Test]
    public void EveryAreaBetweenStreetsIsABlock()
    {
        var network = new StreetNetwork(Plan);
        Assert.That(network.Blocks.Length, Is.EqualTo(2));

        var left = FindBlock(network, 50, -100)!;
        var right = FindBlock(network, 120, -150)!;
        Assert.That(left, Is.Not.SameAs(right));
        Assert.That(FindBlock(network, 100, -100), Is.Null, "Streets do not belong to blocks.");
        Assert.That(FindBlock(network, -50, -100), Is.Null);
        Assert.That(FindBlock(network, 160, -35), Is.Null, "This is on the dead end.");

        // The first point counts, and only for the block that it is in.
        Assert.That(left.Point, Is.EqualTo(0));
        Assert.That(right.Point, Is.Null);

        // Half of the lanes, the curb and the sidewalk are missing at every side.
        Assert.That(left.Outline.Min(point => point.X), Is.EqualTo(7.08f).Within(0.01f));
        Assert.That(left.Outline.Max(point => point.X), Is.EqualTo(92.92f).Within(0.01f));
        Assert.That(left.Outline.Min(point => point.Z), Is.EqualTo(-192.92f).Within(0.01f));
    }

    [Test]
    public void TheInnerPointLiesInTheBlock()
    {
        var network = new StreetNetwork(Plan);

        foreach (var block in network.Blocks)
        {
            var point = block.GetInnerPoint();
            Assert.That(block.Contains(point.X, point.Z));
        }

        // The center of its outline is outside.
        var angled = new StreetBlock(
            [
                new Vector3(0, 0, 0), new Vector3(100, 0, 0), new Vector3(100, 0, -10), new Vector3(10, 0, -10),
                new Vector3(10, 0, -100), new Vector3(0, 0, -100)
            ],
            Point: null);
        var inner = angled.GetInnerPoint();
        Assert.That(angled.Contains(inner.X, inner.Z));
    }

    [Test]
    public void EditedPlansKeepTheirMeaning()
    {
        // Without the street between the blocks, both of its ends are still used by others.
        var merged = StreetEditing.RemoveStreet(Plan, 6);
        Assert.That(merged.Junctions, Is.EqualTo(Plan.Junctions));
        Assert.That(new StreetNetwork(merged).Blocks.Length, Is.EqualTo(1));

        // The dead end disappears together with its street, the numbers behind it move up.
        var shorter = StreetEditing.RemoveStreet(Plan, 7);
        Assert.That(shorter.Junctions, Has.Length.EqualTo(7));
        Assert.That(GetEnds(shorter)[^1], Is.EqualTo((Plan.Junctions[0], Plan.Junctions[7])));

        var withoutCorner = StreetEditing.RemoveJunction(Plan, 2);
        Assert.That(withoutCorner.Streets, Has.Length.EqualTo(7));
        Assert.That(GetEnds(withoutCorner), Is.EqualTo(GetEnds(Plan).Where((_, i) => i is not (2 or 3))));

        // The first junction belongs to the road outside.
        var oneStreet = Plan with { Streets = [Plan.Streets[2]] };
        Assert.That(StreetEditing.RemoveStreet(oneStreet, 0).Junctions, Is.EqualTo(Plan.Junctions[..1]));
    }

    [Test]
    public void ASplitStreetHasAJunctionInsteadOfTheBend()
    {
        StreetPoint[] bends = [new(40, 5, 10), new(50, 5, 15), new(60, 5, 10)];
        var plan = StreetEditing.SetStreet(Plan, 0, Plan.Streets[0] with { Points = bends });
        var split = StreetEditing.Split(plan, street: 0, bend: 1);

        Assert.That(split.Junctions[^1], Is.EqualTo(bends[1]));
        Assert.That(GetEnds(split)[0], Is.EqualTo((Plan.Junctions[0], bends[1])));
        Assert.That(GetEnds(split)[^1], Is.EqualTo((bends[1], Plan.Junctions[4])));
        Assert.That(split.Streets[0].Points, Is.EqualTo(bends[..1]));
        Assert.That(split.Streets[^1].Points, Is.EqualTo(bends[2..]));
    }

    private static StreetLine CreateStreet(int start, int end) => new(start, end, Width: 10f, SidewalkWidth: 2f, []);

    private static (StreetPoint Start, StreetPoint End)[] GetEnds(StreetPlan plan) =>
        [.. plan.Streets.Select(street => (plan.Junctions[street.Start], plan.Junctions[street.End]))];

    private static StreetBlock? FindBlock(StreetNetwork network, double x, double z)
    {
        var offset = new WorldPosition(x, 0, z) - network.Origin;
        return network.Blocks.ToArray().SingleOrDefault(block => block.Contains(offset.X, offset.Z));
    }
}
