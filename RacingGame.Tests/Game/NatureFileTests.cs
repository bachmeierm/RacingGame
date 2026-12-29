using NUnit.Framework;
using RacingGame.Simulation.Nature;

namespace RacingGame.Tests.Game;

public sealed class NatureFileTests
{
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
    public void SavedObjectsAreLoadedUnchanged()
    {
        NatureObject[] objects =
        [
            new(NatureKind.Pine, 1.5f, -2.25f, 0.5f, 1f), new(NatureKind.Rock, -900f, 1200f, 6f, 2.4f)
        ];
        NatureFile.Save(path, objects);

        Assert.That(NatureFile.Load(path), Is.EqualTo(objects));
    }

    [TestCase(0, "not a nature file")]
    [TestCase(4, "version")]
    [TestCase(8, "objects")]
    [TestCase(12, "object 0")]
    [TestCase(31, "object 0")]
    public void DamagedFilesAreRejectedWithTheirName(int damagedByte, string expectedDetail)
    {
        NatureFile.Save(path, [new NatureObject(NatureKind.Bush, 1f, 2f, 0f, 1f)]);
        var bytes = File.ReadAllBytes(path);
        bytes[damagedByte] ^= 0x40;
        File.WriteAllBytes(path, bytes);

        Assert.That(
            () => NatureFile.Load(path),
            Throws.TypeOf<InvalidDataException>().With.Message.Contains(path).And.Message.Contains(expectedDetail));
    }
}
