using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Effects;

/// <summary>
/// The two exhaust pipes of a car. Blue flames burn during the boost. The engine backfires when it shifts up and when
/// the driver lifts the throttle.
/// </summary>
/// <param name="vehicle">The car.</param>
/// <param name="settings">How the flames look.</param>
internal sealed class Exhaust(Vehicle vehicle, ExhaustSettings settings)
{
    /// <summary>The most flames that <see cref="WriteFlames"/> writes.</summary>
    public const int MaxFlameCount = PipeCount * 2 * LayersPerFlame;

    private const int PipeCount = 2;
    private const int LayersPerFlame = 3;

    // The distance of the pipes from the middle of the car, and their height above the bottom of the body.
    private const float PipeOffset = 0.5f;
    private const float PipeHeight = 0.1f;

    // How far behind the body the light is, so that it reaches the road as well as the back of the car.
    private const float LightDistance = 0.8f;
    private const float LightRange = 9f;

    // Weaker flames are not drawn.
    private const float MinVisibleStrength = 0.01f;

    // How quickly boost flames grow and vanish, and how much and how quickly they change in 1/s.
    private const float IgnitionRate = 25f;
    private const float FlickerRate = 60f;
    private const float FlickerAmount = 0.35f;

    // In seconds.
    private const float BackfireDuration = 0.12f;
    private const float MinTimeBetweenPops = 0.07f;
    private const float MaxTimeBetweenPops = 0.16f;
    private const float MinTimeBetweenBackfires = 0.5f;

    // Lifting the throttle causes up to this many pops in a row.
    private const int MaxPops = 3;

    // The driver has lifted the throttle once it falls from the upper to the lower value.
    private const float PressedThrottle = 0.5f;
    private const float LiftedThrottle = 0.1f;

    private const float SparkSpeed = 5f;
    private const float SparkSpread = 1.8f;
    private const float MinSparkLifetime = 0.15f;
    private const float MaxSparkLifetime = 0.5f;

    private static readonly Vector3 BoostColor = new(0.06f, 0.22f, 1f);
    private static readonly Vector3 BoostCoreColor = new(0.25f, 0.55f, 1f);
    private static readonly Vector3 BackfireColor = new(1f, 0.3f, 0.04f);
    private static readonly Vector3 BackfireCoreColor = new(1f, 0.7f, 0.3f);

    private readonly Random random = new();
    private float boostStrength;
    private float flicker = 1f;
    private float backfireStrength;
    private float timeSinceBackfire = MinTimeBetweenBackfires;
    private float timeToNextPop;
    private int remainingPops;
    private int previousGear = vehicle.Gear;
    private bool isThrottlePressed;

    /// <summary>Can be replaced at any time.</summary>
    public ExhaustSettings Settings { get; set; } = settings;

    /// <summary>How strongly the boost burns, from 0 to 1.</summary>
    public float BoostStrength => boostStrength;

    /// <summary>The strength from 0 to 1 if the engine backfired in the last step, otherwise 0.</summary>
    public float PopStrength { get; private set; }

