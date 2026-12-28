using NUnit.Framework;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Vehicles;
using RacingGame.Tuning;

namespace RacingGame.Tests.Game;

public sealed class SettingsFileTests
{
    private string path = null!;
    private SettingsFile<VehicleSettings> file = null!;

    [SetUp]
    public void SetUp()
    {
        path = Path.GetTempFileName();
        file = new SettingsFile<VehicleSettings>(path);
    }

    [TearDown]
    public void TearDown()
    {
        File.Delete(path);
    }

    [Test]
    public void SavedSettingsAreLoadedUnchanged()
    {
        var settings = TestData.CarSettings with { Mass = 1234.5f, RearGrip = 0.1f + 0.7f };
        file.Save(settings);

        Assert.That(file.Load(), Is.EqualTo(settings));
    }

    [Test]
    public void SavingTheShippedSettingsKeepsTheFile()
    {
        file.Save(TestData.CarSettings);

        var shipped = File.ReadAllText(DataFolder.GetPath("test-car.json")).ReplaceLineEndings("\n");
        Assert.That(File.ReadAllText(path), Is.EqualTo(shipped));
    }

    [Test]
    public void SavingTheShippedDriverKeepsTheFile()
    {
        new SettingsFile<DriverSettings>(path).Save(TestData.DriverSettings);

        var shipped = File.ReadAllText(DataFolder.GetPath("driver.json")).ReplaceLineEndings("\n");
        Assert.That(File.ReadAllText(path), Is.EqualTo(shipped));
    }

    [Test]
    public void SavingTheShippedGraphicsKeepsTheFile()
    {
        new SettingsFile<GraphicsSettings>(path).Save(TestData.GraphicsSettings);

        var shipped = File.ReadAllText(DataFolder.GetPath("graphics.json")).ReplaceLineEndings("\n");
        Assert.That(File.ReadAllText(path), Is.EqualTo(shipped));
    }

    [TestCase("\"mass\": 1300", "\"mass\": 0", "Mass")]
    [TestCase("\"mass\": 1300", "\"mas\": 1300", "mas")]
    [TestCase("\"mass\": 1300,", "", "mass")]
    [TestCase("{", "", "")]
    public void InvalidFilesAreRejectedWithTheirName(string oldText, string newText, string expectedDetail)
    {
        file.Save(TestData.CarSettings with { Mass = 1300f });
        File.WriteAllText(path, File.ReadAllText(path).Replace(oldText, newText, StringComparison.Ordinal));

        Assert.That(
            file.Load,
            Throws.TypeOf<InvalidDataException>()
                .With.Message.Contains(path)
                .And.Message.Contains(expectedDetail));
    }
}
