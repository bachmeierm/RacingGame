using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation;

/// <summary>The parts that fall off a car when it is wrecked.</summary>
public static class CarDebris
{
    private const float PartMass = 6f;
    private const float PartFriction = 0.6f;

    // How fast the parts fly away from the car in m/s, and how fast they turn in rad/s.
    private const float OutwardSpeed = 3f;
    private const float UpwardSpeed = 3.5f;
    private const float Spin = 6f;

    // The hood, both bumpers, both doors and a fender.
    private static readonly Part[] Parts =
    [
        new(new Vector3(0f, 1f, -0.6f), new Vector3(0.62f, 0.025f, 0.5f)),
        new(new Vector3(0f, -0.4f, -1f), new Vector3(0.75f, 0.12f, 0.06f)),
        new(new Vector3(0f, -0.4f, 1f), new Vector3(0.75f, 0.12f, 0.06f)),
        new(new Vector3(-1f, 0.1f, 0f), new Vector3(0.035f, 0.28f, 0.5f)),
        new(new Vector3(1f, 0.1f, 0f), new Vector3(0.035f, 0.28f, 0.5f)),
        new(new Vector3(1f, 0f, -0.7f), new Vector3(0.03f, 0.18f, 0.32f))
    ];

    /// <param name="part">The <see cref="Fragment.Index"/> of a <see cref="FragmentKind.CarPart"/>.</param>
    public static Vector3 GetHalfSize(int part) => Parts[part].HalfSize;

    /// <summary>Lets all parts fly away from a car.</summary>
    internal static void Add(FragmentPool fragments, Vehicle vehicle)
    {
        var body = vehicle.Body;

        for (var i = 0; i < Parts.Length; i++)
        {
            ref readonly var part = ref Parts[i];

            // The parts start outside of the body, so that the physics does not have to push them out.
            var offset = part.Place * (vehicle.Settings.BodySize / 2f + part.HalfSize);
            var direction = Vector3.Transform(part.Place, body.Pose.Orientation);
            var pose = body.Pose with
            {
                Position = body.Pose.Position + Vector3.Transform(offset, body.Pose.Orientation)
            };

            fragments.Add(
                new Fragment(FragmentKind.CarPart, i),
                new RigidBody(pose, part.HalfSize, PartMass, PartFriction)
                {
                    LinearVelocity = body.LinearVelocity + direction * OutwardSpeed + Vector3.UnitY * UpwardSpeed,
                    AngularVelocity = new Vector3(direction.Z, i % 2 - 0.5f, -direction.X) * Spin
                });
        }
    }

    /// <param name="Place">The place on the car. 1 is the surface of its body.</param>
    /// <param name="HalfSize">Half of the edge lengths in meters.</param>
    private readonly record struct Part(Vector3 Place, Vector3 HalfSize);
}
