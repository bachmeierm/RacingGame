using NUnit.Framework;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Vehicles;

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

        var game = new SaveGame
        {
            Respect = 750,
            Money = 1200,
            WonRaces = ["Auftakt", "Küstendrift"],
            Parts = new Dictionary<TuningPart, int> { [TuningPart.Engine] = 2, [TuningPart.Brakes] = 1 },
            Style = CarStyle.Stock with { Hue = 0.1f, IsMatte = true, Spoiler = 2 },
            StyleParts = new Dictionary<StylePart, int[]> { [StylePart.Spoiler] = [0, 2] },
            HasBeatenMara = true
        };
        Assert.That(new SaveFile(path).TrySave(game));
        var loaded = new SaveFile(path).Load();
        Assert.That(loaded.WonRaces, Is.EqualTo(game.WonRaces));
        Assert.That(loaded.Parts, Is.EqualTo(game.Parts));
        Assert.That(loaded.StyleParts[StylePart.Spoiler], Is.EqualTo(game.StyleParts[StylePart.Spoiler]));
        Assert.That(
            loaded with { WonRaces = game.WonRaces, Parts = game.Parts, StyleParts = game.StyleParts },
            Is.EqualTo(game));
        Assert.That(File.ReadAllText(path), Does.Contain("\"engine\": 2"));
    }

    [Test]
    public void OlderFilesStillLoad()
    {
        var path = Path.Combine(folder, "save.json");
        File.WriteAllText(path, "{ \"respect\": 750 }");
        var game = new SaveFile(path).Load();
        Assert.That(game.Respect, Is.EqualTo(750));
        Assert.That(game.HasBeatenMara, Is.False);

        File.WriteAllText(path, "{ \"respect\": 1330, \"hasBeatenMara\": true }");
        game = new SaveFile(path).Load();
        Assert.That(game.HasBeatenMara);
        Assert.That(game.Money, Is.Zero);
        Assert.That(game.WonRaces, Is.Empty);
        Assert.That(game.Parts, Is.Empty);
        Assert.That(game.Style, Is.Null);
        Assert.That(game.StyleParts, Is.Empty);
    }

    [TestCase("{ \"respect\": -1 }")]
    [TestCase("{ \"respect\": 1, \"money\": -1 }")]
    [TestCase("{ \"respect\": 1, \"parts\": { \"engine\": 4 } }")]
    [TestCase("{ \"respect\": 1, \"parts\": { \"wings\": 1 } }")]
    [TestCase(
        "{ \"respect\": 1, \"style\": { \"hue\": 0, \"saturation\": 0, \"brightness\": 9, \"isMatte\": false, " +
        "\"rims\": 0, \"spoiler\": 0, \"hood\": 0, \"underglow\": 0 } }")]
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
