using System.Numerics;
using RacingGame.Simulation.Progress;

namespace RacingGame.Cars;

/// <summary>Turns the paint that the player mixes into light.</summary>
internal static class PaintColor
{
    // No paint reflects everything.
    private const float MaxReflection = 0.75f;

    // What remains of the clear coat of a matte paint.
    private const float MatteGloss = 0.12f;

    /// <returns>The linear RGB color.</returns>
    public static Vector3 GetColor(in CarStyle style)
    {
        var hue = style.Hue * 6f;
        var pure = new Vector3(
            Math.Clamp(MathF.Abs(hue - 3f) - 1f, 0f, 1f),
            Math.Clamp(2f - MathF.Abs(hue - 2f), 0f, 1f),
            Math.Clamp(2f - MathF.Abs(hue - 4f), 0f, 1f));
        var mixed = Vector3.Lerp(Vector3.One, pure, style.Saturation) * style.Brightness;

        // The steps of the menu look even to the eye.
        return MaxReflection * new Vector3(
            MathF.Pow(mixed.X, 2.2f), MathF.Pow(mixed.Y, 2.2f), MathF.Pow(mixed.Z, 2.2f));
    }

    public static float GetGloss(in CarStyle style) => style.IsMatte ? MatteGloss : 1f;
}
