using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;

namespace RacingGame.Tests.Rendering;

public sealed class MirrorTests
{
    private static readonly Vector3 Up = Vector3.Normalize(new Vector3(0.05f, 1f, -0.08f));
    private static readonly Plane Ground = new(Up, 2.5f);

    private readonly Matrix4x4 camera;
    private readonly Matrix4x4 mirror;

    public MirrorTests()
    {
        var rotation = Matrix4x4.CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll(0.4f, -0.1f, 0.05f));
        camera = Matrix4x4.Transpose(rotation) * Projection.CreatePerspective(1f, 16f / 9f);
        mirror = Mirror.CreateProjection(camera, maxSlope: 1.6f, Ground);
    }

    [Test]
    public void TheGroundTouchesItsReflection()
    {
        foreach (var place in GetPlaces())
        {
            var direct = GetPicturePosition(camera, place);
            var mirrored = GetPicturePosition(mirror, place);

            // The picture is flipped sideways.
            Assert.That(mirrored.X, Is.EqualTo(-direct.X).Within(1e-3f));
            Assert.That(mirrored.Y, Is.EqualTo(direct.Y).Within(1e-3f));
        }
    }

    [Test]
    public void OnlyWhatIsAboveTheGroundIsVisibleAndCloserThingsHideOthers()
    {
        foreach (var place in GetPlaces())
        {
            Assert.That(GetPicturePosition(mirror, place + Up * 0.5f).Z, Is.InRange(0f, 1f));
            Assert.That(GetPicturePosition(mirror, place - Up * 0.5f).Z, Is.GreaterThan(1f));

            // Both lie on a ray from the mirrored camera.
            var source = Up * (-2f * Ground.D);
            var ray = place - source;
            var near = GetPicturePosition(mirror, source + ray * 1.2f);
            var far = GetPicturePosition(mirror, source + ray * 1.5f);
            Assert.That(Vector2.Distance(new Vector2(near.X, near.Y), new Vector2(far.X, far.Y)), Is.LessThan(1e-3f));
            Assert.That(near.Z, Is.GreaterThan(far.Z));
        }
    }

    [Test]
    public void ACameraBelowTheGroundHasNoReflection()
    {
        Assert.That(Mirror.IsVisible(Ground));
        Assert.That(!Mirror.IsVisible(new Plane(Up, -1f)));
    }

    /// <returns>Places on the ground that the camera sees.</returns>
    private IEnumerable<Vector3> GetPlaces()
    {
        var forward = new Vector3(camera.M14, camera.M24, camera.M34);
        var side = Vector3.Normalize(Vector3.Cross(forward, Up));
        var along = Vector3.Cross(Up, side);

        for (var distance = 8f; distance < 300f; distance *= 1.6f)
        {
            for (var across = -0.5f; across <= 0.5f; across += 0.25f)
            {
                yield return Up * -Ground.D + (along + side * across) * distance;
            }
        }
    }

    private static Vector3 GetPicturePosition(in Matrix4x4 projection, Vector3 position)
    {
        var clip = Vector4.Transform(new Vector4(position, 1f), projection);

        return new Vector3(clip.X, clip.Y, clip.Z) / clip.W;
    }
}
