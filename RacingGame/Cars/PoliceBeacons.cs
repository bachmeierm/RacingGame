using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Police;

namespace RacingGame.Cars;

/// <summary>The blue lamps on the roof of a police car. They flash in turn during a pursuit.</summary>
internal static class PoliceBeacons
{
    public const int Count = 2;

    private const float FlashesPerSecond = 2.5f;
    private const float LightRange = 22f;
    private const float LightBrightness = 60f;

    // The light shines down from above the roof, so that the car throws no shadow far away.
    private const float LightHeight = 2.2f;

    private static readonly Vector3 Color = new(0.03f, 0.12f, 1f);
    private static readonly float OuterCosine = MathF.Cos(float.DegreesToRadians(85f));
    private static readonly float InnerCosine = MathF.Cos(float.DegreesToRadians(20f));

    /// <param name="beacon">The number of the lamp.</param>
    /// <param name="police">The police car.</param>
    public static Vector3 GetGlow(int beacon, PolicePatrol police) =>
        IsLit(beacon, police) ? Color * 25f : Vector3.Zero;

    /// <param name="police">The police car.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <param name="light">The light on the surroundings, only valid if there is one.</param>
    /// <returns>False if both lamps are dark.</returns>
    public static bool TryGetLight(
        PolicePatrol police, WorldPosition cameraPosition, float interpolationAmount, out SpotLight light)
    {
        light = default;

        if (police.PursuitTime == 0f)
        {
            return false;
        }

        var pose = police.Vehicle.GetInterpolatedPose(interpolationAmount);
        light = new SpotLight(
            pose.Position + Vector3.UnitY * LightHeight - cameraPosition,
            -Vector3.UnitY,
            Color * LightBrightness * GetBrightness(police.PursuitTime),
            LightRange,
            OuterCosine,
            InnerCosine);
        return true;
    }

    private static bool IsLit(int beacon, PolicePatrol police) =>
        police.PursuitTime > 0f && (int)(police.PursuitTime * FlashesPerSecond * Count) % Count == beacon;

    /// <returns>A pulse for every flash.</returns>
    private static float GetBrightness(float time) =>
        MathF.Abs(MathF.Sin(time * FlashesPerSecond * Count * MathF.PI));
}
