using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roadside;

/// <summary>The arm of a lamp with its light. It breaks off when a car hits the pole.</summary>
public static class LampHead
{
    /// <returns>True for every lamp on a pole and for traffic lights.</returns>
    public static bool Exists(RoadsideKind kind) =>
        kind is RoadsideKind.Lantern or RoadsideKind.CityLantern or RoadsideKind.StreetLamp or
            RoadsideKind.HarborLamp or RoadsideKind.TrafficLight;

    /// <returns>Half of the edge lengths of its collision box.</returns>
    public static Vector3 GetHalfSize(RoadsideKind kind) => kind switch
    {
        RoadsideKind.Lantern or RoadsideKind.CityLantern => new Vector3(0.14f, 0.09f, 0.78f),
        RoadsideKind.StreetLamp => new Vector3(0.18f, 0.1f, 1.25f),
        RoadsideKind.HarborLamp => new Vector3(0.45f, 0.11f, 0.61f),
        RoadsideKind.TrafficLight => new Vector3(0.14f, 0.48f, 1.5f),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null)
    };

    /// <returns>Its center relative to that of the lamp. It does not touch the pole, which would push it away.</returns>
    public static Vector3 GetOffset(RoadsideKind kind) => kind switch
    {
        RoadsideKind.Lantern or RoadsideKind.CityLantern => new Vector3(0f, 2.67f, 0.92f),
        RoadsideKind.StreetLamp => new Vector3(0f, 3.97f, 1.4f),
        RoadsideKind.HarborLamp => new Vector3(0f, 5.38f, 0.79f),
        RoadsideKind.TrafficLight => new Vector3(0f, 2.2f, 1.7f),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null)
    };

    /// <returns>Its pose while the lamp stands.</returns>
    public static Pose GetPose(in StandingObject lamp) => lamp.Pose with
    {
        Position = lamp.Pose.Position + Vector3.Transform(GetOffset(lamp.Kind), lamp.Pose.Orientation)
    };
}
