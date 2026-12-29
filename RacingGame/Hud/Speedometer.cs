using System.Numerics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Hud;

/// <summary>
/// Shows engine speed, gear, speed and boost of a car as a round instrument with a glowing needle at the lower right.
/// Does not allocate.
/// </summary>
internal sealed class Speedometer
{
    // All sizes are units of the canvas.
    private const float Radius = 150f;
    private const float Margin = 36f;

    // The scale runs clockwise from the lower left to the right, where the speed covers the rest of the circle.
    private const float StartAngle = 0.72f * MathF.PI;
    private const float SweepAngle = 1.38f * MathF.PI;

    private const float RpmPerRadianPerSecond = 60f / MathF.Tau;

    // The engine speed above the redline that the scale shows at least.
    private const float RpmReserve = 500f;

    // From this share of the redline on, the instrument asks for the next gear by blinking.
    private const float ShiftLightShare = 0.93f;
    private const float ShiftLightRate = 14f;

    // How fast the needle follows the engine, so that a new gear lets it sweep instead of jump.
    private const float NeedleRate = 26f;

    // The metal ring reflects light from two directions.
    private const int MetalParts = 32;
    private const float MetalLightAngle = -2.2f;

    private const int BoostParts = 24;
    private const float BoostGap = 0.012f;

    private const uint Face = 0xE00E0906;
    private const uint FaceLight = 0x30FFC890;
    private const uint DarkMetal = 0xFF38302C;
    private const uint BrightMetal = 0xFFF4ECE4;
    private const uint DimLight = 0x28FFFFFF;

    private HudCanvas canvas = null!;
    private Vector2 center;
    private float needle;

    /// <param name="target">Where to draw.</param>
    /// <param name="car">The car to show.</param>
    public void Draw(HudCanvas target, Vehicle car)
    {
        canvas = target;
        center = new Vector2(canvas.Width - Margin - Radius, HudCanvas.Height - Margin - Radius);

        var redline = car.Settings.RedlineRpm;
        var maxRpm = MathF.Ceiling((redline + RpmReserve) / 1000f) * 1000f;
        var rpm = car.EngineSpeed * RpmPerRadianPerSecond;
        needle += (rpm / maxRpm - needle) * (1f - MathF.Exp(-NeedleRate * canvas.DeltaTime));

        var asksForShift = rpm > ShiftLightShare * redline;
        var isBlinking = asksForShift && canvas.Time * ShiftLightRate % 1f < 0.5f;

        DrawFace();
        DrawBoost(car);
        DrawScale(redline, maxRpm);
        DrawNeedle(isBlinking);
        DrawGear(car.Gear, asksForShift, isBlinking);

        // The movement of the whole car, because a drifting car would seem to be slower than it is.
        DrawSpeed(car.Body.LinearVelocity.Length() * 3.6f);
    }

    private void DrawFace()
    {
        canvas.FillCircle(center, Radius, Face);

        // The light behind the scale.
        canvas.FillRing(center, 84f, 126f, StartAngle, StartAngle + SweepAngle, 0x00FFC890, FaceLight);

        for (var i = 0; i < MetalParts; i++)
        {
            var from = i * MathF.Tau / MetalParts;
            var to = (i + 1) * MathF.Tau / MetalParts;
            canvas.FillRing(center, Radius - 5f, Radius, from, to, GetMetal(from), GetMetal(to));
        }

        canvas.DrawArc(center, Radius - 5f, 0f, MathF.Tau, thickness: 1.2f, 0xFF000000);
        canvas.DrawArc(center, Radius, 0f, MathF.Tau, thickness: 1.2f, DarkMetal);
    }

    private static uint GetMetal(float angle)
    {
        var light = MathF.Pow(MathF.Abs(MathF.Cos(angle - MetalLightAngle)), 5f);
        return HudColors.Mix(DarkMetal, BrightMetal, light);
    }

