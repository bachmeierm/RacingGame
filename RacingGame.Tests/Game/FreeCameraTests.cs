using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;
using RacingGame.Simulation;

namespace RacingGame.Tests.Game;

public sealed class FreeCameraTests
{
    [Test]
    public void ForwardFollowsTheViewDirection()
    {
        var camera = new FreeCamera(default);

        // A quarter turn to the left looks along -X.
        camera.Update(new FreeCameraInput(-Vector3.UnitZ, new Vector2(MathF.PI / 2f, 0f), IsFast: false), deltaTime: 1f);

        Assert.That(camera.Position.X, Is.Negative);
        Assert.That(camera.Position.Z, Is.Zero.Within(1e-4));
    }

    [Test]
    public void LookingUpStopsBeforeTheCameraTurnsOver()
    {
        var camera = new FreeCamera(default);
        camera.Update(new FreeCameraInput(Vector3.Zero, new Vector2(0f, 10f), IsFast: false), deltaTime: 1f);

        var up = Vector3.Transform(Vector3.UnitY, camera.Orientation);
        var forward = Vector3.Transform(-Vector3.UnitZ, camera.Orientation);

        Assert.That(up.Y, Is.Positive);
        Assert.That(forward.Y, Is.GreaterThan(0.99f));
    }

    [Test]
    public void GroundPatternPositionIsWrappedWithoutShiftingThePattern()
    {
        var camera = new FreeCamera(new WorldPosition(123_456.25, 7, -98_765.5));
        var ground = SceneCamera.CreateView(camera.Pose, FreeCamera.FieldOfView).GroundPosition;

        Assert.That(Math.Abs(ground.X), Is.LessThanOrEqualTo(CameraView.GroundPatternSize));
        Assert.That((123_456.25 - ground.X) % CameraView.GroundPatternSize, Is.Zero.Within(1e-9));
        Assert.That((-98_765.5 - ground.Z) % CameraView.GroundPatternSize, Is.Zero.Within(1e-9));
        Assert.That(ground.Y, Is.EqualTo(7f));
    }
}
