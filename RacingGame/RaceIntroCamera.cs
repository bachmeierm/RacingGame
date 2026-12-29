using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>
/// Glides close past the cars of all opponents at the start of a race and ends where the <see cref="ChaseCamera"/> is.
/// </summary>
internal static class RaceIntroCamera
{
    private const int KeysPerCar = 2;
    private const int MaxKeyCount = (1 + StreetRaces.MaxOpponentCount) * KeysPerCar + 1;

    // The angle of view in radians while the camera is close to the cars.
    private const float FieldOfView = 46f * MathF.PI / 180f;

    // When the camera leaves each car, as a share of the time for a car. It leaves the player sooner, because it still
    // has to get behind the car.
    private const float LeaveShare = 0.7f;
    private const float LeavePlayerShare = 0.5f;

    /// <param name="races">Its current race is in the intro.</param>
    /// <param name="player">The car of the player.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <param name="end">The camera after the intro.</param>
    /// <param name="endFieldOfView">The vertical angle of view after the intro in radians.</param>
    /// <returns>The camera and its vertical angle of view in radians.</returns>
    public static (Pose Pose, float FieldOfView) Get(
        StreetRaces races, Vehicle player, float interpolationAmount, in Pose end, float endFieldOfView)
    {
        var race = races.Current!;
        var opponentCount = race.RacerCount - 1;
        var origin = end.Position;
        var timePerCar = race.IntroTime / race.RacerCount;
        Span<Key> keys = stackalloc Key[MaxKeyCount];
        var count = 0;

        for (var i = 0; i < opponentCount; i++)
        {
            var view = new CarView(races.Opponents[i], i, origin);
            keys[count++] = view.CreateKey(i * timePerCar, ahead: 5f, beside: 1f, height: 0.1f, targetAhead: 0.5f);
            keys[count++] = view.CreateKey(
                (i + LeaveShare) * timePerCar, ahead: 1.6f, beside: 2.5f, height: 0.3f, targetAhead: -0.8f);
        }

        // Low behind the smoking rear wheel of the player.
        var own = new CarView(player, opponentCount, origin);
        keys[count++] = own.CreateKey(
            opponentCount * timePerCar, ahead: 4f, beside: 2.2f, height: 0.4f, targetAhead: 0f);
        keys[count++] = own.CreateKey(
            (opponentCount + LeavePlayerShare) * timePerCar, ahead: -3.4f, beside: 2f, height: 0f, targetAhead: -0.8f);
        var endDirection = Vector3.Transform(-Vector3.UnitZ, end.Orientation);
        keys[count++] = new Key(race.IntroTime, Vector3.Zero, endDirection * 6f);

        var time = MathF.Min(race.PhaseTime + interpolationAmount * PhysicsWorld.TimeStep, race.IntroTime);
        var (position, target) = Interpolate(keys[..count], time);
        var share = Math.Clamp((time - keys[count - 2].Time) / (race.IntroTime - keys[count - 2].Time), 0f, 1f);
        var pose = new Pose(origin + position, GetOrientation(target - position));

        return (pose, float.Lerp(FieldOfView, endFieldOfView, share * share * (3f - 2f * share)));
    }

    /// <summary>A smooth curve through all keys, which slows down towards the last one.</summary>
    private static (Vector3 Position, Vector3 Target) Interpolate(ReadOnlySpan<Key> keys, float time)
    {
        var next = 1;

        while (next < keys.Length - 1 && keys[next].Time < time)
        {
            next++;
        }

        ref readonly var from = ref keys[next - 1];
        ref readonly var to = ref keys[next];
        var length = to.Time - from.Time;
        var t = (time - from.Time) / length;
        var (fromSpeed, fromTargetSpeed) = GetSpeed(keys, next - 1);
        var (toSpeed, toTargetSpeed) = GetSpeed(keys, next);

        return (
            Blend(from.Position, fromSpeed * length, to.Position, toSpeed * length, t),
            Blend(from.Target, fromTargetSpeed * length, to.Target, toTargetSpeed * length, t));
    }

    /// <returns>How fast the camera and its target move at a key in m/s.</returns>
    private static (Vector3 Position, Vector3 Target) GetSpeed(ReadOnlySpan<Key> keys, int index)
    {
        if (index == keys.Length - 1)
        {
            return default;
        }

        ref readonly var before = ref keys[Math.Max(index - 1, 0)];
        ref readonly var after = ref keys[index + 1];
        var time = after.Time - before.Time;

        return ((after.Position - before.Position) / time, (after.Target - before.Target) / time);
    }

    /// <returns>A point of the cubic curve with these ends and tangents.</returns>
    private static Vector3 Blend(Vector3 from, Vector3 fromTangent, Vector3 to, Vector3 toTangent, float t)
    {
        var t2 = t * t;
        var t3 = t2 * t;

        return from * (2f * t3 - 3f * t2 + 1f) + fromTangent * (t3 - 2f * t2 + t) +
               to * (3f * t2 - 2f * t3) + toTangent * (t3 - t2);
    }

    private static Quaternion GetOrientation(Vector3 direction)
    {
        var horizontal = new Vector2(direction.X, direction.Z).Length();

        return Quaternion.CreateFromYawPitchRoll(
            MathF.Atan2(-direction.X, -direction.Z), MathF.Atan2(direction.Y, horizontal), roll: 0f);
    }

    /// <param name="Time">In seconds since the start of the intro.</param>
    /// <param name="Position">The place of the camera.</param>
    /// <param name="Target">Where it looks.</param>
    private readonly record struct Key(float Time, Vector3 Position, Vector3 Target);

    /// <summary>The directions around a car at the start.</summary>
    private readonly struct CarView
    {
        private readonly Vector3 center;
        private readonly Vector3 forward;
        private readonly Vector3 inwards;

        public CarView(Vehicle vehicle, int slot, WorldPosition origin)
        {
            var pose = vehicle.Body.Pose;
            center = pose.Position - origin;
            forward = Vector3.Transform(-Vector3.UnitZ, pose.Orientation);

            // The camera stays between both columns of cars.
            inwards = Vector3.Transform(
                StreetRaces.IsLeftSlot(slot) ? Vector3.UnitX : -Vector3.UnitX, pose.Orientation);
        }

        public Key CreateKey(float time, float ahead, float beside, float height, float targetAhead) => new(
            time,
            center + forward * ahead + inwards * beside + Vector3.UnitY * height,
            center + forward * targetAhead);
    }
}
