using NUnit.Framework;
using RacingGame.Rendering;
using RacingGame.Effects;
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

    [Test]
    public void SavingTheShippedAtmosphereKeepsTheFile()
    {
        new SettingsFile<AtmosphereSettings>(path).Save(TestData.AtmosphereSettings);

        var shipped = File.ReadAllText(DataFolder.GetPath("atmosphere.json")).ReplaceLineEndings("\n");
        Assert.That(File.ReadAllText(path), Is.EqualTo(shipped));
    }

    [Test]
    public void SavingTheShippedTorchesKeepsTheFile()
    {
        new SettingsFile<TorchSettings>(path).Save(TestData.TorchSettings);

        var shipped = File.ReadAllText(DataFolder.GetPath("torches.json")).ReplaceLineEndings("\n");
        Assert.That(File.ReadAllText(path), Is.EqualTo(shipped));
    }

    [Test]
    public void SavingTheShippedTireEffectsKeepsTheFile()
    {
        new SettingsFile<TireEffectSettings>(path).Save(TestData.TireEffectSettings);

        var shipped = File.ReadAllText(DataFolder.GetPath("tires.json")).ReplaceLineEndings("\n");
        Assert.That(File.ReadAllText(path), Is.EqualTo(shipped));
    }

    [Test]
    public void SavingTheShippedExhaustKeepsTheFile()
    {
        new SettingsFile<ExhaustSettings>(path).Save(TestData.ExhaustSettings);

        var shipped = File.ReadAllText(DataFolder.GetPath("exhaust.json")).ReplaceLineEndings("\n");
        Assert.That(File.ReadAllText(path), Is.EqualTo(shipped));
    }

    [Test]
    public void ChoicesCanBeChangedLikeNumbers()
    {
        var quality = Setting.GetAll(typeof(GraphicsSettings)).Single(setting => setting.Name == "Quality");
        var changed = TestData.GraphicsSettings with { };

        quality.SetValue(changed, 3f);

        Assert.That(changed.Quality, Is.EqualTo(GraphicsQuality.Ultra));
        Assert.That(quality.GetValue(changed), Is.EqualTo(3f));
        Assert.That(quality.Range.Maximum, Is.EqualTo(3f));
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