    /// <summary>A ring of lights around the scale.</summary>
    private void DrawBoost(Vehicle car)
    {
        const float step = SweepAngle / BoostParts;
        var filled = car.BoostAmount * BoostParts;
        var color = car.IsBoosting
            ? HudColors.Mix(HudColors.Cyan, HudColors.White, 0.5f + 0.5f * MathF.Sin(canvas.Time * 40f))
            : HudColors.Cyan;

        for (var i = 0; i < BoostParts; i++)
        {
            var from = StartAngle + i * step + BoostGap;
            var to = from + step - 2f * BoostGap;
            var share = Math.Clamp(filled - i, 0f, 1f);
            canvas.DrawArc(center, 137f, from, to, thickness: 7f, DimLight);

            if (share > 0f)
            {
                canvas.DrawArc(center, 137f, from, to, thickness: 15f, HudColors.WithOpacity(color, 0.2f * share));
                canvas.DrawArc(center, 137f, from, to, thickness: 7f, HudColors.WithOpacity(color, share));
            }
        }
    }

    private void DrawScale(float redline, float maxRpm)
    {
        Span<char> buffer = stackalloc char[4];
        canvas.FillRing(
            center, 118f, 126f, GetAngle(redline / maxRpm), GetAngle(1f), HudColors.Red, HudColors.Red);

        // Two small ticks between the thousands.
        for (var i = 0; i * 1000f / 3f <= maxRpm; i++)
        {
            var share = i * 1000f / 3f / maxRpm;
            var isLarge = i % 3 == 0;
            var color = share * maxRpm >= redline ? HudColors.Red : isLarge ? HudColors.White : HudColors.Gray;
            var direction = HudCanvas.GetDirection(GetAngle(share));
            canvas.DrawLine(
                center + direction * (isLarge ? 108f : 117f), center + direction * 126f, isLarge ? 3f : 1.5f, color);

            if (isLarge)
            {
                var number = new HudLine(buffer).Add(i / 3).Text;
                canvas.DrawText(
                    center + direction * 92f - new Vector2(0f, 11f), number, size: 22f, color, alignment: 0.5f);
            }
        }
    }

    private void DrawNeedle(bool isBlinking)
    {
        var angle = GetAngle(needle);
        var direction = HudCanvas.GetDirection(angle);
        var side = new Vector2(-direction.Y, direction.X);
        var color = isBlinking ? HudColors.White : HudColors.Orange;

        // The light that the needle leaves on the face.
        canvas.FillRing(
            center,
            60f,
            126f,
            MathF.Max(StartAngle, angle - 0.9f),
            angle,
            0x00000000,
            HudColors.WithOpacity(color, 0.4f));

        for (var width = 9f; width > 3f; width -= 2f)
        {
            canvas.DrawLine(
                center + direction * 52f, center + direction * 124f, width, HudColors.WithOpacity(color, 0.12f));
        }

        canvas.FillTriangle(
            center + direction * 128f,
            center + direction * 50f + side * 4f,
            center + direction * 50f - side * 4f,
            color);
    }

    private void DrawGear(int gear, bool asksForShift, bool isBlinking)
    {
        Span<char> buffer = stackalloc char[4];
        var text = gear == Vehicle.ReverseGear ? "R" : new HudLine(buffer).Add(gear).Text;
        var color = isBlinking ? HudColors.White : asksForShift ? HudColors.Red : HudColors.Amber;
        canvas.DrawText(center - new Vector2(4f, 52f), text, size: 74f, color, alignment: 0.5f, glow: 1f);
    }

    private void DrawSpeed(float speedKmh)
    {
        Span<char> buffer = stackalloc char[8];
        var right = center.X + Radius - 4f;
        canvas.DrawText(
            new Vector2(right, center.Y + 34f), new HudLine(buffer).Add(speedKmh).Text, 84f, HudColors.White, 1f, 0.5f);
        canvas.DrawText(new Vector2(right - 6f, center.Y + 112f), "KM/H", size: 22f, HudColors.Cyan, alignment: 1f);
    }

    /// <param name="share">The place on the scale, from 0 to 1.</param>
    private static float GetAngle(float share) => StartAngle + share * SweepAngle;
}
