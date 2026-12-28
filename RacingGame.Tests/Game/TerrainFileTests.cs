using NUnit.Framework;
using RacingGame.Simulation.Physics;
using RacingGame.Tuning;

namespace RacingGame.Tests.Game;

public sealed class TerrainFileTests
{
    private readonly string shippedPath = DataFolder.GetPath("test-terrain.bin");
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
    public void SavingTheShippedTerrainKeepsTheFile()
    {
        TerrainFile.Save(path, TerrainFile.Load(shippedPath));

        Assert.That(File.ReadAllBytes(path), Is.EqualTo(File.ReadAllBytes(shippedPath)));
    }

    [Test]
    public void SavedTerrainIsLoadedUnchanged()
    {
        TerrainFile.Save(path, new HeightField(-1234.5, 678.25, 2, 3, [1f, -2f, 3.25f, 0f, 5f, 6f]));
        var loaded = TerrainFile.Load(path);

        Assert.That(loaded.Origin.X, Is.EqualTo(-1234.5));
        Assert.That(loaded.Origin.Z, Is.EqualTo(678.25));
        Assert.That((loaded.Columns, loaded.Rows), Is.EqualTo((2, 3)));
        Assert.That(loaded.Heights.ToArray(), Is.EqualTo(new[] { 1f, -2f, 3.25f, 0f, 5f, 6f }));
    }

    [TestCase(0, "not a terrain file")]
    [TestCase(4, "version")]
    [TestCase(8, "heights")]
    [TestCase(16, "spacing")]
    public void DamagedFilesAreRejectedWithTheirName(int damagedByte, string expectedDetail)
    {
        TerrainFile.Save(path, new HeightField(0, 0, 2, 2, new float[4]));
        var bytes = File.ReadAllBytes(path);
        bytes[damagedByte] ^= 0x10;
        File.WriteAllBytes(path, bytes);

        AssertRejected(expectedDetail);
    }

    [Test]
    public void InvalidHeightsAreRejected()
    {
        TerrainFile.Save(path, new HeightField(0, 0, 2, 2, new float[4]));
        var bytes = File.ReadAllBytes(path);
        BitConverter.GetBytes(float.NaN).CopyTo(bytes, bytes.Length - sizeof(float));
        File.WriteAllBytes(path, bytes);

        AssertRejected("finite");
    }

    [TestCase(0)]
    [TestCase(20)]
    [TestCase(50)]
    public void ShortenedFilesAreRejected(int length)
    {
        TerrainFile.Save(path, new HeightField(0, 0, 2, 2, new float[4]));
        File.WriteAllBytes(path, File.ReadAllBytes(path)[..length]);

        AssertRejected("");
    }

    private void AssertRejected(string expectedDetail) => Assert.That(
        () => TerrainFile.Load(path),
        Throws.TypeOf<InvalidDataException>()
            .With.Message.Contains(path)
            .And.Message.Contains(expectedDetail));
}
