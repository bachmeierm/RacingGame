using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;

namespace RacingGame.Tests.Rendering;

public sealed class FrustumTests
{
    // Sees 45 degrees to each side.
    private static readonly Frustum Frustum = new(Projection.CreatePerspective(MathF.PI / 2f, aspectRatio: 1f));

    [TestCase(0f, 0f, -10f, true)]
    [TestCase(0f, 0f, -1e6f, true)]
    [TestCase(0f, 0f, 10f, false)]
    [TestCase(20f, 0f, -10f, false)]
    [TestCase(-20f, 0f, -10f, false)]
    [TestCase(0f, 20f, -10f, false)]
    [TestCase(0f, -20f, -10f, false)]
    [TestCase(11f, 0f, -10f, true)]
    public void OnlySpheresThatReachIntoTheViewAreVisible(float x, float y, float z, bool isVisible)
    {
        Assert.That(Frustum.CanSee(new Vector3(x, y, z), radius: 1f), Is.EqualTo(isVisible));
    }
}
