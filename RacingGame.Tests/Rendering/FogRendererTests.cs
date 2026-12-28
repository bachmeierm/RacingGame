using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;

namespace RacingGame.Tests.Rendering;

public sealed class FogRendererTests
{
    [Test]
    public void TheCloudsStayInPlaceWhileTheCameraMovesThroughTheWorld()
    {
        const float patternSize = 1280f;
        var near = new CameraView(Quaternion.Identity, 1f, X: 1279.5, Y: 10, Z: -4000);

        var before = FogRenderer.GetPatternPosition(near, time: 5000);
        var after = FogRenderer.GetPatternPosition(near with { X = near.X + 1 }, time: 5000);

        Assert.That(before.X, Is.InRange(0f, patternSize));
        Assert.That(before.Y, Is.InRange(0f, patternSize));
        Assert.That(before.Z, Is.InRange(0f, patternSize));

        // At the end of the pattern the position starts again at 0.
        Assert.That(((after.X - before.X) % patternSize + patternSize) % patternSize, Is.EqualTo(1f).Within(1e-3f));
    }

    [Test]
    public void TheCloudsMoveSlowlyWithTheWind()
    {
        var camera = new CameraView(Quaternion.Identity, 1f, X: 500, Y: 500, Z: 500);

        var movement = FogRenderer.GetPatternPosition(camera, time: 10) -
                       FogRenderer.GetPatternPosition(camera, time: 9);

        Assert.That(movement.Length(), Is.InRange(0.5f, 5f));
    }
}
