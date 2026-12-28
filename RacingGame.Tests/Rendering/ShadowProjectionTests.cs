using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;

namespace RacingGame.Tests.Rendering;

public sealed class ShadowProjectionTests
{
    private const float AspectRatio = 16f / 9f;
    private const int Size = 1024;

    private static readonly Vector3 MoonDirection = Vector3.Normalize(new Vector3(-0.8f, 0.5f, -0.3f));
    private static readonly CameraView Camera = new(
        Quaternion.CreateFromYawPitchRoll(0.7f, -0.2f, 0.1f), VerticalFieldOfView: 1f, X: 5123.4, Y: 87.6, Z: -9321.7);

    [Test]
    public void EveryMapContainsItsPartOfTheView([Range(0, ShadowProjection.MoonMapCount - 1)] int map)
    {
        // The last map ends here, the others reach further.
        float[] distances = [17f, 69f, 299f, 1399f];
        var matrix = CreateForMoon(Camera, map, out var texelSize);
        var halfHeight = MathF.Tan(Camera.VerticalFieldOfView / 2f);

        foreach (var (x, y) in new[] { (-1f, -1f), (-1f, 1f), (1f, -1f), (1f, 1f), (0f, 0f) })
        {
            var corner = new Vector3(x * halfHeight * AspectRatio, y * halfHeight, -1f) * distances[map];
            var position = Project(Vector3.Transform(corner, Camera.Orientation), matrix);

            // Moving in whole texels may cut off half of one.
            var limit = 1f + 1f / Size;
            Assert.That(position.X, Is.InRange(-limit, limit));
            Assert.That(position.Y, Is.InRange(-limit, limit));
            Assert.That(position.Z, Is.InRange(0f, 1f));
        }

        Assert.That(texelSize, Is.LessThan(distances[map] * 0.01f));
    }

    [Test]
    public void WhatIsCloserToTheMoonHasGreaterDepth()
    {
        var matrix = CreateForMoon(Camera, map: 1, out _);
        var position = new Vector3(3f, -2f, -10f);

        var behind = Project(position, matrix);
        var inFront = Project(position + MoonDirection * 500f, matrix);

        Assert.That(inFront.X, Is.EqualTo(behind.X).Within(1e-4f));
        Assert.That(inFront.Y, Is.EqualTo(behind.Y).Within(1e-4f));
        Assert.That(inFront.Z, Is.GreaterThan(behind.Z).And.LessThan(1f));
    }

    [Test]
    public void TheTexelsStayInPlaceWhileTheCameraMovesAndTurns()
    {
        var moved = Camera with
        {
            X = Camera.X + 1.23,
            Z = Camera.Z - 0.77,
            Orientation = Quaternion.CreateFromYawPitchRoll(0.9f, 0f, 0f)
        };
        var toMoved = new Vector3(1.23f, 0f, -0.77f);
        var position = new Vector3(4f, -1f, -8f);

        var before = Project(position, CreateForMoon(Camera, map: 0, out _));
        var after = Project(position - toMoved, CreateForMoon(moved, map: 0, out _));

        var movedTexels = new Vector2(after.X - before.X, after.Y - before.Y) * (Size / 2f);
        Assert.That(movedTexels.X, Is.EqualTo(MathF.Round(movedTexels.X)).Within(0.02f));
        Assert.That(movedTexels.Y, Is.EqualTo(MathF.Round(movedTexels.Y)).Within(0.02f));
    }

    [Test]
    public void TheMapOfALampCoversItsCone()
    {
        var angle = float.DegreesToRadians(40f);
        var direction = Vector3.Normalize(new Vector3(1f, -0.1f, 0.4f));
        var light = new SpotLight(
            new Vector3(2f, 1f, -3f), direction, Vector3.One, Range: 100f, MathF.Cos(angle), InnerCosine: 1f);
        var matrix = ShadowProjection.CreateForLight(light, Size, out _);

        var middle = Project(light.Position + direction * 20f, matrix);
        Assert.That(new Vector2(middle.X, middle.Y).Length(), Is.Zero.Within(1e-4f));

        var side = Vector3.Normalize(Vector3.Cross(direction, Vector3.UnitY));
        var edge = Project(
            light.Position + direction * (20f * MathF.Cos(angle)) + side * (20f * MathF.Sin(angle)), matrix);
        Assert.That(MathF.Abs(edge.X), Is.EqualTo(1f).Within(1e-3f));
        Assert.That(edge.Z, Is.LessThan(Project(light.Position + direction * 5f, matrix).Z));
    }

    private static Matrix4x4 CreateForMoon(in CameraView camera, int map, out float texelSize) =>
        ShadowProjection.CreateForMoon(camera, AspectRatio, MoonDirection, map, Size, out texelSize);

    private static Vector3 Project(Vector3 position, in Matrix4x4 matrix)
    {
        var clip = Vector4.Transform(position, matrix);
        return new Vector3(clip.X, clip.Y, clip.Z) / clip.W;
    }
}
