using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;

namespace RacingGame.Tests.Simulation;

public sealed class WorldPositionTests
{
    [Test]
    public void SlowMovementIsPreciseFarFromTheOrigin()
    {
        // One second at 1 m/s with 240 steps, 16 km away from the origin.
        var start = new WorldPosition(16_000, 0, -16_000);
        var position = start;

        for (var i = 0; i < 240; i++)
        {
            position += new Vector3(1f / 240f, 0f, 0f);
        }

        Assert.That((position - start).X, Is.EqualTo(1f).Within(1e-5f));
    }
}
