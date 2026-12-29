using NUnit.Framework;

namespace RacingGame.Tests.Game;

public sealed class SaveFileTests
{
    private string folder = "";

    [SetUp]
    public void SetUp() => folder = Directory.CreateTempSubdirectory("nightshift").FullName;

    [TearDown]
    public void TearDown() => Directory.Delete(folder, recursive: true);

    [Test]
    public void TheProgressSurvivesARestart()
    {
        var path = Path.Combine(folder, "new", "save.json");
        Assert.That(new SaveFile(path).Load().Respect, Is.Zero);

        Assert.That(new SaveFile(path).TrySave(new SaveGame { Respect = 750 }));
        Assert.That(new SaveFile(path).Load().Respect, Is.EqualTo(750));
    }

    [TestCase("{ \"respect\": -1 }")]
    [TestCase("{ \"respect\": 12")]
    [TestCase("{ }")]
    public void ADamagedFileIsReportedAndKept(string content)
    {
        var path = Path.Combine(folder, "save.json");
        File.WriteAllText(path, content);

        Assert.That(() => new SaveFile(path).Load(), Throws.TypeOf<InvalidDataException>().With.Message.Contains(path));
        Assert.That(File.ReadAllText(path), Is.EqualTo(content));
    }

    [Test]
    public void TheGameSurvivesADiskThatRefuses()
    {
        // A folder is in the place of the file.
        var path = Path.Combine(folder, "save.json");
        Directory.CreateDirectory(path);

        Assert.That(new SaveFile(path).TrySave(new SaveGame { Respect = 1 }), Is.False);
    }
}
