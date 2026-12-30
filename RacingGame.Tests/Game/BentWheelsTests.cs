using System.Numerics;
using NUnit.Framework;
using RacingGame.Cars;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame.Tests.Game;

public sealed class BentWheelsTests
{
    private static readonly Pose Body = new(
        new WorldPosition(100, 5, -30), Quaternion.CreateFromAxisAngle(Vector3.UnitY, 1f));

    [Test]
    public void TheTopOfAWheelNextToADentLeansInwards([Values(-0.8f, 0.8f)] float x)
    {
        var top = GetTop(x, z: -1.3f);
        Assert.That(top.X * MathF.Sign(x), Is.LessThan(-0.1f));
        Assert.That(top.Y, Is.GreaterThan(0.8f));
    }

    [Test]
    public void AWheelFarFromTheDentStaysStraight() =>
        Assert.That((GetTop(x: 0.8f, z: 1.3f) - Vector3.UnitY).Length(), Is.LessThan(1e-4f));

    /// <returns>The upward direction of the wheel in the frame of the body.</returns>
    private static Vector3 GetTop(float x, float z)
    {
        var dents = default(CarDents) with
        {
            Second = new CarDent(new Vector3(x, 0f, -2f), new Vector3(0f, 0f, 0.35f))
        };
        var wheel = Body with
        {
            Position = Body.Position + Vector3.Transform(new Vector3(x, -0.3f, z), Body.Orientation)
        };
        var bent = BentWheels.Bend(wheel, Body, dents);

        return Vector3.Transform(Vector3.UnitY, Quaternion.Conjugate(Body.Orientation) * bent.Orientation);
    }
}
