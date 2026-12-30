using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>
/// Swings around the car in the workshop like on a spring, from one part to the next. A new target can be set at any
/// time, also while it moves.
/// </summary>
internal sealed class WorkshopCamera
{
    // A little less damping than needed to stop without swinging, so that it arrives with some life.
    private const float Stiffness = 105f;
    private const float Damping = 16f;
    private const float MaxStep = 1f / 120f;

    // While nothing happens, the camera drifts slowly from side to side.
    private const float DriftYaw = 7f * MathF.PI / 180f;
    private const float DriftRate = 0.35f;

    private const float LookYaw = 70f * MathF.PI / 180f;
    private const float LookPitch = 14f * MathF.PI / 180f;

    // The camera never comes closer to the car than this ellipse around its middle, in meters.
    private const float ClearanceAcross = 1.7f;
    private const float ClearanceAlong = 3f;

    // The lowest place relative to the middle of the car, so that it never touches the floor while it swings.
    private const float MinHeight = -0.2f;

    // The way back behind the car in seconds.
    private const float LeaveTime = 0.75f;

    private static readonly Orbit EntryOrbit = Orbit.FromDegrees(new Vector3(0f, 0.3f, 0f), 235f, -4f, 6.6f, 58f);

    // Where the camera is, in the order of the views.
    private static readonly Orbit[] Orbits =
    [
        Orbit.FromDegrees(new Vector3(0f, 0.1f, -1.4f), 158f, -27f, 3.1f, 42f),
        Orbit.FromDegrees(new Vector3(0.3f, 0.1f, -1.4f), 204f, -31f, 2.7f, 38f),
        Orbit.FromDegrees(new Vector3(0f, 0.1f, 0.1f), 97f, -9f, 3.7f, 40f),
        Orbit.FromDegrees(new Vector3(0.8f, -0.18f, 1.3f), 52f, -3f, 2.2f, 36f),
        Orbit.FromDegrees(new Vector3(-0.8f, -0.18f, -1.3f), 246f, -3f, 1.9f, 34f),
        Orbit.FromDegrees(new Vector3(0f, -0.1f, -0.5f), 142f, -2f, 4.3f, 38f),
        Orbit.FromDegrees(new Vector3(0f, -0.1f, 1.9f), 24f, -6f, 2.9f, 38f),
        Orbit.FromDegrees(new Vector3(0f, 0.05f, 0f), 152f, -9f, 5.7f, 44f),
        Orbit.FromDegrees(new Vector3(0.43f, 0f, 0.55f), 128f, -11f, 5.2f, 42f),
        Orbit.FromDegrees(new Vector3(0.85f, -0.15f, -0.9f), 106f, -6f, 2.7f, 36f),
        Orbit.FromDegrees(new Vector3(-0.45f, 0.25f, 2.05f), 32f, -13f, 3.1f, 40f),
        Orbit.FromDegrees(new Vector3(0.36f, 0.1f, -1.05f), 156f, -26f, 3.2f, 42f),
        Orbit.FromDegrees(new Vector3(0.43f, -0.2f, 0.55f), 126f, -7f, 4.9f, 42f)
    ];

    private Orbit orbit;
    private Orbit speed;
    private Orbit leftOrbit;
    private float driftTime;
    private float leavingTime = LeaveTime;
    private bool isInside;

    /// <summary>What to show. Can change at any time.</summary>
    public WorkshopView View { get; set; } = WorkshopView.Overview;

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
            var target = Orbits[(int)View];

            // Around the car on the shorter way.
            var yaw = orbit.Yaw + MathF.IEEERemainder(target.Yaw - orbit.Yaw, MathF.Tau);
            Move(
                target with
                {
                    Yaw = yaw + MathF.Sin(driftTime * DriftRate) * DriftYaw - look.X * LookYaw,
                    Pitch = target.Pitch + look.Y * LookPitch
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
            var back = Quaternion.CreateFromYawPitchRoll(Yaw, Pitch, roll: 0f);
            var place = Target + Vector3.Transform(Vector3.UnitZ, back) * Distance;
            var across = place.X / ClearanceAcross;
            var along = place.Z / ClearanceAlong;
            var nearness = MathF.Sqrt(across * across + along * along);

            // On its way from one side to the other, it swings around the car instead of through it.
            if (nearness < 1f)
            {
                place = new Vector3(place.X / nearness, place.Y, place.Z / nearness);
            }

            place.Y = MathF.Max(place.Y, MinHeight);

            return new Pose(
                car + Vector3.Transform(place, Quaternion.CreateFromAxisAngle(Vector3.UnitY, carYaw)), orientation);
        }
    }
}
