using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>
/// Shows engine speed, gear, speed and boost of a car as a round instrument at the lower right. Does not allocate.
/// </summary>
internal sealed class Speedometer
{
    // Relative to the height of the window, so that it covers the same part of the picture on every display.
    private const float RadiusShare = 0.14f;
    private const float MarginShare = 0.035f;

    // The scale runs clockwise from the lower left to the lower right. 0 points to the right.
    private const float StartAngle = 0.75f * MathF.PI;
    private const float SweepAngle = 1.5f * MathF.PI;

    // The straight pieces of an arc along the whole scale.
    private const int ArcSegments = 96;

    private const float RpmPerRadianPerSecond = 60f / MathF.Tau;

    // The engine speed above the redline that the scale shows at least.
    private const float RpmReserve = 500f;

    // From this share of the redline on, the instrument asks for the next gear.
    private const float ShiftLightShare = 0.93f;

    // Soft light around a line consists of layers that get wider.
    private const int GlowLayers = 6;
    private const float GlowOpacity = 0.025f;

    // All following sizes are relative to the radius.
    private const float GlowWidth = 0.035f;
    private const float BoostRadius = 0.93f;
    private const float BoostThickness = 0.035f;
    private const float RpmRadius = 0.82f;
    private const float RpmThickness = 0.045f;
    private const float TickStart = 0.73f;
    private const float TickEnd = 0.785f;
    private const float NumberRadius = 0.6f;
    private const float NumberHeight = 0.075f;
    private const float NeedleStart = 0.7f;
    private const float NeedleEnd = 0.87f;
    private const float GearHeight = 0.36f;
    private const float SpeedHeight = 0.2f;
    private const float SpeedY = 0.47f;
    private const float UnitHeight = 0.075f;
    private const float UnitY = 0.68f;

    private const uint White = 0xFFFFFFFF;
    private const uint Gray = 0xFFB0B0B0;
    private const uint Red = 0xFF3040FF;
    private const uint Blue = 0xFFFF9020;
    private const uint BrightBlue = 0xFFFFD890;
    private const uint Background = 0xB0100804;
    private const uint Track = 0x12FFFFFF;

    private readonly LineFont font = new();
    private ImDrawListPtr drawList;
    private Vector2 center;
    private float radius;

    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="car">The car to show.</param>
    public void Draw(Vector2 windowSize, Vehicle car)
    {
        drawList = ImGui.GetBackgroundDrawList();
        radius = RadiusShare * windowSize.Y;
        center = windowSize - new Vector2(radius + MarginShare * windowSize.Y);

        var rpm = car.EngineSpeed * RpmPerRadianPerSecond;
        var redline = car.Settings.RedlineRpm;
        var maxRpm = MathF.Ceiling((redline + RpmReserve) / 1000f) * 1000f;
        var color = rpm > ShiftLightShare * redline ? Red : White;

        drawList.AddCircleFilled(center, radius, Background);
        DrawBoost(car);
        DrawScale(redline, maxRpm);
        DrawGlowingArc(RpmRadius, RpmThickness, rpm / maxRpm, color, glow: color, strength: 0.35f);
        DrawNeedle(rpm / maxRpm);
        DrawGear(car.Gear, color);

        // The movement of the whole car, because a drifting car would seem to be slower than it is.
        DrawNumber(car.Body.LinearVelocity.Length() * 3.6f, new Vector2(0f, SpeedY), SpeedHeight, White);
        DrawText("km/h", new Vector2(0f, UnitY), UnitHeight, Gray);
    }

    private void DrawBoost(Vehicle car)
    {
        DrawArc(BoostRadius, BoostThickness, 0f, 1f, Track);
        DrawGlowingArc(
            BoostRadius,
            BoostThickness,
            car.BoostAmount,
            car.IsBoosting ? BrightBlue : Blue,
            glow: Blue,
            strength: car.IsBoosting ? 3f : 1f);
    }

    private void DrawScale(float redline, float maxRpm)
    {
        DrawArc(RpmRadius, RpmThickness, 0f, redline / maxRpm, Track);
        DrawArc(RpmRadius, RpmThickness, redline / maxRpm, 1f, Red);

        for (var i = 0; i * 1000f <= maxRpm; i++)
        {
            var color = i * 1000f >= redline ? Red : Gray;
            var direction = GetDirection(i * 1000f / maxRpm);

            DrawLine(direction * TickStart, direction * TickEnd, thickness: 0.018f, color);
            DrawNumber(i, direction * NumberRadius, NumberHeight, color);
        }
    }

    private void DrawNeedle(float share)
    {
        var direction = GetDirection(share);
        DrawLine(direction * NeedleStart, direction * NeedleEnd, thickness: 0.03f, Red);
    }

    private void DrawGear(int gear, uint color)
    {
        if (gear == Vehicle.ReverseGear)
        {
            DrawText("R", Vector2.Zero, GearHeight, color);
        }
        else
        {
            DrawNumber(gear, Vector2.Zero, GearHeight, color);
        }
    }

    private void DrawNumber(float number, Vector2 position, float height, uint color)
    {
        Span<char> text = stackalloc char[16];
        ((int)MathF.Round(number)).TryFormat(text, out var length);
        DrawText(text[..length], position, height, color);
    }

    private void DrawText(ReadOnlySpan<char> text, Vector2 position, float height, uint color)
    {
        var size = height * radius;
        font.Draw(drawList, text, center + position * radius, size, thickness: size * 0.12f, color);
    }

    private void DrawLine(Vector2 from, Vector2 to, float thickness, uint color) =>
        drawList.AddLine(center + from * radius, center + to * radius, color, thickness * radius);

    /// <summary>Draws an arc from the start of the scale with soft light around it.</summary>
    private void DrawGlowingArc(
        float arcRadius,
        float thickness,
        float to,
        uint color,
        uint glow,
        float strength)
    {
        for (var i = 1; i <= GlowLayers; i++)
        {
            DrawArc(arcRadius, thickness + i * GlowWidth, 0f, to, WithOpacity(glow, GlowOpacity * strength));
        }

        DrawArc(arcRadius, thickness, 0f, to, color);
    }

    /// <param name="arcRadius">The radius of its middle.</param>
    /// <param name="thickness">The width of the line.</param>
    /// <param name="from">Where it starts on the scale, from 0 to 1.</param>
    /// <param name="to">Where it ends on the scale, from 0 to 1.</param>
    /// <param name="color">The color as ImGui packs it.</param>
    private void DrawArc(float arcRadius, float thickness, float from, float to, uint color)
    {
        if (to <= from)
        {
            return;
        }

        // ImGui creates more than 100,000 points for some very short arcs if it chooses the number itself.
        var segments = (int)MathF.Ceiling((to - from) * ArcSegments);

        drawList.PathArcTo(
            center,
            arcRadius * radius,
            StartAngle + from * SweepAngle,
            StartAngle + to * SweepAngle,
            segments);
        drawList.PathStroke(color, ImDrawFlags.None, thickness * radius);
    }

    private static Vector2 GetDirection(float share)
    {
        var (sin, cos) = MathF.SinCos(StartAngle + share * SweepAngle);
        return new Vector2(cos, sin);
    }

    private static uint WithOpacity(uint color, float opacity) =>
        (color & 0x00FFFFFF) | ((uint)(opacity * 255f) << 24);
}
