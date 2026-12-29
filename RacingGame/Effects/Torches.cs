using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Roads;

namespace RacingGame.Effects;

/// <summary>
/// Fountains of sparks that form a gate at the start and one at the finish of a duel. They stand at the foot of the
/// barriers and have no collision, so that they never decide a duel.
/// </summary>
internal sealed class Torches(Road road, Race race, TorchSettings settings)
{
    /// <summary>The number of torches, and the most that <see cref="WriteLights"/> writes.</summary>
    public const int Count = 2 * TorchesPerGate;

    private const int TorchesPerGate = 4;

    // The distance between the two pairs of a gate in samples of the road.
    private const int PairDistance = 8;

    // The distance from the edge of the slab, which continues below the barrier.
    private const float DistanceToEdge = 0.65f;

    private const float TubeRadius = 0.07f;
    private const float TubeHeight = 0.4f;

    // Above the tube, where the sparks are the densest.
    private const float LightHeight = 1.2f;

    // Between these distances to the camera in meters, a gate goes out. Only one of them is ever close.
    private const float FadeStart = 350f;
    private const float FadeEnd = 450f;

    // Sparks live up to this share of the time that they would need to fall back to the ground.
    private const float MinLifetime = 0.35f;
    private const float MaxLifetime = 0.8f;
    private const float MinSparkSpeed = 0.6f;

    private const float SmokeSpeed = 1.5f;
    private const float MinSmokeLifetime = 2f;
    private const float MaxSmokeLifetime = 3.5f;

    // How much the light changes, and how many times per second.
    private const float FlickerAmount = 0.35f;
    private const float FlickerRate = 18f;

    private static readonly Vector3 LightColor = new(1f, 0.48f, 0.14f);
    private static readonly Vector3 TubeColor = new(0.04f, 0.04f, 0.045f);

    private readonly Random random = new();
    private readonly float[] flicker = new float[Count];

    /// <summary>Can be replaced at any time.</summary>
    public TorchSettings Settings { get; set; } = settings;

    /// <summary>Creates the sparks and the smoke of one step of the simulation.</summary>
    public void Step(ParticleSystem particles, WorldPosition cameraPosition)
    {
        for (var i = 0; i < Count; i++)
        {
            var target = 1f + (random.NextSingle() * 2f - 1f) * FlickerAmount;
            flicker[i] = float.Lerp(flicker[i], target, FlickerRate * PhysicsWorld.TimeStep);

            var position = GetPosition(i, TubeHeight, out var up);

            if (GetVisibility(position, cameraPosition) > 0f)
            {
                AddParticles(particles, position, up, GetSurge(IsAtFinish(i)));
            }
        }
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="lights">Receives the lights. Needs room for <see cref="Count"/>.</param>
    /// <returns>The number of lights. Torches that are far away have none.</returns>
    public int WriteLights(WorldPosition cameraPosition, Span<SpotLight> lights)
    {
        var count = 0;

        for (var i = 0; i < Count; i++)
        {
            var position = GetPosition(i, LightHeight, out _);
            var visibility = GetVisibility(position, cameraPosition);

            if (visibility > 0f)
            {
                var brightness = Settings.LightBrightness * visibility * flicker[i] * GetSurge(IsAtFinish(i));

                // The cosines are below those of all angles, so the cone contains every direction.
                lights[count++] = new SpotLight(
                    position - cameraPosition,
                    Vector3.UnitY,
                    LightColor * brightness,
                    Settings.LightRange,
                    OuterCosine: -3f,
                    InnerCosine: -2f);
            }
        }

        return count;
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="instances">Receives one box for each torch.</param>
    public void WriteInstances(WorldPosition cameraPosition, Span<BoxInstance> instances)
    {
        for (var i = 0; i < Count; i++)
        {
            var position = GetPosition(i, TubeHeight / 2f, out _) - cameraPosition;
            var rotation = road.Samples[GetSample(i)].GetPose(height: 0f).Orientation;
            instances[i] = new BoxInstance(
                position, rotation, new Vector3(TubeRadius, TubeHeight / 2f, TubeRadius), TubeColor);
        }
    }

    private static bool IsAtFinish(int index) => index >= TorchesPerGate;

    private static float GetVisibility(WorldPosition position, WorldPosition cameraPosition)
    {
        var distance = (position - cameraPosition).Length();
        return Math.Clamp((FadeEnd - distance) / (FadeEnd - FadeStart), 0f, 1f);
    }

    /// <summary>The first pair of a gate stands on the line, the second one behind it.</summary>
    private int GetSample(int index)
    {
        var line = IsAtFinish(index) ? race.FinishSample : race.StartLineSample;
        return Math.Min(line + index % TorchesPerGate / 2 * PairDistance, road.Samples.Length - 1);
    }

    private WorldPosition GetPosition(int index, float height, out Vector3 up)
    {
        ref readonly var sample = ref road.Samples[GetSample(index)];
        var isLeft = index % 2 == 0;
        var side = RoadProfile.GetSurfaceEdge(sample, isLeft) - DistanceToEdge;
        up = sample.Up;

        return sample.Center + sample.Right * (isLeft ? -side : side) + up * height;
    }

    /// <returns>1 normally, more right after the start of a round or after a car has reached the finish.</returns>
    private float GetSurge(bool isAtFinish)
    {
        if (race.Duel is not { } duel)
        {
            return 1f;
        }

        var hasSurge = isAtFinish ? duel.HasReachedFinish : duel.Phase == DuelPhase.Racing;

        if (!hasSurge || duel.PhaseTime >= Settings.SurgeDuration)
        {
            return 1f;
        }

        return float.Lerp(Settings.SurgeFactor, 1f, duel.PhaseTime / Settings.SurgeDuration);
    }

    private void AddParticles(ParticleSystem particles, WorldPosition position, Vector3 up, float surge)
    {
        var spread = float.DegreesToRadians(Settings.SpreadDegrees);
        var speed = Settings.SparkSpeed * surge;
        var flightTime = 2f * speed / ParticleSystem.Gravity;

        for (var count = GetCount(Settings.SparksPerSecond * surge); count > 0; count--)
        {
            particles.Add(
                ParticleKind.Spark,
                position,
                GetDirection(up, spread) * (speed * float.Lerp(MinSparkSpeed, 1f, random.NextSingle())),
                flightTime * float.Lerp(MinLifetime, MaxLifetime, random.NextSingle()));
        }

        for (var count = GetCount(Settings.SmokePerSecond * surge); count > 0; count--)
        {
            particles.Add(
                ParticleKind.Smoke,
                position + up * random.NextSingle(),
                GetDirection(up, spread) * SmokeSpeed,
                float.Lerp(MinSmokeLifetime, MaxSmokeLifetime, random.NextSingle()));
        }
    }

    /// <summary>Rounds randomly, so that fractions add up over many steps.</summary>
    private int GetCount(float perSecond) => (int)(perSecond * PhysicsWorld.TimeStep + random.NextSingle());

    /// <returns>A random direction close to another one.</returns>
    private Vector3 GetDirection(Vector3 middle, float spread)
    {
        var (sine, cosine) = MathF.SinCos(random.NextSingle() * MathF.Tau);
        var side = new Vector3(cosine, 0f, sine) * MathF.Tan(spread * random.NextSingle());

        return Vector3.Normalize(middle + side);
    }
}
