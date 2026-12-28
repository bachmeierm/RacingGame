using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Roads;

/// <summary>Drives a car along the center of a road, so that tests can check the road.</summary>
/// <param name="road">The road to follow.</param>
/// <param name="startSample">The sample where the car starts.</param>
internal sealed class RoadDriver(Road road, int startSample)
{
    // In meters.
    private const int BrakingDistance = 80;
    private const int CurveLength = 8;

    /// <summary>The index of the closest sample.</summary>
    public int Closest { get; private set; } = startSample;

    /// <summary>Moves on to the closest sample ahead, without jumping to another part of the road.</summary>
    public static int Advance(ReadOnlySpan<RoadSample> samples, int closest, WorldPosition position)
    {
        while (closest < samples.Length - 1 &&
               (samples[closest + 1].Center - position).Length() <= (samples[closest].Center - position).Length())
        {
            closest++;
        }

        return closest;
    }

    public void Advance(WorldPosition position)
    {
        Closest = Advance(road.Samples, Closest, position);
    }

    /// <param name="car">The car to drive.</param>
    /// <param name="speed">The speed to reach in m/s.</param>
    /// <param name="throttle">How far to press the pedal below this speed.</param>
    public VehicleInput GetInput(Vehicle car, float speed, float throttle = 0.5f)
    {
        var lookAhead = 9 + (int)(car.ForwardSpeed * 0.2f);
        var target = road.Samples[Math.Min(Closest + lookAhead, road.Samples.Length - 1)].Center;
        var toTarget = Vector3.Transform(
            target - car.Body.Pose.Position, Quaternion.Conjugate(car.Body.Pose.Orientation));
        var tooFast = car.ForwardSpeed - speed;

        return new VehicleInput(
            Throttle: tooFast < 0f ? throttle : 0f,
            Brake: Math.Clamp(tooFast * 0.4f, 0f, 1f),
            Steering: Math.Clamp(3f * MathF.Atan2(toTarget.X, -toTarget.Z), -1f, 1f));
    }

    /// <summary>Finds the highest speed that still allows to brake for all curves ahead.</summary>
    /// <param name="cornering">The acceleration in curves in m/s².</param>
    /// <param name="braking">The deceleration in m/s².</param>
    public float GetCurveSpeed(float cornering, float braking)
    {
        var samples = road.Samples;
        var result = float.PositiveInfinity;

        for (var i = Closest; i < Math.Min(Closest + BrakingDistance, samples.Length - CurveLength); i++)
        {
            var turn = Vector3.Cross(samples[i].Forward, samples[i + CurveLength].Forward).Length();
            var radius = CurveLength / MathF.Max(turn, 1e-3f);
            var distance = samples[i].Distance - samples[Closest].Distance;
            result = MathF.Min(result, MathF.Sqrt(cornering * radius + 2f * braking * distance));
        }

        return result;
    }
}
