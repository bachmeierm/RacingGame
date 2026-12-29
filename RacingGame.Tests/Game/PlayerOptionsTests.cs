using NUnit.Framework;
using RacingGame.Rendering;

namespace RacingGame.Tests.Game;

public sealed class PlayerOptionsTests
{
    private string folder = "";

    [SetUp]
    public void SetUp() => folder = Directory.CreateTempSubdirectory("nightshift").FullName;

    [TearDown]
    public void TearDown() => Directory.Delete(folder, recursive: true);

    [Test]
    public void OptionsSurviveARestart()
    {
        var path = Path.Combine(folder, "new", "options.json");
        Assert.That(PlayerOptions.Load(path, GraphicsQuality.Medium).Quality, Is.EqualTo(GraphicsQuality.Medium));

        var options = new PlayerOptions { Quality = GraphicsQuality.Low, Volume = 0.3f, IsFullscreen = true };
        Assert.That(UserFolder.TrySave(path, options));
        Assert.That(PlayerOptions.Load(path, GraphicsQuality.Medium), Is.EqualTo(options));
    }

    [Test]
    public void AnImpossibleVolumeIsReported()
    {
        var path = Path.Combine(folder, "options.json");
        File.WriteAllText(path, "{ \"quality\": \"low\", \"volume\": 2, \"isFullscreen\": false }");

        Assert.That(
            () => PlayerOptions.Load(path, GraphicsQuality.Low),
            Throws.TypeOf<InvalidDataException>().With.Message.Contains(path));
    }
}
