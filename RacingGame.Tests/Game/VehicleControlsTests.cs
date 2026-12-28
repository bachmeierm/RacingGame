using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation.Vehicles;
using Silk.NET.GLFW;

namespace RacingGame.Tests.Game;

public sealed class VehicleControlsTests
{
    [Test]
    public void ReleasedGamepadHasNoEffect()
    {
        // Worn sticks do not return exactly to the center.
        Assert.That(Read(stick: 0.08f, leftTrigger: -1f, rightTrigger: -1f), Is.EqualTo(new VehicleInput(0f, 0f, 0f)));
    }

    [Test]
    public void GamepadUsesTheFullRange()
    {
        Assert.That(Read(stick: -1f, leftTrigger: 0f, rightTrigger: 1f), Is.EqualTo(new VehicleInput(1f, 0.5f, -1f)));
    }

    [Test]
    public unsafe void RightStickLooksUpWhenPushedUp()
    {
        var state = default(GamepadState);
        state.Axes[2] = 1f;
        state.Axes[3] = -1f;

        Assert.That(VehicleControls.ReadLook(state), Is.EqualTo(new Vector2(1f, 1f)));
    }

    private static unsafe VehicleInput Read(float stick, float leftTrigger, float rightTrigger)
    {
        var state = default(GamepadState);
        state.Axes[0] = stick;
        state.Axes[4] = leftTrigger;
        state.Axes[5] = rightTrigger;

        return VehicleControls.ReadGamepad(state);
    }
}
