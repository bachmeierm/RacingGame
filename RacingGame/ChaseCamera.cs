using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>
/// Follows a vehicle from behind. It looks where the vehicle moves, not where it points, so a drift is visible.
/// </summary>
/// <remarks>
/// The horizontal position is tied to the vehicle and only angles, height and distance lag behind. A lagging position
/// would turn every irregular frame time into a visible jitter of the vehicle.
/// </remarks>
internal sealed class ChaseCamera(ChaseCameraSettings settings)
{
    // Closer to vertical than this, the vehicle has no useful heading.
    private const float MinHorizontalLength = 0.2f;

    // Between these speeds in m/s the camera changes from the heading to the direction of movement. Backwards it only
    // does so faster than any vehicle drives in reverse, which means that the vehicle spins.
    private const float MinForwardSpeed = 2f;
    private const float MaxForwardSpeed = 6f;
    private const float MinBackwardSpeed = 16f;
    private const float MaxBackwardSpeed = 22f;

    // The height lags behind on bumps, but in a long fall the vehicle must not leave the picture.
    private const float MaxHeightLag = 1f;

    // The camera keeps this distance to surfaces in meters. After an obstacle it moves back at this speed in m/s.
    private const float SurfaceDistance = 0.4f;
    private const float ReturnSpeed = 6f;

    private const float MaxLookYaw = MathF.PI;
    private const float MaxLookUp = 12f * MathF.PI / 180f;
    private const float MaxLookDown = 30f * MathF.PI / 180f;

    private bool isPlaced;
    private float heading;
    private float yaw;
    private float speed;
    private float boost;
    private double height;
    private float freeDistance;
    private Vector2 look;

    /// <summary>Can be replaced at any time.</summary>
    public ChaseCameraSettings Settings { get; set; } = settings;

    public Pose Pose { get; private set; }

    /// <summary>The vertical angle of view in radians.</summary>
    public float FieldOfView { get; private set; }

    /// <summary>Moves the camera directly behind the vehicle with the next update.</summary>
    public void Reset()
    {
        isPlaced = false;
    }

    /// <param name="world">The camera does not enter its surfaces.</param>
    /// <param name="vehicle">The pose of the vehicle as it is drawn.</param>
    /// <param name="velocity">The velocity of the vehicle.</param>
    /// <param name="isBoosting">True while the vehicle uses its boost.</param>
    /// <param name="lookInput">Looks around, X to the right and Y upwards, each from -1 to 1.</param>
    /// <param name="deltaTime">The time since the last update in seconds.</param>
    public void Update(
        GameWorld world,
        in Pose vehicle,
        Vector3 velocity,
        bool isBoosting,
        Vector2 lookInput,
        float deltaTime)
    {
        UpdateHeading(vehicle.Orientation);

        var horizontalVelocity = new Vector2(velocity.X, velocity.Z);
        var targetYaw = heading + GetSlideAngle(horizontalVelocity);
        var targetSpeed = horizontalVelocity.Length();
        var targetBoost = isBoosting ? 1f : 0f;

        if (!isPlaced)
        {
            isPlaced = true;
            yaw = targetYaw;
            speed = targetSpeed;
            boost = targetBoost;
            height = vehicle.Position.Y;
            look = lookInput;
            freeDistance = float.PositiveInfinity;
        }

        var turn = MathF.IEEERemainder(targetYaw - yaw, MathF.Tau);
        yaw = MathF.IEEERemainder(yaw + turn * GetShare(Settings.TurnRate, deltaTime), MathF.Tau);
        speed = float.Lerp(speed, targetSpeed, GetShare(Settings.SpeedRate, deltaTime));
        boost = float.Lerp(boost, targetBoost, GetShare(Settings.BoostRate, deltaTime));
        height = double.Lerp(height, vehicle.Position.Y, GetShare(Settings.HeightRate, deltaTime));
        height = Math.Clamp(height, vehicle.Position.Y - MaxHeightLag, vehicle.Position.Y + MaxHeightLag);
        look = Vector2.Lerp(look, lookInput, GetShare(Settings.LookRate, deltaTime));

        freeDistance += ReturnSpeed * deltaTime;
        Place(world, vehicle.Position);
    }

    /// <returns>The share of a difference that disappears in the given time, independent of the frame rate.</returns>
    private static float GetShare(float rate, float deltaTime) => 1f - MathF.Exp(-rate * deltaTime);

    /// <returns>The yaw of a camera that looks along the direction.</returns>
    private static float GetYaw(float x, float z) => MathF.Atan2(-x, -z);

    private static float SmoothStep(float from, float to, float value)
    {
        var share = Math.Clamp((value - from) / (to - from), 0f, 1f);
        return share * share * (3f - 2f * share);
    }

    private void UpdateHeading(Quaternion orientation)
    {
        var forward = Vector3.Transform(-Vector3.UnitZ, orientation);

        if (new Vector2(forward.X, forward.Z).Length() > MinHorizontalLength)
        {
            heading = GetYaw(forward.X, forward.Z);
        }
    }

    /// <returns>The part of the angle between heading and movement that the camera follows.</returns>
    private float GetSlideAngle(Vector2 velocity)
    {
        var slide = MathF.IEEERemainder(GetYaw(velocity.X, velocity.Y) - heading, MathF.Tau);
        var isForward = MathF.Abs(slide) < MathF.PI / 2f;

        return slide * (isForward
            ? SmoothStep(MinForwardSpeed, MaxForwardSpeed, velocity.Length())
            : SmoothStep(MinBackwardSpeed, MaxBackwardSpeed, velocity.Length()));
    }

    private void Place(GameWorld world, WorldPosition vehicle)
    {
        var speedShare = Math.Clamp(speed * 3.6f / Settings.FullSpeedKmh, 0f, 1f);
        var distance = Settings.Distance + Settings.ExtraDistance * speedShare + Settings.BoostDistance * boost;
        var pitch = look.Y * (look.Y > 0f ? MaxLookUp : MaxLookDown) - float.DegreesToRadians(Settings.PitchDegrees);

        // Turning to the right is a negative rotation.
        var orientation = Quaternion.CreateFromYawPitchRoll(yaw - look.X * MaxLookYaw, pitch, roll: 0f);
        var target = new WorldPosition(vehicle.X, height + Settings.TargetHeight, vehicle.Z);

        var backwards = Vector3.Transform(Vector3.UnitZ, orientation);

        if (world.TryCastRay(target, backwards, distance + SurfaceDistance, out var hit))
        {
            freeDistance = MathF.Min(freeDistance, MathF.Max(hit.Distance - SurfaceDistance, 0f));
        }

        freeDistance = MathF.Min(freeDistance, distance);
        Pose = new Pose(target + backwards * freeDistance, orientation);
        FieldOfView = float.DegreesToRadians(
            Settings.FieldOfViewDegrees +
            Settings.ExtraFieldOfViewDegrees * speedShare +
            Settings.BoostFieldOfViewDegrees * boost);
    }
}
