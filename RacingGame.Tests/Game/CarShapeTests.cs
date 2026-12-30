using System.Numerics;
using NUnit.Framework;
using RacingGame.Cars;
using RacingGame.Hud;
using RacingGame.Rendering;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Streets;

namespace RacingGame.Tests.Game;

public sealed class CarShapeTests
{
    private static readonly CarDesign[] Designs =
    [
        CarDesigns.Player, CarDesigns.Rival, CarDesigns.Traffic, CarDesigns.Patrol, CarDesigns.Suv
    ];

    [Test]
    public void ThePaintFacesOutwards([Values(0, 1, 2, 3, 4)] int design)
    {
        var shape = CarBodyShape.Create(Designs[design]);
        var (area, turnedArea) = (0f, 0f);
        var (outwards, inwards) = (0f, 0f);

        foreach (var (a, b, c) in GetTriangles(shape))
        {
            // Twice the area, in the direction of the visible side.
            var front = Vector3.Cross(b.Position - a.Position, c.Position - a.Position);
            area += front.Length();
            turnedArea += Vector3.Dot(front, a.Normal + b.Normal + c.Normal) < 0f ? front.Length() : 0f;

            if (a.Paint == 1f)
            {
                // The axis through the car at the height of its wheels.
                var center = (a.Position + b.Position + c.Position) / 3f;
                var isOutwards = Vector3.Dot(front, center - new Vector3(0f, -0.2f, center.Z * 0.9f)) > 0f;
                outwards += isOutwards ? front.Length() : 0f;
                inwards += isOutwards ? 0f : front.Length();
            }
        }

        // Slivers at the abrupt edges of the wheel arches may be shaded from the wrong side.
        Assert.That(turnedArea, Is.LessThan(0.01f * area));

        // Only the inner sides of details like mirrors face the car.
        Assert.That(outwards, Is.GreaterThan(20f * inwards));
    }

    [Test]
    public void TheBodyIsSymmetricAndHasItsSize([Values(0, 1, 2, 3, 4)] int design)
    {
        var positions = CarBodyShape.Create(Designs[design]).Vertices.Select(vertex => vertex.Position).ToArray();
        var halfSize = Designs[design].BodySize / 2f;

        Assert.That(positions.Max(position => position.X), Is.EqualTo(-positions.Min(position => position.X)));
        Assert.That(positions.Max(position => position.X), Is.InRange(halfSize.X, halfSize.X + 0.15f));
        Assert.That(positions.Max(position => position.Z), Is.InRange(halfSize.Z, halfSize.Z + 0.1f));
        Assert.That(positions.Min(position => position.Z), Is.InRange(-halfSize.Z - 0.1f, -halfSize.Z));
        Assert.That(positions.Min(position => position.Y), Is.InRange(-halfSize.Y, -halfSize.Y + 0.1f));
    }

    [Test]
    public void NormalsAreNormalizedAndEveryBodyHasLamps()
    {
        CarShape[] bodies = [.. Designs.Select(CarBodyShape.Create)];

        foreach (var vertex in bodies.Append(WheelShape.Create(RimDesign.Stock)).SelectMany(shape => shape.Vertices))
        {
            Assert.That(vertex.Normal.Length(), Is.EqualTo(1f).Within(0.001f));
        }

        foreach (var body in bodies)
        {
            Assert.That(
                body.Vertices.Where(vertex => vertex.Lamp == CarLamp.Headlamp).Select(vertex => vertex.Position.Z),
                Is.Not.Empty.And.All.LessThan(-1.5f));
            Assert.That(
                body.Vertices.Where(vertex => vertex.Lamp == CarLamp.Taillamp).Select(vertex => vertex.Position.Z),
                Is.Not.Empty.And.All.GreaterThan(1.5f));
        }
    }

    [Test]
    public void AClosedHoodFillsTheOpeningOfTheBody()
    {
        var whole = GetPaintedTopArea(CarBodyShape.Create(CarDesigns.Player));
        var body = GetPaintedTopArea(PlayerCarParts.CreateBody());
        var hood = GetPaintedTopArea(PlayerCarParts.CreateHood(0));

        Assert.That(hood, Is.GreaterThan(1f));
        Assert.That(body + hood, Is.EqualTo(whole).Within(0.001f));

        // The parts below it end below it.
        CarShape[] parts = [EngineShape.CreateEngine(isTuned: true), EngineShape.CreateTurbo()];

        foreach (var position in parts.SelectMany(part => part.Vertices).Select(vertex => vertex.Position))
        {
            Assert.That(
                position.Y,
                Is.LessThan(CarBodyShape.GetHoodHeight(CarDesigns.Player, position.X, position.Z) - 0.012f),
                position.ToString());
        }

        static float GetPaintedTopArea(CarShape shape) => GetTriangles(shape)
            .Where(corners => corners.A.Paint == 1f && corners.A.Position.Z < CarDesigns.Player.Roof.Start)
            .Sum(corners => Vector3.Cross(
                corners.B.Position - corners.A.Position, corners.C.Position - corners.A.Position).Y / 2f);
    }

