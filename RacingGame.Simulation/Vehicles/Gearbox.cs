using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Vehicles;

/// <summary>
/// Derives gear and engine speed from the speed of the vehicle. They are only shown and heard, the
/// <see cref="Drivetrain"/> does not know them.
/// </summary>
internal sealed class Gearbox
{
    public const int GearCount = 6;

    private const float RadiansPerSecondPerRpm = MathF.Tau / 60f;

    // It shifts down if the engine then stays below these shares of the redline. They are far enough below 1 that it
    // does not shift up again at once.
    private const float CoastingDownshift = 0.5f;
    private const float ThrottleDownshift = 0.7f;

    // The clutch slips while the vehicle starts to move, so that the engine revs up to this share of the redline.
    private const float LaunchShare = 0.5f;

    // How quickly the engine follows the wheels after shifting in 1/s.
    private const float EngineRate = 12f;

    // In m/s. The distance between both keeps a standing vehicle from changing the direction.
    private const float ReverseSpeed = -0.5f;
    private const float StandstillSpeed = -0.1f;

    // The speed at which each gear reaches the redline in m/s, starting with the first gear.
    private readonly float[] topSpeeds = new float[GearCount];

    private float idleSpeed;
    private float redline;
    private float reverseTopSpeed;
    private float shiftTime;
    private float timeSinceShift;

    public Gearbox(VehicleSettings settings)
    {
        Apply(settings);
        Reset();
    }

    /// <summary>From 1 to <see cref="GearCount"/>, or <see cref="Vehicle.ReverseGear"/>.</summary>
    public int Gear { get; private set; }

    /// <summary>In rad/s.</summary>
    public float EngineSpeed { get; private set; }

    /// <summary>How far the throttle is open, from 0 to 1. It closes for a moment after shifting.</summary>
    public float EngineLoad { get; private set; }

    public void Apply(VehicleSettings settings)
    {
        idleSpeed = settings.IdleRpm * RadiansPerSecondPerRpm;
        redline = settings.RedlineRpm * RadiansPerSecondPerRpm;
        reverseTopSpeed = settings.ReverseTopSpeedKmh / 3.6f;
        shiftTime = settings.ShiftTime;

        // Every gear is longer than the one before by the same factor. The last one leaves room for the boost.
        var first = settings.FirstGearTopSpeedKmh / 3.6f;
        var last = MathF.Max(settings.TopSpeedKmh, settings.BoostTopSpeedKmh) / 3.6f;

        for (var i = 0; i < GearCount; i++)
        {
            topSpeeds[i] = first * MathF.Pow(last / first, i / (GearCount - 1f));
        }
    }

    public void Reset()
    {
        Gear = 1;
        EngineSpeed = idleSpeed;
        EngineLoad = 0f;
        timeSinceShift = shiftTime;
    }

    /// <summary>Advances by one step of the simulation.</summary>
    /// <param name="forwardSpeed">The speed in m/s, negative while driving backwards.</param>
    /// <param name="input">The pedals. In a burnout, nothing slows down the engine.</param>
    public void Update(float forwardSpeed, in VehicleInput input)
    {
        timeSinceShift += PhysicsWorld.TimeStep;

        if (forwardSpeed < ReverseSpeed)
        {
            Gear = Vehicle.ReverseGear;
        }
        else if (Gear == Vehicle.ReverseGear)
        {
            Gear = forwardSpeed > StandstillSpeed ? 1 : Gear;
        }
        else if (timeSinceShift >= shiftTime)
        {
            Shift(forwardSpeed, input.Throttle);
        }

        var isReverse = Gear == Vehicle.ReverseGear;
        var wheelShare = isReverse ? -forwardSpeed / reverseTopSpeed : forwardSpeed / topSpeeds[Gear - 1];
        var launchShare = isReverse ? input.Brake : Gear == 1 ? input.Throttle : 0f;
        var target = redline * MathF.Max(wheelShare, launchShare * (input.Burnout ? 1f : LaunchShare));

        EngineLoad = timeSinceShift < shiftTime ? 0f : isReverse ? input.Brake : input.Throttle;
        EngineSpeed += (Math.Clamp(target, idleSpeed, redline) - EngineSpeed) * EngineRate * PhysicsWorld.TimeStep;
    }

    private void Shift(float forwardSpeed, float throttle)
    {
        var downshift = float.Lerp(CoastingDownshift, ThrottleDownshift, throttle);

        if (Gear < GearCount && forwardSpeed >= topSpeeds[Gear - 1])
        {
            Gear++;
            timeSinceShift = 0f;
        }
        else if (Gear > 1 && forwardSpeed < downshift * topSpeeds[Gear - 2])
        {
            Gear--;
            timeSinceShift = 0f;
        }
    }
}
