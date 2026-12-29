using NUnit.Framework;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Vehicles;

public sealed class GearboxTests
{
    private const float StepsPerSecond = 240f;

    private static readonly VehicleSettings Settings = TestData.CarSettings;
    private static readonly VehicleInput FullThrottle = new(Throttle: 1f, Brake: 0f, Steering: 0f);

    private static readonly float IdleSpeed = Settings.IdleRpm * MathF.Tau / 60f;
    private static readonly float Redline = Settings.RedlineRpm * MathF.Tau / 60f;

    [Test]
    public void AcceleratingUsesEveryGearOnceAndDropsTheEngineSpeed()
    {
        var gearbox = new Gearbox(Settings);
        var gears = new List<int> { gearbox.Gear };
        var speedBeforeShift = 0f;
        var stepsSinceShift = 0;

        for (var speed = 0f; speed < Settings.BoostTopSpeedKmh / 3.6f; speed += 8f / StepsPerSecond)
        {
            var before = gearbox.EngineSpeed;
            gearbox.Update(speed, FullThrottle);
            Assert.That(gearbox.EngineSpeed, Is.InRange(IdleSpeed, Redline));

            stepsSinceShift++;

            if (gearbox.Gear != gears[^1])
            {
                gears.Add(gearbox.Gear);
                speedBeforeShift = before;
                stepsSinceShift = 0;
            }
            else if (gears.Count > 1 && stepsSinceShift == 40)
            {
                Assert.That(gearbox.EngineSpeed, Is.LessThan(0.9f * speedBeforeShift));
            }
        }

        Assert.That(gears, Is.EqualTo(Enumerable.Range(1, Gearbox.GearCount)));
        Assert.That(gearbox.EngineSpeed, Is.EqualTo(Redline).Within(3).Percent);
    }

    [Test]
    public void TheThrottleOfTheEngineClosesWhileShifting()
    {
        var gearbox = new Gearbox(Settings);
        var closedSteps = 0;
        var shifts = 0;

        for (var speed = 0f; speed < Settings.TopSpeedKmh / 3.6f; speed += 8f / StepsPerSecond)
        {
            var gear = gearbox.Gear;
            gearbox.Update(speed, FullThrottle);
            shifts += gearbox.Gear == gear ? 0 : 1;
            closedSteps += gearbox.EngineLoad == 0f ? 1 : 0;
        }

        Assert.That(shifts, Is.Positive);
        Assert.That(closedSteps, Is.EqualTo(shifts * Settings.ShiftTime * StepsPerSecond).Within(shifts));
    }

    [Test]
    public void TappingTheThrottleDoesNotShiftAgainAndAgain()
    {
        for (var speed = 1f; speed < Settings.BoostTopSpeedKmh / 3.6f; speed += 1f)
        {
            var gearbox = new Gearbox(Settings);
            Run(gearbox, speed, FullThrottle, seconds: 3f);
            var gear = gearbox.Gear;
            var shifts = 0;

            for (var i = 0; i < 5 * StepsPerSecond; i++)
            {
                var isPressed = i / (int)(StepsPerSecond / 2f) % 2 == 1;
                gearbox.Update(speed, isPressed ? FullThrottle : default);
                shifts += gearbox.Gear == gear ? 0 : 1;
                gear = gearbox.Gear;
            }

            Assert.That(shifts, Is.Zero, $"{speed} m/s");
        }
    }

    [Test]
    public void StoppingEndsInTheFirstGearWithTheEngineIdling()
    {
        var gearbox = new Gearbox(Settings);
        Run(gearbox, forwardSpeed: 60f, FullThrottle, seconds: 3f);
        Assert.That(gearbox.Gear, Is.GreaterThan(3));

        Run(gearbox, forwardSpeed: 0f, default, seconds: 3f);
        Assert.That(gearbox.Gear, Is.EqualTo(1));
        Assert.That(gearbox.EngineSpeed, Is.EqualTo(IdleSpeed).Within(1).Percent);
    }

    [Test]
    public void DrivingBackwardsUsesTheReverseGear()
    {
        var gearbox = new Gearbox(Settings);
        Run(gearbox, forwardSpeed: -5f, new VehicleInput(Throttle: 0f, Brake: 1f, Steering: 0f), seconds: 1f);
        Assert.That(gearbox.Gear, Is.EqualTo(Vehicle.ReverseGear));
        Assert.That(gearbox.EngineSpeed, Is.GreaterThan(IdleSpeed));

        Run(gearbox, forwardSpeed: 0f, default, seconds: 0.1f);
        Assert.That(gearbox.Gear, Is.EqualTo(1));
    }

    private static void Run(Gearbox gearbox, float forwardSpeed, in VehicleInput input, float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            gearbox.Update(forwardSpeed, input);
        }
    }
}
