using NUnit.Framework;
using RacingGame.Simulation.Roads;
using RacingGame.Tuning;

namespace RacingGame.Tests.Game;

public sealed class RoadFileTests
{
    private readonly string shippedPath = DataFolder.GetPath("test-road.json");
    private string path = null!;

    [SetUp]
    public void SetUp()
    {
        path = Path.GetTempFileName();
    }

    [TearDown]
    public void TearDown()
    {
        File.Delete(path);
    }

    [Test]
    public void SavingTheShippedRoadKeepsTheFile()
    {
        RoadFile.Save(path, RoadFile.Load(shippedPath));

        Assert.That(File.ReadAllText(path), Is.EqualTo(File.ReadAllText(shippedPath).ReplaceLineEndings("\n")));
    }

    [TestCase("\"width\": 9", "\"width\": 1", "width of point 0")]
    [TestCase("\"width\": 9", "\"widht\": 9", "widht")]
    [TestCase("\"width\": 9,", "", "width")]
    [TestCase("\"guardrail\"", "\"steel\"", "points[0].left.barrier")]
    [TestCase("\"guardrail\"", "1", "points[0].left.barrier")]
    [TestCase("\"dirt\"", "\"mud\"", "points[0].left.shoulder")]
    [TestCase("\"shoulderWidth\": 1.5,", "", "shoulderWidth")]
    [TestCase("\"points\"", "\"point\"", "point")]
    public void InvalidFilesAreRejectedWithTheirName(string oldText, string newText, string expectedDetail)
    {
        File.WriteAllText(path, File.ReadAllText(shippedPath).Replace(oldText, newText, StringComparison.Ordinal));

        Assert.That(
            () => RoadFile.Load(path),
            Throws.TypeOf<InvalidDataException>()
                .With.Message.Contains(path)
                .And.Message.Contains(expectedDetail));
    }

    [Test]
    public void MeshesCoverTheWholeRoad()
    {
        var road = TestData.Road;
        var meshes = RoadMeshes.Create(road).ToArray();
        var end = road.Samples[^1].Center;

        Assert.That(meshes[0].Origin, Is.EqualTo(road.Samples[0].Center));
        Assert.That(
            meshes[^1].Vertices.Min(vertex => (meshes[^1].Origin + vertex.Position - end).Length()),
            Is.LessThan(RoadProfile.GetSurfaceEdge(road.Samples[^1], isLeft: true) + 0.1f));
        Assert.That(meshes.SelectMany(mesh => mesh.Vertices).All(vertex => float.IsFinite(vertex.Normal.X)));
    }
}
