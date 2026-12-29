using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;

namespace RacingGame.Editor;

/// <summary>The cubes that select something with a click. They grow with the distance to stay visible.</summary>
internal static class EditorHandles
{
    // Makes the markers visible at night.
    private const float Glow = 0.3f;

    private const float MinSize = 0.35f;
    private const float SizePerMeter = 0.007f;

    // Makes it easier to hit a handle.
    private const float PickSizeFactor = 1.8f;

    private static readonly Vector3 Color = new(0.8f, 0.8f, 0.8f);
    private static readonly Vector3 SelectedColor = new(1f, 0.3f, 0.02f);

    public static BoxInstance CreateHandle(WorldPosition handle, bool isSelected, WorldPosition cameraPosition)
    {
        var offset = handle - cameraPosition;
        return CreateMarker(offset, GetSize(offset), isSelected ? SelectedColor : Color);
    }

    /// <param name="offset">The position relative to the camera.</param>
    /// <param name="size">Half of the edge length.</param>
    /// <param name="color">The linear RGB color.</param>
    public static BoxInstance CreateMarker(Vector3 offset, float size, Vector3 color) =>
        new BoxInstance(offset, Quaternion.Identity, new Vector3(size), color) with { Emission = color * Glow };

    /// <returns>The closest handle below the mouse, or -1.</returns>
    public static int Find(ReadOnlySpan<WorldPosition> handles, in MouseRay ray)
    {
        var result = -1;
        var closest = float.PositiveInfinity;

        for (var i = 0; i < handles.Length; i++)
        {
            var offset = handles[i] - ray.Origin;
            var along = Vector3.Dot(offset, ray.Direction);
            var beside = (offset - ray.Direction * along).Length();

            if (along > 0f && along < closest && beside < GetSize(offset) * PickSizeFactor)
            {
                result = i;
                closest = along;
            }
        }

        return result;
    }

    private static float GetSize(Vector3 offset) => MathF.Max(MinSize, offset.Length() * SizePerMeter);
}
