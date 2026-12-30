using System.Numerics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Hud;

/// <summary>
/// The lines of a menu, one of which is selected. Together they lean like all shapes. Used by all menus. Does not
/// allocate.
/// </summary>
/// <param name="position">The upper left corner of the first line.</param>
/// <param name="width">The width of a line in units.</param>
internal sealed class MenuList(Vector2 position, float width)
{
    private const float LineHeight = 74f;
    private const float PlateHeight = 60f;
    private const float TextSize = 44f;
    private const float ValueWidth = 260f;

    // How fast the light follows the selection, and how fast a page slides in.
    private const float FollowRate = 22f;
    private const float SlideRate = 11f;
    private const float SlideDistance = 160f;
    private const float SelectedShift = 26f;

    private float lightPosition;
    private float age;

    public int Selected { get; private set; }

    /// <summary>
    /// Whether the last update used the line itself, with the button or a click beside its arrows, and not only
    /// changed its value.
    /// </summary>
    public bool IsConfirmed { get; private set; }

    /// <summary>Shows another page.</summary>
    /// <param name="selected">The line that is selected at first.</param>
    public void Open(int selected = 0)
    {
        Selected = selected;
        lightPosition = selected;
        age = 0f;
    }

    /// <param name="input">What the player does.</param>
    /// <param name="entries">The lines, at least one of which is enabled.</param>
    /// <param name="unit">The size of a unit in pixels.</param>
    /// <returns>1 if the selected line is used or should get more, -1 if it should get less, 0 for nothing.</returns>
    public int Update(in MenuInput input, ReadOnlySpan<MenuEntry> entries, float unit)
    {
        IsConfirmed = input.Confirms;

        if (input.Pointer is { } pointer && TryFind(pointer / unit, entries, out var line))
        {
            Selected = line;

            if (input.Clicks)
            {
                var x = pointer.X / unit - GetLine(line).X;
                IsConfirmed |= !entries[line].HasValue || x < width - ValueWidth;

                return GetClickedDirection(x, entries[line]);
            }
        }

        if (input.Vertical != 0 || !entries[Selected].IsEnabled)
        {
            Move(input.Vertical == 0 ? 1 : input.Vertical, entries);
        }

        if (input.Confirms)
        {
            return 1;
        }

        return entries[Selected].HasValue ? input.Horizontal : 0;
    }

    public void Draw(HudCanvas canvas, ReadOnlySpan<MenuEntry> entries)
    {
        age += canvas.DeltaTime;
        lightPosition += (Selected - lightPosition) * (1f - MathF.Exp(-FollowRate * canvas.DeltaTime));
        canvas.DrawBar(
            GetLine(lightPosition) + new Vector2(SelectedShift - 20f, 0f),
            new Vector2(width, PlateHeight),
            share: 1f,
            HudColors.WithOpacity(HudColors.Magenta, 0.75f),
            opacity: 0.9f);

        for (var i = 0; i < entries.Length; i++)
        {
            // One line after the other.
            var hidden = MathF.Exp(-SlideRate * MathF.Max(age - i * 0.03f, 0f));
            DrawEntry(canvas, entries[i], i, hidden);
        }
    }

    private void DrawEntry(HudCanvas canvas, in MenuEntry entry, int index, float hidden)
    {
        var nearness = MathF.Max(1f - MathF.Abs(index - lightPosition), 0f);
        var point = GetLine(index) + new Vector2(24f + nearness * SelectedShift - hidden * SlideDistance, 6f);
        var opacity = (1f - hidden) * (entry.IsEnabled ? 1f : 0.35f);
        var color = HudColors.WithOpacity(HudColors.White, opacity);
        canvas.DrawText(point, entry.Text, TextSize, color);

        var right = point with { X = GetLine(index).X + width - ValueWidth - hidden * SlideDistance };

        if (entry.Value != null)
        {
            canvas.DrawText(right + new Vector2(ValueWidth / 2f, 0f), entry.Value, TextSize, color, alignment: 0.5f);
        }

        if (entry.Share is { } share)
        {
            canvas.DrawBar(
                right + new Vector2(44f, 16f), new Vector2(ValueWidth - 88f, 16f), share, HudColors.Cyan, opacity);
        }

        if (entry.Stage is { } stage)
        {
            DrawStages(canvas, right + new Vector2(ValueWidth - 134f, 15f), stage, entry.UnlockedStage, opacity);
        }

        if (entry.HasValue)
        {
            DrawArrow(canvas, right + new Vector2(16f, 24f), direction: -1f, color);
            DrawArrow(canvas, right + new Vector2(ValueWidth - 16f, 24f), direction: 1f, color);
        }
    }

    /// <summary>
    /// Draws a plate for each stage: bright in the car, dark if it can be bought, only a hint if locked.
    /// </summary>
    private static void DrawStages(HudCanvas canvas, Vector2 left, int stage, int unlocked, float opacity)
    {
        const float width = 30f;

        for (var i = 0; i < TuningCatalog.StageCount; i++)
        {
            canvas.DrawBar(
                left + new Vector2(i * (width + 9f), 0f),
                new Vector2(width, 18f),
                share: i < unlocked ? 1f : 0f,
                i < stage ? HudColors.Cyan : HudColors.WithOpacity(HudColors.White, 0.28f),
                i < unlocked ? opacity : opacity * 0.6f);
        }
    }

    private static void DrawArrow(HudCanvas canvas, Vector2 center, float direction, uint color)
    {
        var tip = center + new Vector2(direction * 9f, 0f);
        var top = center + new Vector2(direction * -7f, -11f);
        var bottom = center + new Vector2(direction * -7f, 11f);
        canvas.FillTriangle(tip, direction > 0f ? bottom : top, direction > 0f ? top : bottom, color);
    }

    private Vector2 GetLine(float index) =>
        position + new Vector2(-index * LineHeight * HudCanvas.Lean, index * LineHeight);

    private bool TryFind(Vector2 point, ReadOnlySpan<MenuEntry> entries, out int line)
    {
        line = (int)MathF.Floor((point.Y - position.Y) / LineHeight);

        var left = GetLine(line).X;

        return point.X >= left && point.X <= left + width &&
               line >= 0 && line < entries.Length && entries[line].IsEnabled;
    }

    /// <summary>A click on the left arrow is less, everything else is more.</summary>
    private int GetClickedDirection(float x, in MenuEntry entry) =>
        entry.HasValue && x < width - ValueWidth / 2f && x > width - ValueWidth ? -1 : 1;

    private void Move(int step, ReadOnlySpan<MenuEntry> entries)
    {
        do
        {
            Selected = (Selected + step + entries.Length) % entries.Length;
        }
        while (!entries[Selected].IsEnabled);
    }
}
