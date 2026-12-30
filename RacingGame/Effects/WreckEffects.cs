using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Effects;

/// <summary>Lets damaged cars smoke, and sparks fly when a police car is wrecked.</summary>
internal sealed class WreckEffects(ParticleSystem particles, CrashEffects crashEffects, int carCount)
{
    // From this damage on, the engine smokes.
    private const float MinSmokingDamage = 0.4f;
    private const float DamagedPerSecond = 10f;
    private const float WreckedPerSecond = 22f;

    private const float MinLifetime = 1.2f;
    private const float MaxLifetime = 2.8f;
    private const float Spread = 0.4f;

    private readonly Random random = new();
    private readonly bool[] wereWrecked = new bool[carCount];

    /// <summary>Must be called after every step.</summary>
    public void Update(ReadOnlySpan<PoliceCar> cars)
    {
        for (var i = 0; i < cars.Length; i++)
        {
            var car = cars[i];
            var isWrecked = car.Vehicle.IsActive && car.IsWrecked;

            if (isWrecked && !wereWrecked[i])
            {
                crashEffects.AddBurst(car.Vehicle.Body.Pose.Position, car.Vehicle.Body.LinearVelocity);
            }

            wereWrecked[i] = isWrecked;

            if (car.Vehicle.IsActive)
            {
                Update(car.Vehicle, car.Damage);
            }
        }
    }

    /// <summary>Must be called after every step for every other car that can be damaged.</summary>
    /// <param name="vehicle">The car.</param>
    /// <param name="damage">From 0 for a new car to 1 for a wreck.</param>
    public void Update(Vehicle vehicle, float damage)
    {
        var isWrecked = damage >= 1f;
        var rate = damage < MinSmokingDamage ? 0f : isWrecked ? WreckedPerSecond : DamagedPerSecond;

        if (random.NextSingle() > rate * PhysicsWorld.TimeStep)
        {
            return;
        }

        var size = vehicle.Settings.BodySize;
        var hood = new Vector3((random.NextSingle() - 0.5f) * size.X * 0.6f, size.Y / 2f, -size.Z * 0.32f);
        var body = vehicle.Body;
        particles.Add(
            isWrecked ? ParticleKind.WreckSmoke : ParticleKind.Smoke,
            body.Pose.Position + Vector3.Transform(hood, body.Pose.Orientation),
            body.LinearVelocity * 0.6f + new Vector3(GetSpread(), 1f, GetSpread()),
            float.Lerp(MinLifetime, MaxLifetime, random.NextSingle()));
    }

    private float GetSpread() => (random.NextSingle() * 2f - 1f) * Spread;
}
