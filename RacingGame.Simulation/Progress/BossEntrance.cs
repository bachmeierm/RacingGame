using System.Numerics;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Progress;

/// <summary>
/// Mara races down the end of the canyon towards the player, slides sideways and stops right in front of them with
/// smoking tires. She follows a fixed plan, so that the camera knows where she will be.
/// </summary>
public sealed class BossEntrance
{
    // All times in seconds, the speed in m/s.
    public const float ApproachTime = 2.3f;
    public const float SlideTime = 1.5f;
    public const float StopTime = ApproachTime + SlideTime;
    public const float Duration = 7f;
    private const float Speed = 25f;

    // Turning takes a little less time than stopping. She ends across the road with her window towards the player.
    private const float TurnTime = 1.25f;
    private const float FinalYaw = -97f * MathF.PI / 180f;

    // The distance of the player from the end of the road, and between the middles of both cars, in meters.
    private const float PlayerDistance = 30f;
    private const float FaceOffDistance = 6.2f;

    private const float BurnoutTime = StopTime + 0.15f;

    private readonly Vehicle player;
    private readonly Vehicle mara;
    private readonly Pose stage;

    /// <summary>Puts both cars on the road.</summary>
    /// <param name="canyon">Its last 110 meters have to be straight.</param>
    /// <param name="player">The car of the player.</param>
    /// <param name="mara">Her car.</param>
    public BossEntrance(Road canyon, Vehicle player, Vehicle mara)
    {
        this.player = player;
        this.mara = mara;
        var end = canyon.Samples[^1].Distance;
        stage = GetPose(canyon, end - PlayerDistance - FaceOffDistance);

        var facesHer = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI);
        var place = GetPose(canyon, end - PlayerDistance);
        player.Reset(place with { Orientation = place.Orientation * facesHer }, Vector3.Zero);

        var start = GetPose(canyon, end - PlayerDistance - FaceOffDistance - GetRemainingDistance(0f));
        mara.Reset(start, Forward * Speed);
    }

    /// <summary>In seconds since it began.</summary>
    public float Time { get; private set; }

    public bool IsOver => Time >= Duration;

    /// <summary>Where she stops, in the direction in which she comes.</summary>
    public Pose Stage => stage;

    private Vector3 Forward => Vector3.Transform(-Vector3.UnitZ, stage.Orientation);

    /// <summary>Must be called before every step of the world.</summary>
    public void Step()
    {
        Time += PhysicsWorld.TimeStep;
        player.Input = Driver.Waiting;
        mara.Input = GetInput(Time);

        if (Time > StopTime)
        {
            return;
        }

        // The springs and the slope decide about her height and how she leans.
        var pose = mara.Body.Pose;
        var forward = Vector3.Transform(-Vector3.UnitZ, pose.Orientation);
        var yaw = MathF.Atan2(-forward.X, -forward.Z);
        var stageYaw = MathF.Atan2(-Forward.X, -Forward.Z);
        var missingYaw = MathF.IEEERemainder(stageYaw + GetYaw(Time) - yaw, MathF.Tau);
        var way = stage.Position - pose.Position - Forward * GetRemainingDistance(Time);
        mara.Guide(way / PhysicsWorld.TimeStep, missingYaw / PhysicsWorld.TimeStep);
    }

    /// <returns>How far she is from the place where she stops.</returns>
    private static float GetRemainingDistance(float time)
    {
        var remainingSlide = Math.Clamp((StopTime - time) / SlideTime, 0f, 1f);

        return Speed * MathF.Max(ApproachTime - time, 0f) +
               Speed * SlideTime / 2f * remainingSlide * remainingSlide;
    }

    private static float GetYaw(float time)
    {
        var share = Math.Clamp((time - ApproachTime) / TurnTime, 0f, 1f);

        return FinalYaw * share * share * (3f - 2f * share);
    }

    private static VehicleInput GetInput(float time)
    {
        if (time < ApproachTime)
        {
            return new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
        }

        if (time < BurnoutTime)
        {
            return new VehicleInput(Throttle: 0f, Brake: 0f, Steering: 0f, Handbrake: true);
        }

        // She lifts the throttle twice, which lets her car backfire.
        var lifts = time is (>= 5.2f and < 5.4f) or (>= 6.1f and < 6.3f);

        return new VehicleInput(Throttle: lifts ? 0f : 1f, Brake: 0f, Steering: 0f, Burnout: true);
    }

    /// <param name="canyon">The road.</param>
    /// <param name="distance">The distance from the start of the road.</param>
    private static Pose GetPose(Road canyon, float distance)
    {
        var index = canyon.Samples.Length - 1;

        while (index > 0 && canyon.Samples[index].Distance > distance)
        {
            index--;
        }

        return canyon.Samples[index].GetPose(Vehicle.RecoveryHeight);
    }
}
