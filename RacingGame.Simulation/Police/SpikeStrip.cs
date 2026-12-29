using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Police;

/// <summary>A strip of nails across a part of a street.</summary>
/// <param name="Pose">The middle of the strip on the ground. It lies along X.</param>
/// <param name="HalfLength">Half of its length in meters.</param>
public readonly record struct SpikeStrip(Pose Pose, float HalfLength)
{
    /// <summary>
    /// Half of the extent along the street in meters. The fastest cars move less than the whole in one step.
    /// </summary>
    public const float HalfDepth = 0.3f;

    // How far a tire may be above or below the strip in meters.
    private const float MaxHeight = 0.3f;

    /// <returns>True if a tire of the vehicle is on the nails.</returns>
    public bool IsTouchedBy(Vehicle vehicle)
    {
        var toStrip = Quaternion.Conjugate(Pose.Orientation);

        for (var wheel = 0; wheel < Vehicle.WheelCount; wheel++)
        {
            if (!vehicle.TryGetTireContact(wheel, out var contact))
            {
                continue;
            }

            var place = Vector3.Transform(contact.Position - Pose.Position, toStrip);

            if (MathF.Abs(place.X) < HalfLength && MathF.Abs(place.Z) < HalfDepth && MathF.Abs(place.Y) < MaxHeight)
            {
                return true;
            }
        }

        return false;
    }
}
