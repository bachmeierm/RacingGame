using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Progress;

namespace RacingGame;

/// <summary>
/// Shows the respect at the upper right and, as long as there is something to save, the way to the hideout. Does not
/// allocate.
/// </summary>
internal sealed class RespectDisplay
{
    // In pixels of the built-in font, whose size must be a multiple of 13.
    private const float FontSize = 26f;

    private const float Margin = 24f;
    private const float LineSpacing = 1.3f;
    private const float ArrowSize = 0.45f;

    // The message in the middle, relative to the height of the window.
    private const float MessageHeight = 0.24f;

    private const uint White = 0xFFFFFFFF;
    private const uint Gray = 0xFFB0B0B0;
    private const uint Yellow = 0xFF20C8FF;
    private const uint Green = 0xFF60E070;
    private const uint Red = 0xFF5060FF;

    private readonly float scale;
    private readonly HudText text;

    /// <param name="scale">Enlarges everything on displays with a high resolution.</param>
    /// <param name="addFont">Adds the built-in font in a size in pixels.</param>
    public RespectDisplay(float scale, Func<float, ImFontPtr> addFont)
    {
        this.scale = scale;
        text = new HudText(FontSize, scale, addFont);
    }

    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="night">What to show.</param>
    /// <param name="player">The place and the direction of the player.</param>
    public void Draw(Vector2 windowSize, Night night, in Pose player)
    {
        var respect = night.Respect;
        var right = new Vector2(windowSize.X - Margin * scale, Margin * scale);

        Span<char> buffer = stackalloc char[48];
        text.DrawRight(right, HudText.Write(buffer, "RESPEKT ", respect.Saved), White);
        right.Y += text.Height * LineSpacing;

        if (respect.Tonight > 0)
        {
            text.DrawRight(right, HudText.Write(buffer, "UNGESICHERT ", respect.Tonight), Yellow);
            right.Y += text.Height * LineSpacing;
            DrawWay(right, night.Hideout, player, buffer);
        }

        DrawMessage(new Vector2(windowSize.X / 2f, windowSize.Y * MessageHeight), night, buffer);
    }

    private void DrawMessage(Vector2 center, Night night, Span<char> buffer)
    {
        if (night.IsHideoutLocked)
        {
            text.DrawCentered(center, "ERST DIE POLIZEI ABHÄNGEN", Red);
        }
        else if (night.Respect.HasJustSaved)
        {
            text.DrawCentered(center, "RESPEKT GESICHERT", Green);
        }
        else if (night.Respect.HasNewGain)
        {
            text.DrawCentered(center, HudText.Write(buffer, "RESPEKT +", night.Respect.LastGain), Yellow);
        }
    }

    /// <summary>Draws the distance to the hideout and an arrow that points there, seen from the player.</summary>
    private void DrawWay(Vector2 right, Hideout hideout, in Pose player, Span<char> buffer)
    {
        var offset = hideout.Pose.Position - player.Position;
        var distance = HudText.Write(buffer, "UNTERSCHLUPF ", (int)MathF.Round(offset.Length()), " m");
        var size = text.Height * ArrowSize;
        text.DrawRight(right - new Vector2(size * 3f, 0f), distance, Gray);

        var local = Vector3.Transform(offset, Quaternion.Conjugate(player.Orientation));
        var direction = new Vector2(local.X, local.Z);
        direction = direction.LengthSquared() > 0.01f ? Vector2.Normalize(direction) : -Vector2.UnitY;
        var side = new Vector2(-direction.Y, direction.X) * (size * 0.7f);
        var center = right + new Vector2(-size, text.Height / 2f);
        ImGui.GetBackgroundDrawList().AddTriangleFilled(
            center + direction * size, center - direction * size + side, center - direction * size - side, Green);
    }
}
