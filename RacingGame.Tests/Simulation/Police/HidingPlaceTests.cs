using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Police;

namespace RacingGame.Tests.Simulation.Police;

public sealed class HidingPlaceTests
{
    // The front points to +X.
    private static readonly HidingPlace Place = new(new Pose(
        new WorldPosition(1000, 20, -500), Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2f)));

    [TestCase(0f, 0f, ExpectedResult = true)]
    [TestCase(6f, 3f, ExpectedResult = true)]
    [TestCase(3f, 6f, ExpectedResult = false)]
    [TestCase(8f, 0f, ExpectedResult = false)]
    public bool OnlyTheInsideCounts(float x, float z) =>
        Place.Contains(Place.Pose.Position + new Vector3(x, 0.5f, z));

    [Test]
    public void OnlyTheFrontIsOpen()
    {
        var world = new PhysicsWorld(Place.CreateBoxes(), []);
        var inside = Place.Pose.Position + Vector3.UnitY;

        Assert.That(IsBlocked(Vector3.UnitX), Is.False);
        Assert.That(IsBlocked(-Vector3.UnitX));
        Assert.That(IsBlocked(Vector3.UnitZ));
        Assert.That(IsBlocked(-Vector3.UnitZ));
        Assert.That(IsBlocked(Vector3.UnitY));

        bool IsBlocked(Vector3 direction) => world.TryCastRay(inside, direction, 30f, out _);
    }
}
