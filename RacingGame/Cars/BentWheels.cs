using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Physics;

namespace RacingGame.Cars;

/// <summary>Shows wheels near dents as bent. The simulation drives with straight ones.</summary>
internal static class BentWheels
{
    // Dents closer than this to a wheel reach its suspension, in meters.
    private const float Reach = 1.3f;

    private const float FullDepth = 0.4f;

    // How far the wheel leans, and how much it wobbles while it rolls.
    private const float MaxLean = 20f * MathF.PI / 180f;
    private const float MaxWobble = 7f * MathF.PI / 180f;

    /// <param name="wheel">The pose of the straight wheel.</param>
    /// <param name="body">The pose of the body.</param>
    /// <param name="dents">The dents of the body.</param>
    /// <returns>The pose of the bent wheel.</returns>
    public static Pose Bend(in Pose wheel, in Pose body, in CarDents dents)
    {
        var toBody = Quaternion.Conjugate(body.Orientation);
        var place = Vector3.Transform(wheel.Position - body.Position, toBody);
        var strength = MathF.Max(
            MathF.Max(GetStrength(dents.First, place), GetStrength(dents.Second, place)),
            MathF.Max(GetStrength(dents.Third, place), GetStrength(dents.Fourth, place)));

        if (strength <= 0f)
        {
            return wheel;
        }

        // The top leans towards the middle of the car.
        var lean = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Sign(place.X) * MaxLean * strength);
        var wobble = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MaxWobble * strength);

        return wheel with { Orientation = body.Orientation * lean * toBody * wheel.Orientation * wobble };
    }

    private static float GetStrength(in CarDent dent, Vector3 place)
    {
        var closeness = 1f - Vector3.Distance(dent.Position, place) / Reach;

        return Math.Clamp(closeness * 2f, 0f, 1f) * MathF.Min(dent.Push.Length() / FullDepth, 1f);
    }
}