    /// <summary>Must be called after every step of the simulation.</summary>
    /// <param name="particles">Receives the sparks.</param>
    public void Step(ParticleSystem particles)
    {
        var target = vehicle.IsBoosting ? 1f : 0f;
        boostStrength += (target - boostStrength) * IgnitionRate * PhysicsWorld.TimeStep;
        flicker += (1f - FlickerAmount * random.NextSingle() - flicker) * FlickerRate * PhysicsWorld.TimeStep;
        backfireStrength = MathF.Max(backfireStrength - PhysicsWorld.TimeStep / BackfireDuration, 0f);
        timeSinceBackfire += PhysicsWorld.TimeStep;
        timeToNextPop -= PhysicsWorld.TimeStep;
        PopStrength = 0f;

        DetectBackfire();

        if (remainingPops > 0 && timeToNextPop <= 0f)
        {
            Pop(particles);
        }
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <param name="flames">Receives the flames. Needs room for <see cref="MaxFlameCount"/>.</param>
    /// <returns>The number of flames.</returns>
    public int WriteFlames(WorldPosition cameraPosition, float interpolationAmount, Span<ParticleInstance> flames)
    {
        var body = vehicle.GetInterpolatedPose(interpolationAmount);
        var back = Vector3.Transform(Vector3.UnitZ, body.Orientation);
        var count = 0;

        for (var i = 0; i < PipeCount; i++)
        {
            var pipe = body.Position - cameraPosition + GetPipeOffset(i, body.Orientation);
            var boost = boostStrength * flicker;

            count += WriteFlame(
                pipe, back * (Settings.BoostFlameLength * boost), boost, BoostColor, BoostCoreColor, flames[count..]);
            count += WriteFlame(
                pipe,
                back * (Settings.BackfireLength * backfireStrength),
                backfireStrength,
                BackfireColor,
                BackfireCoreColor,
                flames[count..]);
        }

        return count;
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <param name="light">The light of both pipes together.</param>
    /// <returns>False if there are no flames.</returns>
    public bool TryGetLight(WorldPosition cameraPosition, float interpolationAmount, out SpotLight light)
    {
        var color = BoostColor * (boostStrength * flicker) + BackfireColor * backfireStrength;

        if (color.X < MinVisibleStrength && color.Z < MinVisibleStrength)
        {
            light = default;
            return false;
        }

        var body = vehicle.GetInterpolatedPose(interpolationAmount);
        var offset = GetPipeOffset(pipe: 0, body.Orientation) + GetPipeOffset(pipe: 1, body.Orientation);
        var back = Vector3.Transform(Vector3.UnitZ, body.Orientation);

        // The cosines are below those of all angles, so the cone contains every direction.
        light = new SpotLight(
            body.Position - cameraPosition + offset / PipeCount + back * LightDistance,
            back,
            color * Settings.LightBrightness,
            LightRange,
            OuterCosine: -3f,
            InnerCosine: -2f);

        return true;
    }

    private void DetectBackfire()
    {
        var throttle = vehicle.IsBoosting ? 1f : vehicle.Input.Throttle;
        var hasShiftedUp = previousGear > 0 && vehicle.Gear > previousGear && throttle >= PressedThrottle;
        var hasLifted = isThrottlePressed && throttle <= LiftedThrottle;

        previousGear = vehicle.Gear;
        isThrottlePressed = throttle >= PressedThrottle || (isThrottlePressed && !hasLifted);

        var redline = vehicle.Settings.RedlineRpm * MathF.Tau / 60f;
        hasLifted &= vehicle.EngineSpeed >= Settings.BackfireMinEngineSpeed * redline;

        if ((hasShiftedUp || hasLifted) &&
            timeSinceBackfire >= MinTimeBetweenBackfires &&
            random.NextSingle() < Settings.BackfireChance)
        {
            remainingPops = hasLifted ? random.Next(1, MaxPops + 1) : 1;
            timeToNextPop = 0f;
            timeSinceBackfire = 0f;
        }
    }

    private void Pop(ParticleSystem particles)
    {
        remainingPops--;
        timeToNextPop = float.Lerp(MinTimeBetweenPops, MaxTimeBetweenPops, random.NextSingle());
        backfireStrength = float.Lerp(0.6f, 1f, random.NextSingle());
        PopStrength = backfireStrength;

        var body = vehicle.Body;
        var back = Vector3.Transform(Vector3.UnitZ, body.Pose.Orientation);

        for (var count = (int)(Settings.SparksPerBackfire + random.NextSingle()); count > 0; count--)
        {
            var pipe = GetPipeOffset(random.Next(PipeCount), body.Pose.Orientation);
            var spread = new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()) * 2f - Vector3.One;

            particles.Add(
                ParticleKind.Spark,
                body.Pose.Position + pipe,
                body.LinearVelocity + back * (SparkSpeed * random.NextSingle()) + spread * SparkSpread,
                float.Lerp(MinSparkLifetime, MaxSparkLifetime, random.NextSingle()));
        }
    }

    /// <returns>The end of a pipe relative to the center of the body.</returns>
    private Vector3 GetPipeOffset(int pipe, Quaternion orientation)
    {
        var side = pipe == 0 ? -PipeOffset : PipeOffset;
        var height = PipeHeight - vehicle.Settings.BodyHeight / 2f;

        return Vector3.Transform(new Vector3(side, height, vehicle.Settings.BodyLength / 2f), orientation);
    }

    /// <summary>Adds layers that are thinner, shorter and brighter towards the middle.</summary>
    /// <returns>The number of layers.</returns>
    private int WriteFlame(
        Vector3 pipe,
        Vector3 length,
        float strength,
        Vector3 color,
        Vector3 coreColor,
        Span<ParticleInstance> layers)
    {
        if (strength < MinVisibleStrength)
        {
            return 0;
        }

        layers[0] = CreateLayer(pipe, length, lengthShare: 1f, radius: 0.13f, color, strength * 0.6f);
        layers[1] = CreateLayer(pipe, length, lengthShare: 0.75f, radius: 0.085f, color * 1.5f, strength);
        layers[2] = CreateLayer(pipe, length, lengthShare: 0.5f, radius: 0.045f, coreColor * 2f, strength);

        return LayersPerFlame;
    }

    private ParticleInstance CreateLayer(
        Vector3 pipe,
        Vector3 length,
        float lengthShare,
        float radius,
        Vector3 color,
        float opacity)
    {
        var stretch = length * lengthShare;

        return new ParticleInstance(
            pipe + stretch / 2f,
            radius,
            stretch,
            new Vector4(color * Settings.FlameBrightness, opacity),
            Ground: Vector4.Zero,
            IsLit: 0);
    }
}
