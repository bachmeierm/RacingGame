using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Vehicles;

public sealed class CurbTests
{
    private const float Seconds = 1.5f;
    private const int StepsPerSecond = 240;
    private const float StartHeight = 0.45f;

    [Test]
    public void ACarDriftsOverACurbWithoutLosingControl(
        [Values(50f, 90f, 140f)] float speedKmh,
        [Values(5f, 20f, 45f, 90f)] float travelDegrees,
        [Values(-40f, 0f, 40f, 90f)] float slideDegrees,
        [Values] bool isLeavingSidewalk)
    {
        var run = new Run(speedKmh, travelDegrees, slideDegrees, isLeavingSidewalk);
        var expected = Drive(run, curbHeight: 0f);
        var result = Drive(run, CurbPoint.CurbHeight);
        var turn = Vector3.Dot(Vector3.Normalize(result.Velocity), Vector3.Normalize(expected.Velocity));
        TestContext.Out.WriteLine(
            $"{result.Tilt:F0}°, {result.Rise:F2} m, {(expected.Velocity - result.Velocity).Length() * 3.6f:F0} km/h");

        Assert.That(result.Tilt, Is.LessThan(12f));
        Assert.That(result.Rise, Is.LessThan(0.3f));
        Assert.That(MathF.Acos(MathF.Min(turn, 1f)), Is.LessThan(float.DegreesToRadians(12f)));
        Assert.That(result.Velocity.Length(), Is.GreaterThan(expected.Velocity.Length() - 15f / 3.6f));
    }

    /// <returns>The largest angle from the vertical in degrees, the largest height above the start and the end.</returns>
    private static (float Tilt, float Rise, Vector3 Velocity) Drive(in Run run, float curbHeight)
    {
        var side = run.IsLeavingSidewalk ? -1f : 1f;
        var travel = float.DegreesToRadians(run.TravelDegrees) * side;
        var velocity = new Vector3(MathF.Sin(travel), 0f, -MathF.Cos(travel)) * (run.SpeedKmh / 3.6f);
        var start = new WorldPosition(
            -side * (2.2 + 0.25 * Math.Abs(velocity.X)), StartHeight + (run.IsLeavingSidewalk ? curbHeight : 0f), 0);
        var orientation = Quaternion.CreateFromAxisAngle(
            Vector3.UnitY, float.DegreesToRadians(run.SlideDegrees) - travel);
        var world = new GameWorld(
            [],
            [new VehicleStart(TestData.CarSettings, new Pose(start, orientation), velocity)],
            [],
            [CreateStreet(curbHeight)]);
        var car = world.Vehicles[0];
        car.Input = new VehicleInput(
            Throttle: run.SlideDegrees == 0f ? 0.3f : 1f, Brake: 0f, Steering: Math.Clamp(-run.SlideDegrees, -1f, 1f));
        var tilt = 0f;
        var rise = 0f;

        for (var i = 0; i < Seconds * StepsPerSecond; i++)
        {
            world.Step();
            var pose = car.Body.Pose;
            tilt = MathF.Max(tilt, MathF.Acos(MathF.Min(Vector3.Transform(Vector3.UnitY, pose.Orientation).Y, 1f)));
            rise = MathF.Max(rise, (float)(pose.Position.Y - start.Y));
        }

        return (float.RadiansToDegrees(tilt), rise, car.Body.LinearVelocity);
    }

    /// <summary>Lanes on the left, the curb along the Z axis and a very wide sidewalk on the right.</summary>
    private static TriangleMesh CreateStreet(float curbHeight)
    {
        var curb = new CurbPoint(Vector3.Zero, Vector3.UnitX, SidewalkWidth: 100f);
        ReadOnlySpan<Vector3> profile =
        [
            new(-100f, 0f, 0f),
            curb.GetCorner(0),
            curb.GetCorner(1) with { Y = curbHeight },
            curb.GetCorner(2) with { Y = curbHeight }
        ];
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        var length = new Vector3(0f, 0f, 200f);

        foreach (var point in profile)
        {
            vertices.Add(point + length);
            vertices.Add(point - length);
        }

        for (var i = 0; i < vertices.Count - 2; i += 2)
        {
            indices.AddRange([i, i + 2, i + 3, i, i + 3, i + 1]);
        }

        return new TriangleMesh(default, [.. vertices], [.. indices]);
    }

    /// <summary>How a car meets the curb.</summary>
    /// <param name="SpeedKmh">The speed.</param>
    /// <param name="TravelDegrees">The angle between the way of the car and the curb.</param>
    /// <param name="SlideDegrees">The angle from the way of the car to its front.</param>
    /// <param name="IsLeavingSidewalk">Whether it drives down the curb.</param>
    private readonly record struct Run(
        float SpeedKmh, float TravelDegrees, float SlideDegrees, bool IsLeavingSidewalk);
}
