using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>
/// Swings around the car in the workshop like on a spring. A new target can be set at any time, also while it moves.
/// </summary>
internal sealed class WorkshopCamera
{
    // A little less damping than needed to stop without swinging, so that it arrives with some life.
    private const float Stiffness = 70f;
    private const float Damping = 13.5f;
    private const float MaxStep = 1f / 120f;

    // While nothing happens, the camera drifts slowly from side to side.
    private const float DriftYaw = 7f * MathF.PI / 180f;
    private const float DriftRate = 0.35f;

    private const float LookYaw = 70f * MathF.PI / 180f;
    private const float LookPitch = 14f * MathF.PI / 180f;

    // The way back behind the car in seconds.
    private const float LeaveTime = 0.75f;

    private static readonly Orbit EntryOrbit = Orbit.FromDegrees(new Vector3(0f, 0.3f, 0f), 235f, -4f, 6.6f, 58f);
    private static readonly Orbit Overview = Orbit.FromDegrees(new Vector3(0f, 0.05f, 0f), 152f, -9f, 5.7f, 44f);

    private Orbit orbit;
    private Orbit speed;
    private Orbit leftOrbit;
    private float driftTime;
    private float leavingTime = LeaveTime;
    private bool isInside;

    /// <summary>Whether the picture comes from this camera.</summary>
    public bool IsActive => isInside || leavingTime < LeaveTime;

    public Pose Pose { get; private set; }

    /// <summary>The vertical angle of view in radians.</summary>
    public float FieldOfView { get; private set; }

    /// <summary>Must be called in every frame.</summary>
    /// <param name="isOccupied">Whether the car stands in the workshop.</param>
    /// <param name="car">The pose of the car as it is drawn.</param>
    /// <param name="look">Looks around, X to the right and Y upwards, each from -1 to 1.</param>
    /// <param name="chase">The usual camera, to which this one returns.</param>
    /// <param name="chaseFieldOfView">Its vertical angle of view in radians.</param>
    /// <param name="deltaTime">The time since the last frame in seconds.</param>
    public void Update(
        bool isOccupied, in Pose car, Vector2 look, in Pose chase, float chaseFieldOfView, float deltaTime)
    {
        if (isOccupied && !isInside)
        {
            orbit = EntryOrbit;
            speed = default;
            driftTime = 0f;
        }
        else if (!isOccupied && isInside)
        {
            leftOrbit = orbit with { Yaw = MathF.IEEERemainder(orbit.Yaw, MathF.Tau) };
            leavingTime = 0f;
        }

        isInside = isOccupied;

        if (!IsActive)
        {
            return;
        }

        var forward = Vector3.Transform(-Vector3.UnitZ, car.Orientation);
        var carYaw = MathF.Atan2(-forward.X, -forward.Z);

        if (isInside)
        {
            driftTime += deltaTime;
            Move(
                Overview with
                {
                    Yaw = Overview.Yaw + MathF.Sin(driftTime * DriftRate) * DriftYaw - look.X * LookYaw,
                    Pitch = Overview.Pitch + look.Y * LookPitch
                },
                deltaTime);
        }
        else
        {
            leavingTime += deltaTime;
            var share = Math.Clamp(leavingTime / LeaveTime, 0f, 1f);
            orbit = Orbit.Lerp(
                leftOrbit,
                Orbit.From(chase, chaseFieldOfView, car.Position, carYaw),
                share * share * (3f - 2f * share));
        }

        (Pose, FieldOfView) = (orbit.GetPose(car.Position, carYaw), orbit.FieldOfView);
    }

    private void Move(in Orbit target, float deltaTime)
    {
        // Small steps keep the spring stable after a long frame.
        var count = Math.Max((int)MathF.Ceiling(deltaTime / MaxStep), 1);
        var step = deltaTime / count;

        for (var i = 0; i < count; i++)
        {
            speed += ((target - orbit) * Stiffness - speed * Damping) * step;
            orbit += speed * step;
        }
    }

    /// <summary>A place on a sphere around a part of the car. All angles are in radians.</summary>
    /// <param name="Target">Where the camera looks, relative to the car: right, up and back.</param>
    /// <param name="Yaw">0 behind the car, pi in front of it.</param>
    /// <param name="Pitch">Negative if the camera looks down.</param>
    /// <param name="Distance">The distance to the target in meters.</param>
    /// <param name="FieldOfView">The vertical angle of view.</param>
    private readonly record struct Orbit(
        Vector3 Target, float Yaw, float Pitch, float Distance, float FieldOfView)
    {
        public static Orbit FromDegrees(
            Vector3 target, float yaw, float pitch, float distance, float fieldOfView) => new(
            target,
            float.DegreesToRadians(yaw),
            float.DegreesToRadians(pitch),
            distance,
            float.DegreesToRadians(fieldOfView));

        public static Orbit operator +(in Orbit a, in Orbit b) => new(
            a.Target + b.Target, a.Yaw + b.Yaw, a.Pitch + b.Pitch, a.Distance + b.Distance,
            a.FieldOfView + b.FieldOfView);

        public static Orbit operator -(in Orbit a, in Orbit b) => a + b * -1f;

        public static Orbit operator *(in Orbit a, float factor) => new(
            a.Target * factor, a.Yaw * factor, a.Pitch * factor, a.Distance * factor, a.FieldOfView * factor);

        public static Orbit Lerp(in Orbit from, in Orbit to, float share) => from + (to - from) * share;

        /// <summary>Describes a camera that looks at the car, on the shorter way from the front.</summary>
        public static Orbit From(in Pose camera, float fieldOfView, WorldPosition car, float carYaw)
        {
            var forward = Vector3.Transform(-Vector3.UnitZ, camera.Orientation);
            var offset = camera.Position - car;
            var distance = offset.Length();
            var toCar = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -carYaw);

            return new Orbit(
                Vector3.Transform(offset + forward * distance, toCar),
                MathF.IEEERemainder(MathF.Atan2(-forward.X, -forward.Z) - carYaw, MathF.Tau),
                MathF.Asin(Math.Clamp(forward.Y, -1f, 1f)),
                distance,
                fieldOfView);
        }

        public Pose GetPose(WorldPosition car, float carYaw)
        {
            var orientation = Quaternion.CreateFromYawPitchRoll(carYaw + Yaw, Pitch, roll: 0f);
            var target = Vector3.Transform(Target, Quaternion.CreateFromAxisAngle(Vector3.UnitY, carYaw));

            return new Pose(car + target + Vector3.Transform(Vector3.UnitZ, orientation) * Distance, orientation);
        }
    }
}
