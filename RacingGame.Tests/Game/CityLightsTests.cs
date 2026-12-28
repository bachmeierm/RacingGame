using NUnit.Framework;
using RacingGame.Rendering;

namespace RacingGame.Tests.Game;

public sealed class CityLightsTests
{
    [Test]
    public void TheCityIsTheSameAfterEveryStart()
    {
        Assert.That(CityLights.Create().Lights, Is.EqualTo(CityLights.Create().Lights));
    }

    [Test]
    public void AllLightsStandOnLand()
    {
        // The shore winds by up to 140 m, see Sea.hlsl.
        const float safeDistance = Coast.ShoreDistance - 140f;

        var lights = CityLights.Create().Lights;

        Assert.That(lights, Has.Length.GreaterThan(1000));
        Assert.That(lights, Has.All.Matches<CityLight>(
            light => light.Position.Z <= safeDistance && light.Position.Y > 0f && light.Radius > 0f));
    }
}
