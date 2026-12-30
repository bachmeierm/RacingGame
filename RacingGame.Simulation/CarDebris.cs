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

    private const int PartCount = 6;

    // The wheels come after the other parts.
    private const int IndicesPerCar = PartCount + Vehicle.WheelCount;
    private const float WheelMass = 18f;
    private const float WheelHalfWidth = 0.11f;

    /// <param name="index">The <see cref="Fragment.Index"/> of a <see cref="FragmentKind.CarPart"/>.</param>
    /// <returns>The index in <see cref="GameWorld.Vehicles"/> of the car that has lost it.</returns>
    public static int GetVehicle(int index) => index / IndicesPerCar;

    /// <param name="index">The <see cref="Fragment.Index"/> of a <see cref="FragmentKind.CarPart"/>.</param>
    public static bool IsWheel(int index) => index % IndicesPerCar >= PartCount;

    /// <param name="index">
    /// The <see cref="Fragment.Index"/> of a <see cref="FragmentKind.CarPart"/>, but not of a wheel.
    /// </param>
    public static Vector3 GetHalfSize(int index) => GetPart(index % IndicesPerCar).HalfSize;

    /// <param name="vehicle">The index in <see cref="GameWorld.Vehicles"/>.</param>
    /// <param name="wheel">The index of the wheel.</param>
    /// <returns>The <see cref="Fragment.Index"/> of the wheel while it is loose.</returns>
    public static int GetWheelIndex(int vehicle, int wheel) => vehicle * IndicesPerCar + PartCount + wheel;

    /// <summary>Lets all parts and the wheel that was hit fly away from a car.</summary>
    internal static void Add(FragmentPool fragments, Vehicle vehicle)
    {
        var body = vehicle.Body;

        for (var i = 0; i < PartCount; i++)
        {
            var part = GetPart(i);

            // The parts start outside of the body, so that the physics does not have to push them out.
            var offset = part.Place * (vehicle.Settings.BodySize / 2f + part.HalfSize);
            var direction = Vector3.Transform(part.Place, body.Pose.Orientation);
            var pose = body.Pose with
            {
                Position = body.Pose.Position + Vector3.Transform(offset, body.Pose.Orientation)
            };

            fragments.Add(
                new Fragment(FragmentKind.CarPart, vehicle.Index * IndicesPerCar + i),
                new RigidBody(pose, part.HalfSize, PartMass, PartFriction)
                {
                    LinearVelocity = body.LinearVelocity + direction * OutwardSpeed + Vector3.UnitY * UpwardSpeed,
                    AngularVelocity = new Vector3(direction.Z, i % 2 - 0.5f, -direction.X) * Spin
                });
        }

        AddWheel(fragments, vehicle);
    }

    private static void AddWheel(FragmentPool fragments, Vehicle vehicle)
    {
        // The car may have been a wreck before.
        for (var i = 0; i < Vehicle.WheelCount; i++)
        {
            fragments.Remove(new Fragment(FragmentKind.CarPart, GetWheelIndex(vehicle.Index, i)));
        }

        var body = vehicle.Body;
        var wheel = FindHitWheel(vehicle);
        var pose = vehicle.GetInterpolatedWheelPose(wheel, amount: 1f);
        var right = Vector3.Transform(Vector3.UnitX, body.Pose.Orientation);
        var outward = right * MathF.Sign(Vector3.Dot(pose.Position - body.Pose.Position, right));
        var radius = vehicle.Settings.WheelRadius;

        // Next to the body, so that the physics does not have to push it out.
        var gap = vehicle.Settings.BodySize.X / 2f + WheelHalfWidth -
                  Vector3.Dot(pose.Position - body.Pose.Position, outward);
        pose = pose with { Position = pose.Position + outward * MathF.Max(gap, 0f) };
        fragments.Add(
            new Fragment(FragmentKind.CarPart, GetWheelIndex(vehicle.Index, wheel)),
            new RigidBody(pose, new Vector3(WheelHalfWidth, radius, radius), WheelMass, PartFriction)
            {
                LinearVelocity = body.LinearVelocity + outward * OutwardSpeed + Vector3.UnitY * UpwardSpeed,
                AngularVelocity = right * (-body.LinearVelocity.Length() / radius)
            });
    }

    private static int FindHitWheel(Vehicle vehicle)
    {
        var closest = 0;

        if (!vehicle.TryGetHardestContact(out var contact))
        {
            return closest;
        }

        var closestDistance = float.PositiveInfinity;

        for (var i = 0; i < Vehicle.WheelCount; i++)
        {
            var distance = (vehicle.GetInterpolatedWheelPose(i, amount: 1f).Position - contact.Position).Length();

            if (distance < closestDistance)
            {
                closest = i;
                closestDistance = distance;
            }
        }

        return closest;
    }

    // An array would allocate memory at the first wreck, long after loading.
    private static Part GetPart(int part) => part switch
    {
        // The hood, both bumpers, both doors and a fender.
        0 => new Part(new Vector3(0f, 1f, -0.6f), new Vector3(0.62f, 0.025f, 0.5f)),
        1 => new Part(new Vector3(0f, -0.4f, -1f), new Vector3(0.75f, 0.12f, 0.06f)),
        2 => new Part(new Vector3(0f, -0.4f, 1f), new Vector3(0.75f, 0.12f, 0.06f)),
        3 => new Part(new Vector3(-1f, 0.1f, 0f), new Vector3(0.035f, 0.28f, 0.5f)),
        4 => new Part(new Vector3(1f, 0.1f, 0f), new Vector3(0.035f, 0.28f, 0.5f)),
        5 => new Part(new Vector3(1f, 0f, -0.7f), new Vector3(0.03f, 0.18f, 0.32f)),
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, message: null)
    };

    /// <param name="Place">The place on the car. 1 is the surface of its body.</param>
    /// <param name="HalfSize">Half of the edge lengths in meters.</param>
    private readonly record struct Part(Vector3 Place, Vector3 HalfSize);
}
