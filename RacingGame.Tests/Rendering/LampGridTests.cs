using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;

namespace RacingGame.Tests.Rendering;

public sealed class LampGridTests
{
    [Test]
    public void EveryPlaceKnowsAllLampsThatReachIt()
    {
        var random = new Random(3);
        var lamps = Enumerable.Range(0, 300).Select(_ => new SpotLight(
            new Vector3(random.NextSingle() * 900f - 450f, 5f, random.NextSingle() * 500f - 100f),
            -Vector3.UnitY,
            Vector3.One,
            Range: 5f + random.NextSingle() * 40f,
            OuterCosine: 0f,
            InnerCosine: 1f)).ToArray();
        var grid = LampGrid.Create(lamps);

        for (var i = 0; i < 5000; i++)
        {
            var place = new Vector2(random.NextSingle() * 1100f - 550f, random.NextSingle() * 700f - 200f);
            var cell = (place - grid.Origin) / LampGrid.CellSize;
            var isInside = cell.X >= 0f && cell.Y >= 0f && cell.X < grid.Columns && cell.Y < grid.Rows;
            var known = isInside ? grid.Cells[(int)cell.Y * grid.Columns + (int)cell.X] : default;
            var numbers = grid.Indices.AsSpan((int)known.First, (int)known.Count).ToArray();

            for (var j = 0; j < lamps.Length; j++)
            {
                var center = new Vector2(lamps[j].Position.X, lamps[j].Position.Z);
                var isKnown = numbers.Contains((uint)j);
                Assert.That(isKnown || Vector2.Distance(center, place) >= lamps[j].Range);

                // A cell must not contain lamps that cannot reach any place in it.
                Assert.That(!isKnown || Vector2.Distance(center, place) < lamps[j].Range + LampGrid.CellSize * 1.5f);
            }
        }
    }

    [Test]
    public void WithoutLampsThereAreNoCells()
    {
        var grid = LampGrid.Create([]);

        Assert.That((grid.Columns, grid.Rows), Is.EqualTo((0, 0)));
    }
}
