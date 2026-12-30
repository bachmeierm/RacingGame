using System.Numerics;

namespace RacingGame;

/// <summary>A smooth curve through the keys of a camera ride, which slows down towards the last one.</summary>
internal static class CameraPath
{
    /// <param name="keys">In the order of their times.</param>
    /// <param name="time">In seconds.</param>
    public static (Vector3 Position, Vector3 Target) Interpolate(ReadOnlySpan<CameraKey> keys, float time)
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
    private static (Vector3 Position, Vector3 Target) GetSpeed(ReadOnlySpan<CameraKey> keys, int index)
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

    /// <returns>The orientation of a camera that looks in this direction.</returns>
    public static Quaternion GetOrientation(Vector3 direction)
    {
        var horizontal = new Vector2(direction.X, direction.Z).Length();

        return Quaternion.CreateFromYawPitchRoll(
            MathF.Atan2(-direction.X, -direction.Z), MathF.Atan2(direction.Y, horizontal), roll: 0f);
    }
}
