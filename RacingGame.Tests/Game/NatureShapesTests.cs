using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;
using RacingGame.Simulation.Nature;

namespace RacingGame.Tests.Game;

public sealed class NatureShapesTests
{
    [Test]
    public void RocksFaceOutwards([Range(0, PlacedNature.VariantCount - 1)] int variant)
    {
        var shape = NatureShapes.Create(NatureKind.Rock, variant);
        var center = shape.Vertices.Aggregate(Vector3.Zero, (sum, vertex) => sum + vertex.Position) /
                     shape.Vertices.Length;

        foreach (var vertex in shape.Vertices)
        {
            Assert.That(Vector3.Dot(vertex.Normal, vertex.Position - center), Is.Positive);
        }
    }

    [Test]
    public void ShapesHaveValidNormalsAndReachIntoTheGround(
        [Values] NatureKind kind,
        [Range(0, PlacedNature.VariantCount - 1)] int variant)
    {
        var shape = NatureShapes.Create(kind, variant);

        Assert.That(shape.Indices, Has.Length.EqualTo(shape.Vertices.Length));
        Assert.That(shape.Vertices.Min(vertex => vertex.Position.Y), Is.Negative);
        Assert.That(shape.Vertices.Max(vertex => vertex.Position.Y), Is.Positive);

        foreach (MeshVertex vertex in shape.Vertices)
        {
            Assert.That(vertex.Normal.Length(), Is.EqualTo(1f).Within(1e-4f));
        }
    }
}
