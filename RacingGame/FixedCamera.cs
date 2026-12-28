using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>
/// A camera at a fixed distance behind a vehicle. It only follows the heading, so it stays level on bumps and in jumps.
/// </summary>
internal sealed class FixedCamera
{
    // Closer to vertical than this, the vehicle has no useful heading.
    private const float MinHorizontalLength = 0.2f;

    private static readonly Vector3 Offset = new(0f, 2.2f, 6.5f);
    private static readonly Quaternion Pitch = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -9f * MathF.PI / 180f);

    private Quaternion heading = Quaternion.Identity;

    public Pose GetPose(in Pose vehicle)
    {
        var forward = Vector3.Transform(-Vector3.UnitZ, vehicle.Orientation);

        if (new Vector2(forward.X, forward.Z).Length() > MinHorizontalLength)
        {
            heading = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-forward.X, -forward.Z));
        }

        return new Pose(vehicle.Position + Vector3.Transform(Offset, heading), heading * Pitch);
    }
}