    [Test]
    public void EveryPriceBelongsToAPartOfTheCar()
    {
        var catalog = TestData.StyleCatalog;
        catalog.Validate();

        Assert.That(catalog.GetVariantCount(StylePart.Rims), Is.EqualTo(PlayerCarParts.Rims.Length));
        Assert.That(catalog.GetVariantCount(StylePart.Spoiler), Is.EqualTo(PlayerCarParts.SpoilerCount));
        Assert.That(catalog.GetVariantCount(StylePart.Hood), Is.EqualTo(PlayerCarParts.HoodCount));
        Assert.That(catalog.GetVariantCount(StylePart.Underglow), Is.EqualTo(PlayerCarParts.UnderglowColors.Length));

        foreach (var part in Enum.GetValues<StylePart>())
        {
            var names = Enumerable.Range(0, catalog.GetVariantCount(part)).Select(index => StyleNames.Get(part, index));
            Assert.That(names, Is.Unique);
        }
    }

    [Test]
    public void ThePartsOfThePlayerFaceOutwards()
    {
        CarShape[] shapes =
        [
            PlayerCarParts.CreateBody(),
            .. Enumerable.Range(0, PlayerCarParts.HoodCount).Select(PlayerCarParts.CreateHood),
            .. Enumerable.Range(1, PlayerCarParts.SpoilerCount - 1).Select(PlayerCarParts.CreateSpoiler),
            .. PlayerCarParts.Rims.Select(WheelShape.Create),
            EngineShape.CreateEngine(isTuned: false), EngineShape.CreateEngine(isTuned: true),
            EngineShape.CreateTurbo(), PlayerCarParts.CreateUnderglow()
        ];

        for (var i = 0; i < shapes.Length; i++)
        {
            var (area, turnedArea) = (0f, 0f);

            foreach (var (a, b, c) in GetTriangles(shapes[i]))
            {
                var front = Vector3.Cross(b.Position - a.Position, c.Position - a.Position);
                area += front.Length();
                turnedArea += Vector3.Dot(front, a.Normal + b.Normal + c.Normal) < 0f ? front.Length() : 0f;
                Assert.That(a.Normal.Length(), Is.EqualTo(1f).Within(0.001f));
            }

            Assert.That(turnedArea, Is.LessThan(0.01f * area), $"Shape {i}");
        }
    }

    [Test]
    public void ThePaintCoversAllColors()
    {
        var red = PaintColor.GetColor(new CarStyle(0f, 1f, 1f, IsMatte: false, 0, 0, 0, 0));
        var green = PaintColor.GetColor(new CarStyle(1f / 3f, 1f, 1f, IsMatte: false, 0, 0, 0, 0));
        var white = PaintColor.GetColor(new CarStyle(0.5f, 0f, 1f, IsMatte: false, 0, 0, 0, 0));
        var black = PaintColor.GetColor(new CarStyle(0.5f, 1f, 0f, IsMatte: false, 0, 0, 0, 0));

        Assert.That(red.X, Is.GreaterThan(0.5f));
        Assert.That(red.Y + red.Z, Is.LessThan(0.001f));
        Assert.That(green.Y, Is.GreaterThan(0.5f));
        Assert.That(green.X + green.Z, Is.LessThan(0.001f));
        Assert.That(white.X, Is.EqualTo(white.Z).And.GreaterThan(0.5f));
        Assert.That(black, Is.EqualTo(Vector3.Zero));
    }

    [Test]
    public void OnlyTheLastTrianglesAreWindows()
    {
        foreach (var shape in Designs.Select(CarBodyShape.Create))
        {
            var colors = shape.Indices.Select(index => shape.Vertices[index].Color).ToArray();
            var solidCount = shape.Indices.Length - shape.GlassIndexCount;

            Assert.That(shape.GlassIndexCount, Is.Positive);
            Assert.That(colors[solidCount..], Is.All.EqualTo(CarMaterial.Glass.Color));
            Assert.That(colors[..solidCount], Has.None.EqualTo(CarMaterial.Glass.Color));
        }
    }

    [Test]
    public void ThePaintMirrorsTheStreetOnlyInTheCity()
    {
        var streets = new StreetNetwork(Track.CreateCanyon().Files.Load().Streets!);
        var surroundings = new StreetSurroundings(streets);
        var corners = streets.Blocks.ToArray()
            .Where(block => block.Style != null)
            .SelectMany(block => block.Outline.ToArray())
            .ToArray();
        var middle = corners.Aggregate(Vector3.Zero, (sum, corner) => sum + corner) / corners.Length;

        Assert.That(surroundings.Get(streets.Origin + middle), Is.EqualTo(1f));
        Assert.That(surroundings.Get(streets.Origin + middle + new Vector3(0f, 0f, 5000f)), Is.Zero);
        Assert.That(new StreetSurroundings(null).Get(streets.Origin), Is.Zero);
    }

    [Test]
    public void ACurveMeetsItsPointsAndNeverLeavesTheirRange()
    {
        var curve = new Curve((-2f, 0f), (-1f, 1f), (0f, 1f), (0.5f, 0.2f), (2f, 0.4f));

        Assert.That(curve.Get(-3f), Is.Zero);
        Assert.That(curve.Get(-1f), Is.EqualTo(1f));
        Assert.That(curve.Get(0.5f), Is.EqualTo(0.2f).Within(1e-6f));
        Assert.That(curve.Get(3f), Is.EqualTo(0.4f));

        for (var z = -2f; z <= 2f; z += 0.01f)
        {
            Assert.That(curve.Get(z), Is.InRange(-1e-5f, 1.00001f));
        }
    }

    private static IEnumerable<(CarVertex A, CarVertex B, CarVertex C)> GetTriangles(CarShape shape) =>
        shape.Indices.Chunk(3).Select(
            corners => (shape.Vertices[corners[0]], shape.Vertices[corners[1]], shape.Vertices[corners[2]]));
}
