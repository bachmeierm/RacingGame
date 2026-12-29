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
    public void LampsAreOnlyKnownWhereTheirConeShines()
    {
        var random = new Random(5);
        var lamps = Enumerable.Range(0, 60).Select(_ => new SpotLight(
            new Vector3(random.NextSingle() * 90f, random.NextSingle() * 20f, random.NextSingle() * 90f),
            Vector3.Normalize(new Vector3(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f, 0.6f)),
            Vector3.One,
            Range: 10f + random.NextSingle() * 30f,
            OuterCosine: random.NextSingle() * 1.2f - 0.3f,
            InnerCosine: 1f)).ToArray();
        var grid = LampGrid.Create(lamps);
        var litCells = new HashSet<(int Cell, uint Lamp)>();

        for (var i = 0u; i < lamps.Length; i++)
        {
            var lamp = lamps[i];

            for (var j = 0; j < 20_000; j++)
            {
                var offset = new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()) * 2f;
                offset = (offset - Vector3.One) * lamp.Range;
                var distance = offset.Length();

                if (distance < lamp.Range && Vector3.Dot(offset, lamp.Direction) > lamp.OuterCosine * distance)
                {
                    var place = lamp.Position + offset;
                    var cell = (new Vector2(place.X, place.Z) - grid.Origin) / LampGrid.CellSize;
                    litCells.Add(((int)cell.Y * grid.Columns + (int)cell.X, i));
                }
            }
        }

        foreach (var (cell, lamp) in litCells)
        {
            var known = grid.Cells[cell];
            Assert.That(grid.Indices.AsSpan((int)known.First, (int)known.Count).Contains(lamp));
        }

        // Without the cones, it would be 1.8 times as many.
        Assert.That(grid.Indices, Has.Length.LessThan(litCells.Count * 1.4f));
    }

    [Test]
    public void WithoutLampsThereAreNoCells()
    {
        var grid = LampGrid.Create([]);

        Assert.That((grid.Columns, grid.Rows), Is.EqualTo((0, 0)));
    }
}
