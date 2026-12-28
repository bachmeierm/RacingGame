using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;

namespace RacingGame.Tests.Rendering;

public sealed class ProjectionTests
{
    private static readonly Matrix4x4 Matrix = Projection.CreatePerspective(MathF.PI / 2f, aspectRatio: 2f);

    [Test]
    public void DepthDecreasesFromOneAtTheNearPlaneToZeroAtInfinity()
    {
        Assert.That(Project(new Vector3(0f, 0f, -0.1f)).Z, Is.EqualTo(1f).Within(1e-6f));
        Assert.That(Project(new Vector3(0f, 0f, -10f)).Z, Is.GreaterThan(Project(new Vector3(0f, 0f, -11f)).Z));
        Assert.That(Project(new Vector3(0f, 0f, -1e9f)).Z, Is.EqualTo(0f).Within(1e-6f));
    }

    [Test]
    public void EdgesOfTheViewLieOnTheEdgesOfClipSpace()
    {
        // A vertical angle of 90 degrees sees as far up as ahead, and twice as far to the side.
        var corner = Project(new Vector3(20f, 10f, -10f));

        Assert.That(corner.X, Is.EqualTo(1f).Within(1e-6f));
        Assert.That(corner.Y, Is.EqualTo(1f).Within(1e-6f));
    }

    private static Vector3 Project(Vector3 position)
    {
        var clip = Vector4.Transform(position, Matrix);
        return new Vector3(clip.X, clip.Y, clip.Z) / clip.W;
    }
}
